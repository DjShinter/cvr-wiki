---
title: Lifecycle ng runtime
description: Ang nangyayari sa CVR WASM script mula sa pag-load ng module sa WasmVMAnchor hanggang sa pag-dispatch ng mga event ng host at paglilinis ng runtime.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

Nagsisimula ang lifecycle ng script sa `WasmVMAnchor` sa root ng content, kung saan nakalagay ang na-compile na `WasmModuleAsset`. Pag-load ng content, nagdaragdag ang CVR ng `WasmVM`, nilo-load o kino-compile ang module, at gumagawa ng instance nito gamit ang world linker o prop linker. Tinatawag din nito ang `scripting_create_instance` at `scripting_deserialize_instance` para sa bawat behaviour. Mula roon, pinatatakbo ng host ang script sa pamamagitan ng pagtawag sa mga export na `scripting_call_*` para sa mga event ng Unity, physics at laro.

## Mga yugto

1. Habang nagbi-build, kino-compile ng [Build pipeline](build-pipeline.md) ang C# code mo papuntang `Assets/WasmModule.wasm`, pinapalitan ang bawat `WasmBehaviour` ng `WasmRuntimeBehaviour`, at pinupunan ang `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. Sa pag-load ng content, kumakabit ang `WasmScriptingBridge` sa dalawang daloy. Dumadaan ang mga prop at avatar sa task ng content loader (`SetupWasmOnGameObject`) na nagpapatakbo ng `WasmVM.Setup` gamit ang `WasmManager.PropLinker`. Sa world, tumatakbo ang `SetupWasmInScene` pagkatapos ng event ng pag-load ng scene. Ginagamit nito ang `WasmManager.WorldLinker` para sa lahat ng `WasmRuntimeBehaviour` na nakalap habang fini-filter ang world.
3. Sa pag-set up ng VM, nilo-load ang module, ginagawa ang Store at ang instance ng module, at pinapatakbo ang mga export para sa initialization. Pagkatapos, ginagawa ang bawat behaviour at dini-deserialize ang state nito.
4. Sa pag-dispatch ng event, tumatawag sa guest ang mga callback ng Unity sa `WasmVM` at `WasmRuntimeBehaviour`, pati ang mga event sa laro ng CVR.
5. Sa paglilinis ng runtime, dini-dispose ng `WasmVM.OnDestroy` ang Store at Module. Sa pagsara ng laro, dini-dispose ng `WasmManager.OnDestroy` ang mga linker, ang Engine at ang Config.

Kapag huli nang naproseso ang world (false ang `FilteredInCVRWorldAwake`), nila-log ng bridge ang "World processing was done late, WASM will not be available for this world." at nilalaktawan ang buong setup.

## Pag-set up ng bawat VM

Ito ang pinaikling `WasmVM.Setup` sa `WasmVM`.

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

Para sa mga prop at avatar, sa worker task ng content loader nangyayari ang pag-load ng module at paglalagay ng mga stub. Sa main thread naman ginagawa ang instance at tumatakbo ang bawat tawag sa guest. Kapag may exception habang sine-set up ang VM, nila-log ito at sine-set ang `IsCrashed` ng VM.

### Cache ng module

Kinukuha ng `LoadCachedWasmModule` ang hash ng mga byte ng module gamit ang FNV-1a at naghahanap ng na-serialize na module sa path ng cache ng content. Kapag may nahanap, nilo-load iyon gamit ang `Module.DeserializeFile`. Kung tumatakbo ang client sa Wine o Proton, ginagamit ang `Module.Deserialize` mula sa byte array. Kapag walang nahanap, nagko-compile ito gamit ang `Module.FromBytes` at isinusulat sa cache ang resulta ng `module.Serialize()`. Kapag pumalya ang pagbasa sa cache, magko-compile din ito.

### Paglalagay ng mga stub

Sinusuri ng `FillNonLinkedWithEmptyStubs` ang mga function import ng module at nilalagyan ng stub ang bawat import na walang depinisyon sa linker. Nililinis ng stub ang mga slot para sa resulta. Kaya naglo-load pa rin ang prop module na nag-i-import ng function na para lang sa world, at tumatakbo pa rin sa mas lumang client ang module na na-build gamit ang mas bagong CCK.

## Paggawa ng instance ng bawat behaviour

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

Ang `behaviourId` ang index ng class ng behaviour sa build. Inaayos ng `WasmBuildProcessor` ang mga class ayon sa FNV-1a hash ng pangalan ng class at nilalagyan ang mga ito ng numero mula 0. Ginagamit ng guest ang ID para gawin ang tamang subclass. Kapag nagkaroon ng trap sa alinmang tawag, nila-log ang "WasmVM threw a trap exception", sine-set ang `IsCrashed` at dini-disable ang component na `WasmVM`.

Dumadaan sa `WasmRuntimeBehaviour.LateInitialize` ang mga behaviour na idinaragdag sa runtime gamit ang `WasmUtils.AddWasmBehaviour`.

## Talaan ng mga export para sa event

Minsang hinahanap ng `WasmVM.InitializeEvents` ang mga sumusunod na export ng guest at inilalagay ang mga ito sa cache.

### Lifecycle ng Unity

Dumadaan sa iisang export ang mga event para sa bawat behaviour (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, mga event ng pag-render at mouse, at iba pa). Ito ang `scripting_call_event(handle, scriptEventId)`, kung saan galing sa `WasmScripting.Enums.ScriptEvent` ang `scriptEventId`.

Para sa mga event ng update, sapat ang isang tawag para maabot ang lahat ng aktibong behaviour.

| Export ng guest | Tumatawag |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

Dito, nakaturo ang `behavioursPtr` sa isang `long[count]` na naglalaman ng mga handle ng behaviour. Naglalaan ang host ng array na ito sa guest memory sa bawat tawag.

### Physics

| Export ng guest | Katumbas na event |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

Galing sa `TypeMap` ang `colliderTypeId` para mabalot ng guest ang mismong type ng collider.

### Mga event ng script

Ito ang ginagamit ng mga na-redirect na UnityEvent at ng `TriggerScriptEvent`.

| Export ng guest | Argument |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | wala |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool bilang i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | object na may wrapper |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | mga subscription sa event sa host |

### Mga event sa laro

| Export ng guest | Gamit |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, mga trigger event at collision event ng manlalaro |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | mga trigger event ng prop |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | mga collision event ng prop |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange`, kapag may nagbago lang. Walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro, kaya huwag itong gawing batayan ng awtoridad (tingnan ang [Networking](networking.md#authority-patterns)) |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | papasok na mensahe sa network |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | para lang sa mga VM ng world |
| `CVR_Input_GetInputPointer() -> i32` | Binabasa nang isang beses sa initialization para malaman kung saan isinusulat ng host ang `CVRInputStruct` |

Nagsu-subscribe lang ang host sa event sa laro kung may behaviour sa module na nagde-define nito (`WasmVMAnchor.definedGameEvents`). Nasa [Mga event](events.md) ang buong listahan ng magagamit mo sa script.

## Pagkakasunod ng bawat tawag

Pareho ang apat na hakbang sa bawat pag-dispatch.

1. Bumalik agad kung naka-set ang `IsCrashed`. Para sa mga event ng update at ng laro, bumalik din kung walang aktibong behaviour.
2. Tawagin ang `StartEpochTimer()`. Sine-set nito ang `VMData.Current`, dinaragdagan ang laman ng compute bucket at pinapagana ang limitasyon ng budget (tingnan ang [Mga limitasyon](limits.md#compute-budget)).
3. I-marshal ang mga argument papunta sa guest memory at tawagin ang export.
4. Tawagin ang `StopEpochTimer()`. Ibinabawas nito ang nagamit na oras sa bucket at pinahihintay ang thread ng timer.

Sa build na ito, sa setup, paggawa ng instance at deserialization lang sinasalo ang `TrapException`. Kung may trap habang tumatakbo ang isang karaniwang event, napupunta ito sa log ng Unity at hindi minamarkahang nag-crash ang VM.

## Daloy ng mga exception

Nakabalot sa `try`/`catch` ang katawan ng bawat binding. Ipinapasa nito ang mga exception sa `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

Nila-log ng `RaiseException` ang exception bilang error, hinahanap ang numerong ID para sa type ng exception (sinusundan ang mga base type), isinusulat ang mensaheng UTF-8 sa guest memory gamit ang `scripting_alloc`, at tinatawag ang `scripting_raise_exception(id, msgPtr, msgLen)`. Sa build na ito, `System.Exception` lang ang nirerehistro ng `BindingManager.Initialize`, gamit ang ID na 1. Kaya generic na exception na may mensahe ng host ang laging natatanggap ng script mo. Kung sasaluhin mo ang exception, gamitin ang mensahe para makilala kung anong error ang nangyari.

## Paglilinis ng runtime

Ipinapasa ng `WasmRuntimeBehaviour` ang `OnDestroy` sa guest kung may depinisyon nito ang behaviour. Pagkatapos, sine-set ng `WasmVM.OnDestroy` ang `Disposed`, kinakansela ang mga subscription sa frame driver, mga event sa laro, input at mga pahintulot ng world, at inaalis ang mga event handler ng host. Nililinis din nito ang `VMData.Current`, dini-dispose ang Store at Module, at tinatawag ang `WasmNetworkManager.UnregisterVM`. Sa pagsara ng laro, dini-dispose ng `WasmManager.OnDestroy` ang parehong linker, ang Engine at ang Config, at pinatitigil ang thread ng timer.

Kapag na-unload ang world, nire-reset din ng `WasmGlobalStateGuards.RestoreAll()` ang global na state na binago ng mga script ng world (tingnan ang [Mga limitasyon](limits.md#guards)).

## Source

| Source | Nilalaman |
| --- | --- |
| `WasmVM` | Setup, cache ng module, mga event, compute bucket at paglilinis ng runtime |
| `WasmRuntimeBehaviour` | Mga callback ng Unity para sa bawat behaviour |
| `VMData` | Data ng bawat VM na binabasa ng mga binding |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Pagkabit sa proseso ng pag-load ng content at pagpili ng linker |

## Kaugnay na mga page

Nasa [Mga event](events.md) ang listahan ng mga event na magagamit mo sa script. Ipinapakita sa [Arkitektura](architecture.md) kung paano magkakaugnay ang mga bahagi ng runtime, at sa [Mga pahintulot](permissions.md) kung anong mga exception ang puwedeng i-throw ng binding.
