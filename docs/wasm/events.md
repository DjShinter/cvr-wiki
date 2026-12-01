---
title: Events
description: Unity, physics, rendering, and CVR game events a WasmBehaviour can handle, plus explicitly disallowed events and execution order.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
---

TL;DR: A WasmBehaviour receives events by defining instance methods whose names match values in the `UnityEvents` or `GameEvents` enums. Presence is detected at build time via reflection; any you don't define are never dispatched. Six Unity events are explicitly stubbed and will not fire. Post-phase events (`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`) run after all Unity and CVR scripts have finished the corresponding phase.

## How detection works

At CCK build, `WasmBuildProcessor.ScanForUnityEvents` and `ScanForGameEvents` iterate the `UnityEvents` / `GameEvents` enums and match by method name:

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Source: `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`).

Matching is by name only (known TODO in source). A public or private method with the matching name is detected. Parameter types are **not** checked by the scanner. If you give a wrong-shape signature, the runtime dispatcher may pass mismatched args. Stick to the exact canonical signatures listed below.

The detected-events bitmask is stored on each `WasmBehaviourInfo.definedEvents`, and the union of `definedGameEvents` across every behaviour on the content root goes on the `WasmVMAnchor.definedGameEvents`. At VM setup, `WasmVM.InitializeEvents` only subscribes to the `WasmGameEvents` delegates that appear in the union, and `WasmRuntimeBehaviour` only attaches `BaseEventForwarder` components (`OnAnimatorIKForwarder`, `OnRenderImageForwarder`, ...) for the Unity events the behaviour actually implements. Unused events cost nothing at runtime.

## Unity lifecycle events

| Event | Signature | Notes |
| --- | --- | --- |
| `Awake` | `void Awake()` | Before `Start`. |
| `Start` | `void Start()` | After serialized state is restored. |
| `Update` | `void Update()` | Every frame. |
| `LateUpdate` | `void LateUpdate()` | After animations. |
| `FixedUpdate` | `void FixedUpdate()` | Physics step. In CVR, `Time.fixedDeltaTime` scales with the display refresh rate (30 to 144 Hz): the rate varies, the timestep is consistent. |
| `OnEnable` | `void OnEnable()` | Behaviour enabled. |
| `OnDisable` | `void OnDisable()` | Behaviour disabled. |
| `OnDestroy` | `void OnDestroy()` | Before teardown. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Before state is snapshotted. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | After state is restored. |

### Post-phase events

| Event | Signature | Description |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Runs after **all** Unity + scene `Update` calls have finished. |
| `PostLateUpdate` | `void PostLateUpdate()` | Runs after all `LateUpdate` calls, including local Avatar IK and Network IK. Best place to sample a player's final pose. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Runs after all `FixedUpdate` calls. |

These events are a CVR-specific mechanism that lets a WASM script act after everyone else in a given phase. See [Execution order](#execution-order) for the scene-scoping gotcha.

## Physics events

| Event | Signature | Notes |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | 3D trigger. `other` is the entering collider. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Every frame while inside. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | 2D variant. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | 3D solid contact. |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | 2D variant. |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Character controller. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## Rendering events

| Event | Signature |
| --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` |
| `OnBecameInvisible` | `void OnBecameInvisible()` |
| `OnPreCull` | `void OnPreCull()` |
| `OnPreRender` | `void OnPreRender()` |
| `OnPostRender` | `void OnPostRender()` |
| `OnRenderObject` | `void OnRenderObject()` |
| `OnWillRenderObject` | `void OnWillRenderObject()` |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` |

## Mouse events

| Event | Signature |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

These names are recognized by the CCK, but the current game build never sends them, in any content type and in desktop or VR. Unity delivers `OnMouse*` messages only to a component that implements them, and the game's `WasmScripting.WasmRuntimeBehaviour` (in `Assembly-CSharp.dll`) implements none of them, nor is there an event forwarder for them. For clicks, read `CVRInput.InteractRight` and `CVRInput.GripRight` and raycast from the view (see [Prop Scripting Guide](prop-scripting.md#raycasting-from-a-prop)), or use a `CVRInteractable` or a UI `Button` that calls an `[ExternallyVisible]` method (see [Unity Events Rewiring](unity-events-rewiring.md)).

## Animation / audio / transform

| Event | Signature |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Player events

Fired for any player crossing triggers / colliding with objects inside this script's content root. **Single-argument**: the event does not tell you which trigger or collider was involved. If you need that, use Unity's `OnTriggerEnter(Collider)` on the specific trigger GameObject and filter for a player collider inside.

| Event | Signature |
| --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` |

## Prop events

Props carry both the `Prop` handle **and** the Unity `Collider` / `Collision`, which is useful because a prop can enter multiple triggers in your content.

| Event | Signature |
| --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision c)` |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision c)` |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision c)` |

## Portal events

| Event | Signature |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Networking events

| Event | Signature | Notes |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Fires when a game-server info update reports an owner change (`GSInfoHandler.OnGSInfoUpdate`). Dispatched via `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. |
| `OnInputReady` | `void OnInputReady()` | Fires every input frame, not once. Dispatched via `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Before the dispatch the host copies the current `CVRInputStruct` into guest memory. Overrides set with `CVRInput.Set*` inside this event are read back into the game only for the world VM. See [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Fires only on world VMs (`gameObject.scene.buildIndex == -1`). Dispatched via `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)`, a single argument, not the behaviour-list shape the others use. The guest-side dispatcher fans it out to every behaviour that defined the method. |

`OnReceiveMessage` is **not** an auto-detected event; you subscribe explicitly:

```csharp
void Start()
{
    Networking.OnReceiveMessage += HandleNetMessage;
}

void OnDestroy()
{
    Networking.OnReceiveMessage -= HandleNetMessage;
}

private void HandleNetMessage(Player sender, Span<byte> message)
{
    // parse and act
}
```

The host dispatches incoming payloads through the guest export `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`), which the shim converts into the delegate above. See [Networking](networking.md).

## Explicitly disallowed events

Stubbed to empty in `WasmScripting.WasmBehaviour` inside `#if !CVR_SCRIPTING_ENVIRONMENT` so they compile in Unity but never dispatch at runtime: `OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` and `OnApplicationPause(bool)`.

Defining them has no effect. Use `OnEnable` / `OnDisable` / `OnDestroy` for lifecycle hooks.

## Execution order

### `[DefaultExecutionOrder]`

The attribute never changes when your scripts run relative to Unity or other CVR systems. The host sends each update phase and each VM-wide game event as one call carrying the handles of all active behaviours (from an unordered set), so any ordering between behaviours inside one VM is up to the guest runtime, which is not part of the reference sources. Don't build logic that depends on the order between two behaviours; call the second one from the first instead.

### Post-phase events and additive scenes

Unity processes execution order **per scene**. When scenes load additively, each scene runs its full phase before the next:

| Order | Scene | What runs |
| --- | --- | --- |
| 1 | World scene (active) | `FixedUpdate`, then `Update`, then `LateUpdate` |
| 2 | Remote avatars, props and portals scene (additive) | `FixedUpdate`, then `Update`, then `LateUpdate` |
| 3 | Local avatar and `CVRFrameDriver` | `FixedUpdate` fires `PostFixedUpdate` for every subscriber (in subscription order), `Update` fires `PostUpdate`, `LateUpdate` fires `PostLateUpdate` |

This order matters when you sample a player's final pose: `PostLateUpdate` is the only place where local Avatar IK + Network IK have both been applied. It also matters when you write to shared state that one of the other scenes will read next frame; use the Post-phase variants for that.

Most scripts don't need to think about this. If you do, read [Unity's execution order docs](https://docs.unity3d.com/Manual/ExecutionOrder.html) alongside.

## Script-defined events reachable from UnityEvent UI bindings

Any public method on a `WasmBehaviour` can be the target of a Unity `UnityEvent` persistent call (e.g. `Button.onClick`, `Slider.onValueChanged`). At build time the persistent call is rewritten to `WasmRuntimeBehaviour.TriggerScriptEvent*(...)` which fires a `scripting_call_trigger_script_event*` export. See [Unity Events Rewiring](unity-events-rewiring.md). Supported argument types:

| Type | Setter | Trigger |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Void-signature persistent calls become `TriggerScriptEvent("Method")`.

## Source

| Source | Contents |
| --- | --- |
| `UnityEvents` | 47-flag `[Flags]` long enum, one bit per Unity event. |
| `GameEvents` | 22-flag `[Flags]` long enum, one bit per CVR game event. |
| `ScriptEvent` | Non-flag `int` enum, the values passed to `scripting_call_event`. Unity events occupy IDs 0 to 49, game events 200 to 221. |
| `WasmRuntimeBehaviour` | Unity `MonoBehaviour` callbacks that route into the VM. |
| `WasmVM` | `InitializeEvents`, per-event `Call*` methods, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage`, `CallOnWorldPermissionsChanged`. |

The `*Forwarder` classes in `WasmScripting.Proxies` are the engine-side forwarders for the ten Unity events (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`) that `WasmRuntimeBehaviour` attaches on demand.

## Related

[Runtime Lifecycle](runtime-lifecycle.md) shows where each event export is looked up on the VM. [Permissions](permissions.md) explains why any event body can throw `WasmAccessDeniedException` from a binding call. [Unity Events Rewiring](unity-events-rewiring.md) has the details for hooking UI widgets into script methods, and [Performance](performance.md) covers call costs inside event bodies.
