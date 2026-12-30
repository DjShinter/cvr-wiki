---
title: Runtime Lifecycle
description: What happens to a CVR WASM script between the module on its WasmVMAnchor, the events the host dispatches into it, and teardown.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
---

A script's life starts with the `WasmVMAnchor` on the content root, which holds the compiled `WasmModuleAsset`. When the content loads, CVR adds a `WasmVM`, loads or compiles the module, instantiates it against the world or prop linker, and calls `scripting_create_instance` and `scripting_deserialize_instance` for every behaviour. From then on the host drives the script by calling `scripting_call_*` exports for Unity, physics and game events.

## Stages

1. Build time: the [Build Pipeline](build-pipeline.md) compiles your C# into `Assets/WasmModule.wasm`, replaces each `WasmBehaviour` with a `WasmRuntimeBehaviour`, and fills the `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. Content load: `WasmScriptingBridge` hooks two paths. Props and avatars go through a content-loader task (`SetupWasmOnGameObject`) that runs `WasmVM.Setup` with `WasmManager.PropLinker`. The world runs `SetupWasmInScene` after the scene load event, with `WasmManager.WorldLinker`, for all `WasmRuntimeBehaviour`s collected while the world was filtered.
3. VM setup: the module is loaded, the Store is created and the module instantiated, the init exports run, and every behaviour is created and deserialized.
4. Event dispatch: Unity callbacks on `WasmVM` and `WasmRuntimeBehaviour`, plus CVR game events, call into the guest.
5. Teardown: `WasmVM.OnDestroy` disposes the Store and Module, and at quit `WasmManager.OnDestroy` disposes the linkers, Engine and Config.

If a world is processed late (`FilteredInCVRWorldAwake` is false), the bridge logs "World processing was done late, WASM will not be available for this world." and skips setup entirely.

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), the viewer's Scripts content filter decides whether an avatar or prop script starts at all. When it filters your content, the `WasmVMAnchor` and every `WasmRuntimeBehaviour` are removed while the content loads, so the module never loads and none of your events run. There is no WASM startup error for this; with the experimental content filter verbose logging setting on, the log lists the removed components; by default scripts run only on friends' content and your own. Force showing an avatar keeps its scripts, force showing a prop doesn't, and world scripts are never filtered.
:::

## Setup (per VM)

This is `WasmVM.Setup` in `WasmVM`, shortened:

```csharp
LoadCachedWasmModule(assetInfo, moduleAsset, out _module);
_store = new Store(WasmManager.Engine);
FillNonLinkedWithEmptyStubs(linker, _store, _module);
MTJobManager.RunOnMainThread("InitializeVM", () => {
    _accessManager = new WasmAccessManager(rootTransform);
    StartEpochTimer();
    _instance = linker.Instantiate(_store, _module);
    _data = new VMData { VM = this, AccessManager = _accessManager,
        Memory = _instance.GetMemory("memory"),
        GuestAlloc = _instance.GetFunction<int, int>("scripting_alloc"),
        GuestRaiseException = _instance.GetAction<int, int, int>("scripting_raise_exception") };
    _instance.GetAction("_initialize")?.Invoke();
    _instance.GetAction("scripting_initialize")?.Invoke();
    // look up scripting_create_instance / scripting_deserialize_instance
    InitializeEvents();
    WasmNetworkManager.RegisterVM(this);
    // CreateInstance for every behaviour, then DeserializeInstance for every behaviour
    StopEpochTimer();
}, true);
```

For props and avatars, loading the module and filling stubs happen on a content-loader worker task, while instantiation and every guest call run on the main thread. Any exception during setup is logged and marks the VM `IsCrashed`.

### Module cache

`LoadCachedWasmModule` hashes the module bytes with FNV-1a and looks for a serialized module under the content's cache path. On a hit it loads that with `Module.DeserializeFile`, or with `Module.Deserialize` from a byte array when the client runs under Wine or Proton. On a miss it compiles with `Module.FromBytes` and writes `module.Serialize()` back to the cache, and if reading the cache fails it falls back to compiling.

### Stub filling

`FillNonLinkedWithEmptyStubs` walks the module's function imports and gives every import the linker does not define a stub that clears its result slots. That is why a prop module that imports a world-only function still loads, and why a module built against a newer CCK still runs on an older client.

## Per-behaviour instantiation

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` is the index of the behaviour's class in the build. `WasmBuildProcessor` sorts classes by the FNV-1a hash of the class name and numbers them from 0, and the guest uses the ID to create the right subclass. A trap in either call logs "WasmVM threw a trap exception", sets `IsCrashed` and disables the `WasmVM` component.

Behaviours added at runtime with `WasmUtils.AddWasmBehaviour` take a different route, through `WasmRuntimeBehaviour.LateInitialize`.

## Event export table

`WasmVM.InitializeEvents` looks up the following guest exports once and caches them.

### Unity lifecycle

Per-behaviour events (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, render and mouse events, ...) all go through a single export, `scripting_call_event(handle, scriptEventId)`, where `scriptEventId` comes from `WasmScripting.Enums.ScriptEvent`.

The update family is different: one call fans out to every active behaviour.

| Guest export | Called from |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

Here `behavioursPtr` points at a `long[count]` of behaviour handles, which the host allocates in guest memory for each call.

### Physics

| Guest export | Meaning |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

`colliderTypeId` comes from `TypeMap`, so the guest can wrap the concrete collider type.

### Script events

Rewired UnityEvents and `TriggerScriptEvent` use these:

| Guest export | Argument |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | none |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool as i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | wrapped object |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | host-side event subscriptions |

### Game events

| Guest export | Meaning |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, player trigger and collision events |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | prop trigger events |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | prop collision events |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange`, only on a change; `Networking.GetInstanceOwner()` returns no real player in the current game build, so don't build authority on it (see [Networking](networking.md#authority-patterns)) |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | incoming network message |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | world VMs only |
| `CVR_Input_GetInputPointer() -> i32` | read once at init: where the host writes `CVRInputStruct` |

A game event is only subscribed when some behaviour in the module defines it (`WasmVMAnchor.definedGameEvents`). The full author-facing list is on [Events](events.md).

## Per-call sequence

Every dispatch goes through the same four steps:

1. Return early if `IsCrashed` is set (and, for update and game events, if no behaviour is active).
2. Call `StartEpochTimer()`, which sets `VMData.Current`, refills the compute bucket and arms the budget (see [Limits](limits.md#compute-budget)).
3. Marshal the arguments into guest memory and invoke the export.
4. Call `StopEpochTimer()`, which subtracts the time spent from the bucket and parks the timer thread.

In this build only setup, create and deserialize catch `TrapException`. A trap during a normal event goes to Unity's log and the VM is not marked crashed.

## Exception flow

Every binding wraps its body in `try`/`catch` and hands exceptions to `WasmBindingUtils.RaiseException`:

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` logs the exception as an error, looks up a numeric ID for the exception type (walking base types), writes the UTF-8 message into guest memory with `scripting_alloc`, and calls `scripting_raise_exception(id, msgPtr, msgLen)`. In this build `BindingManager.Initialize` registers only `System.Exception`, as ID 1, so your script always receives a generic exception carrying the host message. If you catch these, match on the message rather than the type.

## Teardown

`WasmRuntimeBehaviour` forwards `OnDestroy` to the guest if the behaviour defined it. `WasmVM.OnDestroy` then sets `Disposed`, unhooks the frame-driver, game-event, input and world-permission subscriptions, detaches host event handlers, clears `VMData.Current`, disposes the Store and Module, and calls `WasmNetworkManager.UnregisterVM`. At quit, `WasmManager.OnDestroy` disposes both linkers, the Engine and the Config, and stops the timer thread.

When a world unloads, `WasmGlobalStateGuards.RestoreAll()` also resets the global state that world scripts changed (see [Limits](limits.md#guards)).

## Source

| Source | Contents |
| --- | --- |
| `WasmVM` | Setup, module cache, events, compute bucket, teardown |
| `WasmRuntimeBehaviour` | Per-behaviour Unity callbacks |
| `VMData` | Per-VM data read by bindings |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Content-load wiring and linker choice |

## Related

[Events](events.md) has the author-facing event list, [Architecture](architecture.md) the static wiring, and [Permissions](permissions.md) what a binding can throw.
