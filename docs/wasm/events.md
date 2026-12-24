---
title: Events
description: The Unity, physics, rendering and CVR game events a WasmBehaviour can handle, the events that never fire, and how execution order works.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
---

A WasmBehaviour receives an event when it has an instance method named after a value in the `UnityEvents` or `GameEvents` enum. The build finds these methods by reflection, and events you don't define are never dispatched to your script. Six Unity events are stubbed out and never fire. CVR adds post-phase events (`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`) that run after every Unity and CVR script has finished the matching phase.

## How detection works

When the CCK builds, `WasmBuildProcessor.ScanForUnityEvents` and `ScanForGameEvents` go through the `UnityEvents` and `GameEvents` enums and look for a method with each name.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

That code is from `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`). Matching is by name only, which the source marks as a known TODO. Public and private methods are both detected, but the scanner does not check parameter types, so a method with the right name and the wrong parameters can be handed mismatched arguments at runtime. Use exactly the signatures listed below.

The bitmask of detected events is stored in each `WasmBehaviourInfo.definedEvents`, and the union of `definedGameEvents` across every behaviour on the content root goes on `WasmVMAnchor.definedGameEvents`. At VM setup, `WasmVM.InitializeEvents` subscribes only to the `WasmGameEvents` delegates in that union, and `WasmRuntimeBehaviour` only attaches `BaseEventForwarder` components (`OnAnimatorIKForwarder`, `OnRenderImageForwarder`, ...) for the Unity events the behaviour implements. An event you don't use costs nothing at runtime.

## Unity lifecycle events

| Event | Signature | Notes |
| --- | --- | --- |
| `Awake` | `void Awake()` | Before `Start`. |
| `Start` | `void Start()` | After serialized state is restored. |
| `Update` | `void Update()` | Every frame. |
| `LateUpdate` | `void LateUpdate()` | After animations. |
| `FixedUpdate` | `void FixedUpdate()` | Physics step. In CVR, `Time.fixedDeltaTime` scales with the display refresh rate (30 to 144 Hz), so the rate varies but the timestep is consistent. |
| `OnEnable` | `void OnEnable()` | Behaviour enabled. |
| `OnDisable` | `void OnDisable()` | Behaviour disabled. |
| `OnDestroy` | `void OnDestroy()` | Before teardown. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Before state is snapshotted. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | After state is restored. |

### Post-phase events

| Event | Signature | Description |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Runs after all Unity and scene `Update` calls have finished. |
| `PostLateUpdate` | `void PostLateUpdate()` | Runs after all `LateUpdate` calls, including local Avatar IK and Network IK. The best place to sample a player's final pose. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Runs after all `FixedUpdate` calls. |

These are CVR's own addition, and they let a WASM script act after everything else in a phase. They have one catch to do with additive scenes, explained under [Execution order](#execution-order).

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

The CCK recognizes these names, but the current game build never sends them, in any content type, on desktop or in VR. Unity delivers `OnMouse*` messages only to a component that implements them, and the game's `WasmScripting.WasmRuntimeBehaviour` (in `Assembly-CSharp.dll`) implements none of them and has no event forwarder for them either. To handle clicks, read `CVRInput.InteractRight` and `CVRInput.GripRight` and raycast from the view (the [Prop Scripting Guide](prop-scripting.md#raycasting-from-a-prop) shows how), or use a `CVRInteractable` or a UI `Button` that calls an `[ExternallyVisible]` method (see [Unity Events Rewiring](unity-events-rewiring.md)).

## Animation, audio and transform events

| Event | Signature |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Player events

These fire for any player crossing triggers or colliding with objects inside this script's content root. They take a single argument, so the event does not tell you which trigger or collider was involved. When you need to know that, use Unity's `OnTriggerEnter(Collider)` on the specific trigger GameObject and filter for a player collider there.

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

Prop events pass both the `Prop` handle and the Unity `Collider` or `Collision`, which helps because a prop can enter several triggers in your content.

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
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Fires when a game-server info update reports an owner change (`GSInfoHandler.OnGSInfoUpdate`). Dispatched via `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. It only fires on a change, and in the current game build `Networking.GetInstanceOwner()` returns no real player, so a script cannot learn who the owner is before the first change. Don't use it to pick an authority or hand one over; [Networking](networking.md#authority-patterns) shows the lowest network id pattern that works. |
| `OnInputReady` | `void OnInputReady()` | Fires every input frame, not once. Dispatched via `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Before the dispatch the host copies the current `CVRInputStruct` into guest memory. Overrides set with `CVRInput.Set*` inside this event are read back into the game only for the world VM. See [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Fires only on world VMs (`gameObject.scene.buildIndex == -1`). Dispatched via `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)`, a single argument, not the behaviour-list shape the others use. The guest-side dispatcher fans it out to every behaviour that defined the method. |

`OnReceiveMessage` is not detected by name. You subscribe to it yourself.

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

The host passes incoming payloads to the guest export `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`), and the shim turns that into a call to the delegate above. [Networking](networking.md) covers the rest.

## Explicitly disallowed events

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` and `OnApplicationPause(bool)` are empty stubs in `WasmScripting.WasmBehaviour`, inside `#if !CVR_SCRIPTING_ENVIRONMENT`. They compile in Unity but are never dispatched at runtime, so defining them has no effect. Use `OnEnable`, `OnDisable` and `OnDestroy` for lifecycle hooks instead.

## Execution order

### `[DefaultExecutionOrder]`

The attribute never changes when your scripts run relative to Unity or other CVR systems. The host sends each update phase and each VM-wide game event as one call carrying the handles of all active behaviours, taken from an unordered set, so the order between behaviours inside one VM is up to the guest runtime, which is not part of the reference sources. Don't write logic that depends on one behaviour running before another; have the first one call the second instead.

### Post-phase events and additive scenes

Unity processes execution order per scene. When scenes load additively, each scene runs its full phase before the next one starts.

| Order | Scene | What runs |
| --- | --- | --- |
| 1 | World scene (active) | `FixedUpdate`, then `Update`, then `LateUpdate` |
| 2 | Remote avatars, props and portals scene (additive) | `FixedUpdate`, then `Update`, then `LateUpdate` |
| 3 | Local avatar and `CVRFrameDriver` | `FixedUpdate` fires `PostFixedUpdate` for every subscriber (in subscription order), `Update` fires `PostUpdate`, `LateUpdate` fires `PostLateUpdate` |

This matters when you sample a player's final pose, because `PostLateUpdate` is the only place where local Avatar IK and Network IK have both been applied. It also matters when you write to shared state that one of the other scenes reads next frame, and the post-phase events are the right place for that too.

Most scripts never need to think about this. If yours does, read [Unity's execution order docs](https://docs.unity3d.com/Manual/ExecutionOrder.html) alongside this section.

## Script-defined events reachable from UnityEvent UI bindings

Any public method on a `WasmBehaviour` can be the target of a Unity `UnityEvent` persistent call, such as `Button.onClick` or `Slider.onValueChanged`. At build time the persistent call is rewritten to `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, which calls a `scripting_call_trigger_script_event*` export ([Unity Events Rewiring](unity-events-rewiring.md) has the details). These argument types are supported:

| Type | Setter | Trigger |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

A persistent call with no argument becomes `TriggerScriptEvent("Method")`.

## Source

| Source | Contents |
| --- | --- |
| `UnityEvents` | 47-flag `[Flags]` long enum, one bit per Unity event. |
| `GameEvents` | 22-flag `[Flags]` long enum, one bit per CVR game event. |
| `ScriptEvent` | Non-flag `int` enum, the values passed to `scripting_call_event`. Unity events occupy IDs 0 to 49, game events 200 to 221. |
| `WasmRuntimeBehaviour` | Unity `MonoBehaviour` callbacks that route into the VM. |
| `WasmVM` | `InitializeEvents`, per-event `Call*` methods, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage`, `CallOnWorldPermissionsChanged`. |

The `*Forwarder` classes in `WasmScripting.Proxies` are the engine-side forwarders for the nine Unity events (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`) that `WasmRuntimeBehaviour` attaches on demand. The behaviour keeps its list of forwarders as a serialized field and only creates them when that list is empty, so a copy that already carries forwarders, such as one made with `Object.Instantiate`, does not get a second set. Destroying the behaviour destroys its forwarders too.

## Related

[Runtime Lifecycle](runtime-lifecycle.md) shows where the VM looks up each event export, and [Permissions](permissions.md) explains why a binding call in any event body can throw `WasmAccessDeniedException`. For hooking UI widgets to script methods see [Unity Events Rewiring](unity-events-rewiring.md), and for the cost of calls inside event bodies see [Performance](performance.md).
