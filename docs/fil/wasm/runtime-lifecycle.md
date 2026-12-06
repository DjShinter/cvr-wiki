---
title: Lifecycle ng runtime
description: Mga yugto ng pagpapatakbo ng CVR WASM script, mula sa module na nasa WasmVMAnchor at mga event na ipinapadala ng host hanggang sa paglilinis ng runtime.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

Sa `WasmVMAnchor` na nasa root ng content nagsisimula ang lifecycle ng script, dahil naroon ang na-compile na `WasmModuleAsset`. Kapag nag-load ang content, nagdaragdag ang CVR ng `WasmVM` at nilo-load o kino-compile ang module bago ito gawan ng instance gamit ang world linker o prop linker. Tinatawag ng CVR ang `scripting_create_instance` at `scripting_deserialize_instance` para sa bawat behaviour. Mula rito, pinapatakbo ng host ang script sa pagtawag sa mga export na `scripting_call_*` tuwing may event sa Unity, physics o laro.

## Mga yugto ng lifecycle [#stages]

1. Sa [Build pipeline ng WASM](build-pipeline.md), kino-compile ang C# code upang mabuo ang `Assets/WasmModule.wasm`. Pinapalitan din ang bawat `WasmBehaviour` ng `WasmRuntimeBehaviour` at pinupunan ang mga field ng `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. Nakakabit ang `WasmScriptingBridge` sa dalawang daloy ng pag-load ng content. Para sa mga prop at avatar, pinapatakbo ng task ng content loader (`SetupWasmOnGameObject`) ang `WasmVM.Setup` gamit ang `WasmManager.PropLinker`. Para sa world, tumatakbo ang `SetupWasmInScene` pagkaraan ng event ng pag-load ng scene at ginagamit ang `WasmManager.WorldLinker` para sa lahat ng `WasmRuntimeBehaviour` na nakalap habang sinasala ang world.
3. Sa pag-set up ng VM, nilo-load ang module at ginagawa ang Store at ang instance ng module bago patakbuhin ang mga export para sa initialization. Saka ginagawa ang bawat behaviour at dini-deserialize ang state nito.
4. Dumadaan ang pag-dispatch ng event sa mga callback ng Unity sa `WasmVM` at `WasmRuntimeBehaviour` at sa mga event sa laro ng CVR, na pawang nagreresulta sa tawag sa guest.
5. Sa paglilinis ng runtime, dini-dispose ng `WasmVM.OnDestroy` ang Store at Module, at kapag isinara ang laro, dini-dispose ng `WasmManager.OnDestroy` ang mga linker, ang Engine at ang Config.

Kung nahuli ang pagproseso sa world (false ang `FilteredInCVRWorldAwake`), nilalaktawan ng bridge ang buong setup matapos isulat sa log ang mensaheng "World processing was done late, WASM will not be available for this world."

## Pag-set up ng bawat VM [#setup-per-vm]

Ipinapakita rito ang pinaikling bersiyon ng `WasmVM.Setup` sa `WasmVM`.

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

Para sa mga prop at avatar, ang worker task ng content loader ang naglo-load ng module at naglalagay ng mga stub, samantalang sa main thread ginagawa ang instance at isinasagawa ang lahat ng tawag sa guest. Kung may exception habang sine-set up ang VM, itinatala ito sa log at itinatakda ang `IsCrashed` ng VM.

### Cache ng module [#module-cache]

Gumagamit ang `LoadCachedWasmModule` ng FNV-1a upang kunin ang hash ng mga byte ng module at hanapin ang na-serialize na module sa path ng cache ng content. Kapag nasa cache ang module, nilo-load ito ng `Module.DeserializeFile`, o binabasa mula sa byte array gamit ang `Module.Deserialize` kung tumatakbo ang client sa Wine o Proton. Kapag wala sa cache ang module, kino-compile ito gamit ang `Module.FromBytes` at isinusulat sa cache ang resulta ng `module.Serialize()`. Sa pag-compile din bumabalik ang method kung mabigo ang pagbasa sa cache.

### Paglalagay ng mga stub [#stub-filling]

Sinusuri ng `FillNonLinkedWithEmptyStubs` ang mga ini-import na function ng module. Bawat import na walang depinisyon sa linker ay binibigyan nito ng stub na nagse-zero sa mga slot para sa resulta. Dahil dito, naglo-load pa rin ang prop module kahit nag-i-import ito ng function na para lamang sa world, at tumatakbo pa rin sa mas lumang client ang module na na-build gamit ang mas bagong CCK.

## Paggawa ng instance ng bawat behaviour [#per-behaviour-instantiation]

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

Index ng class ng behaviour sa build ang `behaviourId`. Inaayos ng `WasmBuildProcessor` ang mga class ayon sa FNV-1a hash ng pangalan ng bawat isa at binibilangan ang mga ito simula sa 0, kaya nagagamit ng guest ang ID sa paggawa ng instance ng tamang subclass. Kung may trap sa alinman sa dalawang tawag, isinusulat sa log ang "WasmVM threw a trap exception", itinatakda ang `IsCrashed` at dini-disable ang component na `WasmVM`.

Sa `WasmRuntimeBehaviour.LateInitialize` isinasagawa ang initialization ng mga behaviour na idinaragdag sa runtime gamit ang `WasmUtils.AddWasmBehaviour`.

## Talaan ng mga guest export para sa event [#event-export-table]

Isang beses lang hinahanap ng `WasmVM.InitializeEvents` ang mga sumusunod na guest export at iniimbak ang mga ito sa cache para sa mga susunod na tawag.

### Lifecycle ng Unity [#unity-lifecycle]

Dumaraan sa iisang export ang mga event na ipinapadala sa bawat behaviour (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, mga event sa pag-render at mga event ng mouse, at iba pa). Sa tawag na `scripting_call_event(handle, scriptEventId)`, mula sa `WasmScripting.Enums.ScriptEvent` ang `scriptEventId`.

Sa mga update event naman, iisang tawag ang naghahatid ng event sa lahat ng aktibong behaviour.

| Export ng guest | Tumatawag |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

Nakaturo ang `behavioursPtr` sa `long[count]` na naglalaman ng mga handle ng behaviour, at sa bawat tawag ay naglalaan ang host ng array na ito sa guest memory.

### Physics [#physics]

| Export ng guest | Katumbas na event |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

Mula sa `TypeMap` ang `colliderTypeId`, na ginagamit ng guest para gawan ng wrapper ang aktuwal na type ng collider.

### Mga event ng script [#script-events]

Ginagamit ng mga na-redirect na UnityEvent at ng `TriggerScriptEvent` ang mga sumusunod na export.

| Export ng guest | Argument |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | wala |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool bilang i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | object na may wrapper |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | mga subscription sa event sa host |

### Mga event sa laro [#game-events]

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

Nagsu-subscribe lamang ang host sa isang event sa laro kung may behaviour sa module na may depinisyon ng event na iyon (`WasmVMAnchor.definedGameEvents`). Nasa [Mga Event](events.md) ang buong listahan ng mga event na magagamit sa script.

## Pagkakasunod-sunod ng mga hakbang sa bawat tawag [#per-call-sequence]

Bawat pag-dispatch ng event ay dumaraan sa apat na hakbang.

1. Nagtatapos agad ang tawag kung nakatakda ang `IsCrashed` o, para sa mga update event at event sa laro, kung walang aktibong behaviour.
2. Tinatawag ang `StartEpochTimer()` upang itakda ang `VMData.Current`, dagdagan ang natitirang oras sa compute bucket at simulang ipatupad ang limitasyon sa oras (tingnan ang [Mga limitasyon](limits.md#compute-budget)).
3. Mina-marshal ang mga argument sa guest memory bago tawagin ang export.
4. Tinatawag ang `StopEpochTimer()` upang ibawas sa compute bucket ang nagamit na oras at ihinto muna ang thread ng timer.

Sa build na ito, sinasalo lamang ang `TrapException` sa setup, paggawa ng instance at deserialization. Kapag nagkaroon ng trap sa karaniwang event, naitatala ito sa log ng Unity at hindi tinatandaang nag-crash ang VM.

## Daloy ng mga exception [#exception-flow]

Gumagamit ang bawat binding ng `try`/`catch` sa katawan nito upang maipasa ang mga exception sa `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

Itinatala ng `RaiseException` ang exception bilang error sa log at hinahanap ang numerong ID ng type ng exception sa pagsunod sa hanay ng mga base type. Isinusulat nito ang mensaheng UTF-8 sa guest memory gamit ang `scripting_alloc` bago tawagin ang `scripting_raise_exception(id, msgPtr, msgLen)`. Dahil `System.Exception` lamang ang nirerehistro ng `BindingManager.Initialize` sa build na ito, na may ID na 1, laging generic na exception na may mensahe ng host ang natatanggap ng script. Kung sasaluhin ng script ang exception, gamitin ang mensahe bilang batayan sa pagtukoy nito dahil pare-pareho ang type na natatanggap.

## Paglilinis ng runtime [#teardown]

Ipinapasa ng `WasmRuntimeBehaviour` ang `OnDestroy` sa guest kung may depinisyon ng event na iyon ang behaviour. Saka itinatakda ng `WasmVM.OnDestroy` ang `Disposed`, inaalis ang mga subscription sa frame driver, mga event sa laro, input at mga pahintulot sa world, at dinidiskonekta ang mga event handler ng host. Nililinis din nito ang `VMData.Current` at dini-dispose ang Store at Module bago tawagin ang `WasmNetworkManager.UnregisterVM`. Kapag isinara ang laro, dini-dispose ng `WasmManager.OnDestroy` ang dalawang linker, ang Engine at ang Config, at pinatitigil ang thread ng timer.

Sa pag-unload ng world, ibinabalik din ng `WasmGlobalStateGuards.RestoreAll()` sa dating mga value ang global na state na binago ng mga script ng world (tingnan ang [Mga limitasyon](limits.md#guards)).

## Pinagmulan [#source]

| Source | Nilalaman |
| --- | --- |
| `WasmVM` | Setup, cache ng module, mga event, compute bucket at paglilinis ng runtime |
| `WasmRuntimeBehaviour` | Mga callback ng Unity para sa bawat behaviour |
| `VMData` | Data ng bawat VM na binabasa ng mga binding |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Pagkabit sa proseso ng pag-load ng content at pagpili ng linker |

## Mga kaugnay na pahina [#related]

Nakalista sa [Mga Event](events.md) ang mga event na magagamit sa pagsulat ng script. Makikita naman sa [Arkitektura ng WASM](architecture.md) kung paano magkakaugnay ang mga bahagi ng runtime, at sa [Mga Pahintulot at Pagkontrol sa Access](permissions.md) kung anong mga exception ang maaaring ilabas ng isang binding.
