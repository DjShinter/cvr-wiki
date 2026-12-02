---
title: Unity Events Rewiring
description: How the CCK build rewrites Unity persistent event listeners so that UI buttons, toggles and sliders can call methods on WASM behaviours.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
---

When you hook a button to a script in the inspector, Unity's `UnityEvent` (used by `Button.onClick`, `Slider.onValueChanged`, CCK triggers and so on) stores it as a "persistent call": serialized data pointing at a specific `Object` and method name. Since each `WasmBehaviour` is replaced at build time, the CCK build also rewrites every persistent call that targets one. The target becomes the replacement `WasmRuntimeBehaviour`, and the method becomes one of a fixed set of trampolines that dispatch into WASM by method name.

## The rewrite map

The rewrite is driven by `WasmBuildProcessor.RewireMap`:

| Original arg type (`m_Mode`) | Setter method | Trigger method | Serialized arg field |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

The `m_Mode` values are Unity's `PersistentListenerMode`:

| Value | Name | Action |
| --- | --- | --- |
| 0 | EventDefined | Use the event's generic argument type. Rewritten to the matching setter+trigger pair, or to a void `TriggerScriptEvent` if no argument. |
| 1 | Void | No argument. Rewritten to a single `TriggerScriptEvent("MethodName")` call. |
| 2 | Object | Rewritten to `set__InternalEventObjectArg` + `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## The two-call pattern

For any mode that carries an argument, the build processor expands the single serialized call into two consecutive calls:

1. The setter, `set__InternalEventXxxArg(value)`, stores the hard-coded or event-defined argument on the runtime behaviour.
2. The trigger, `TriggerScriptEventXxx("MethodName")`, dispatches to the guest, which pulls the stored argument and invokes the guest method.

The setter call's mode encodes the original typed argument (2 to 6). The trigger call is always mode `5` (String), because the method-name string is the trigger's serialized argument.

## Hardcoded vs event-defined arguments

A hardcoded argument is baked into the serialized persistent call, for example when you type `42` in the inspector for an int event. In that case `isHardcoded = true` and the setter receives that same baked value.

An event-defined argument comes from the invocation at runtime, such as the current value that `Slider.onValueChanged(float)` passes. Here `isHardcoded = false`, the setter's argument field is zeroed at build time, and the runtime fills it in.

## `m_TargetAssemblyTypeName`

Every rewritten call sets this to `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, the fully qualified name of the runtime behaviour host type. Unity uses it to resolve the method by reflection at runtime, even though the original MonoScript no longer exists.

## `[ExternallyVisible]` is required

The attribute `WasmScripting.ExternallyVisibleAttribute` (`WasmScripting.ExternallyVisibleAttribute`) marks a method as callable from outside the WASM module, that is, by the host through `TriggerScriptEvent(methodName)`. Since Preview.11-WASM it has been the only route for the host to call a method by name.

That means every method you wire to a UnityEvent persistent listener (Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, animation events, CVRInteractable, etc.) must be `public` and carry `[ExternallyVisible]`.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### What needs the attribute

Any method referenced by a persistent UnityEvent listener needs it, even when the listener takes no arguments (`UnityEngine.UI.Button.onClick`). So does any method the host invokes by name: `CVRInteractable` method calls, `CVRPointer` events routed through `TriggerScriptEvent`, animation event callbacks and the like.

### What doesn't

Unity lifecycle methods (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy`, the `OnTrigger*` / `OnCollision*` family) do not need it, because `WasmBuildProcessor.ScanForUnityEvents` finds them by an enum-name scan. Game events (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`) are found the same way by `ScanForGameEvents`. `OnInstanceOwnerChange` is detected like the rest, but `Networking.GetInstanceOwner()` returns no real player in the current game build, so don't use the owner for authority; [Networking](networking.md#authority-patterns) has the pattern that works.

Delegate subscriptions (for example `Networking.OnReceiveMessage += HandleMessage`) do not need it either, since the host calls them through the delegate pointer rather than by name and there is no dispatcher lookup. Neither do direct calls between behaviours in the same VM (`other.RunMethod()`), which are plain C# and never cross the host boundary.

### Failure mode

Leaving the attribute off a method that a UnityEvent targets gives you no editor error and no build error. The rewire step still replaces the listener with `TriggerScriptEvent("YourMethod")`, but the guest-side dispatcher generated by the CCK toolchain has no entry for that name, so at runtime the call silently does nothing. The button looks wired in the inspector and never fires your code.

## Supported signatures

Only methods with at most one argument can be rewired:

```csharp
public partial class Panel : WasmBehaviour
{
    public void OnButtonClicked()             { }   // Void mode
    public void OnSliderChanged(float v)      { }   // Float mode
    public void OnNameEntered(string name)    { }   // String mode
    public void OnToggled(bool on)            { }   // Bool mode
    public void OnCountSet(int n)             { }   // Int mode
    public void OnObjectPicked(UnityEngine.Object o) { }  // Object mode
}
```

Unity's persistent call system cannot target multi-argument methods in the first place. Call them from a single-argument handler that wraps the payload.

## Integration in the build flow

Inside `WasmBuildProcessor.BuildScripts` the rewiring runs as the last of three steps:

1. Replace `WasmBehaviour` with `WasmRuntimeBehaviour` and remember the instance ID mapping.
2. `RemapWasmBehaviourReferences(...)`: for any serialized object reference that pointed at the old behaviour, redirect to the new runtime behaviour.
3. `RewireUnityEvents(...)`: recursively scan every Component for `SerializedProperty` entries of type `PersistentCall`, find the ones targeting a replaced instance ID, and rewrite them according to the table above.

## Debug logging

The build processor logs each rewrite, with lines like these:

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

If you suspect a persistent call was not rewired, look for its lines in the Unity console after a CCK build.

## What to avoid

Dynamic `UnityEvent.AddListener(lambda)` listeners are not persistent calls. They exist only in the C# runtime, and the WASM runtime behaviour has no equivalent, so use persistent calls set up in the inspector or write your own event dispatch inside the guest. Multi-argument methods called from UI cannot be rewired, and neither can non-serializable argument types such as a user struct, because the rewrite table only covers the five Unity-serializable primitives plus `Object`.

## Source

| Type | Role |
| --- | --- |
| `WasmBuildProcessor` | `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget`, and the `RewireMap` dictionary that maps each mode to its setter and trigger pair. |
| `WasmRuntimeBehaviour` | The `_InternalEventXxxArg` setters and `TriggerScriptEvent` / `TriggerScriptEvent{String,Int,Float,Bool,Object}` trampolines the rewire points at. |
| `WasmScripting.ExternallyVisibleAttribute` | The attribute the guest-side dispatcher looks for. |

## Related

[Events](events.md) lists the Unity and game events the build processor scans for, which is a separate mechanism. [Runtime Lifecycle](runtime-lifecycle.md) covers the `scripting_call_trigger_script_event*` exports that receive these calls, and [Authoring](authoring.md) has the recommended method signatures for your behaviour.
