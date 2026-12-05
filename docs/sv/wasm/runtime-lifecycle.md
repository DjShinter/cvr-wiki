---
title: Modulens livscykel
description: Så laddas WASM-modulen från WasmVMAnchor i CVR, så skickar värden händelser till skriptet och så avslutas det.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

Skriptets livscykel börjar med `WasmVMAnchor` på innehållsroten, där den kompilerade `WasmModuleAsset` finns. När innehållet laddas lägger CVR till en `WasmVM`, laddar eller kompilerar modulen, instansierar den med världs- eller prop-länkaren och anropar `scripting_create_instance` och `scripting_deserialize_instance` för varje skriptkomponent. Därefter driver värden skriptet genom att anropa `scripting_call_*`-exporterna vid händelser från Unity, fysiken och spelet.

## Faser

1. Vid bygget kompilerar [Byggprocessen](build-pipeline.md) din C#-kod till `Assets/WasmModule.wasm`, ersätter varje `WasmBehaviour` med en `WasmRuntimeBehaviour` och fyller i `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. När innehåll laddas använder `WasmScriptingBridge` två olika vägar. För props och avatarer körs en uppgift i innehållsladdaren (`SetupWasmOnGameObject`) som anropar `WasmVM.Setup` med `WasmManager.PropLinker`. För världen körs `SetupWasmInScene` efter händelsen som signalerar att scenen har laddats. Den använder `WasmManager.WorldLinker` för alla `WasmRuntimeBehaviour`-komponenter som samlades in när världen filtrerades.
3. Under VM-initieringen laddas modulen, en Store skapas och modulen instansieras. Sedan körs de exporterade initieringsfunktionerna, och varje skriptkomponent skapas och deserialiseras.
4. När händelser skickas kommer anropen till modulen från Unitys återanrop på `WasmVM` och `WasmRuntimeBehaviour` och från CVR:s spelhändelser.
5. Vid avveckling frigör `WasmVM.OnDestroy` Store och Module. När spelet avslutas frigör `WasmManager.OnDestroy` prop- och världslänkaren samt Engine och Config.

Om världen behandlas sent (`FilteredInCVRWorldAwake` är false) loggar bryggan "World processing was done late, WASM will not be available for this world." och hoppar över hela initieringen.

## Initiering per virtuell maskin

Det här är en förkortad version av `WasmVM.Setup` i `WasmVM`.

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

För props och avatarer laddas modulen och stubbarna läggs in i en bakgrundsuppgift i innehållsladdaren. Modulen instansieras på huvudtråden, där också alla anrop till den körs. Om ett undantag uppstår under initieringen loggas det och den virtuella maskinen får markeringen `IsCrashed`.

### Modulcache

`LoadCachedWasmModule` beräknar ett FNV-1a-hashvärde för modulens byte och letar efter en serialiserad modul i innehållets cache. Om modulen finns laddas den med `Module.DeserializeFile`. När klienten körs under Wine eller Proton läses den i stället från en bytearray med `Module.Deserialize`. Om modulen saknas kompileras den med `Module.FromBytes` och resultatet från `module.Serialize()` skrivs till cachen. Om cachen inte går att läsa kompileras modulen också.

### Stubbar för importer som saknas

`FillNonLinkedWithEmptyStubs` går igenom modulens funktionsimporter och ger varje import som länkaren saknar en stubb som nollställer returvärdena. Därför går det att ladda en propmodul som importerar en funktion som bara fungerar i världar, och att köra en modul som byggts med ett nyare CCK på en äldre klient.

## Instansiering per skriptkomponent

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` är klassens index i bygget. `WasmBuildProcessor` sorterar klasserna efter FNV-1a-hashvärdet för klassnamnet och numrerar dem från 0. Modulen använder sedan ID:t för att skapa rätt underklass. Om något av anropen avbryts med en WASM-trap loggas "WasmVM threw a trap exception", `IsCrashed` sätts och `WasmVM`-komponenten inaktiveras.

Skriptkomponenter som läggs till vid körtid med `WasmUtils.AddWasmBehaviour` initieras via `WasmRuntimeBehaviour.LateInitialize`.

## Exporter för händelser

`WasmVM.InitializeEvents` slår upp följande exporter i modulen en gång och cachar dem.

### Livscykeln i Unity

Händelser för en enskild skriptkomponent (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, renderings- och mushändelser med flera) går via exporten `scripting_call_event(handle, scriptEventId)`, där `scriptEventId` kommer från `WasmScripting.Enums.ScriptEvent`.

För uppdateringshändelser räcker ett enda anrop för att nå alla aktiva skriptkomponenter.

| Modulens export | Anropas från |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

Här pekar `behavioursPtr` på en `long[count]` med handtag till skriptkomponenterna. Värden allokerar arrayen i modulens minne vid varje anrop.

### Fysik

| Modulens export | Händelse |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

`colliderTypeId` kommer från `TypeMap`, så att modulen kan skapa ett omslag för den konkreta collidertypen.

### Skripthändelser

Omkopplade UnityEvents och `TriggerScriptEvent` använder följande exporter.

| Modulens export | Argument |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | Inget |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool som i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | Objekt i ett omslag |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | Händelseprenumerationer hos värden |

### Spelhändelser

| Modulens export | Betydelse |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned` samt utlösar- och kollisionshändelser för spelare |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | Utlösarhändelser för props |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | Kollisionshändelser för props |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange`, bara när instansägaren byts. `Networking.GetInstanceOwner()` ger ingen riktig spelare i det nuvarande spelbygget, så använd den inte för att avgöra vem som har skrivrätt (se [Nätverk](networking.md#authority-patterns)). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | Inkommande nätverksmeddelande |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | Bara för virtuella maskiner i världar |
| `CVR_Input_GetInputPointer() -> i32` | Adressen där värden skriver `CVRInputStruct`. Den läses en gång vid initieringen. |

Värden prenumererar bara på en spelhändelse när en skriptkomponent i modulen definierar den (`WasmVMAnchor.definedGameEvents`). Hela listan över händelser du kan använda finns på [Händelser](events.md).

## Steg vid varje anrop

Varje händelse skickas i fyra steg.

1. Avsluta anropet direkt om `IsCrashed` är satt. För uppdaterings- och spelhändelser gäller det också om ingen skriptkomponent är aktiv.
2. Anropa `StartEpochTimer()`. Den sätter `VMData.Current`, fyller på potten för beräkningstid och aktiverar tidsgränsen (se [Begränsningar](limits.md#compute-budget)).
3. För över argumenten till modulens minne och anropa exporten.
4. Anropa `StopEpochTimer()`. Den drar av tiden som gick åt från potten och försätter timertråden i vänteläge.

I det här bygget fångas `TrapException` bara under initiering, skapande och deserialisering. En WASM-trap under en vanlig händelse skrivs till Unitys logg, och den virtuella maskinen får ingen kraschmarkering.

## Så hanteras undantag

Varje bindning omsluter sin kod med `try`/`catch` och skickar undantagen till `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` loggar undantaget som ett fel, letar upp ett numeriskt ID för undantagstypen genom att gå igenom dess basklasser, skriver meddelandet i UTF-8 till modulens minne med `scripting_alloc` och anropar `scripting_raise_exception(id, msgPtr, msgLen)`. I det här bygget registrerar `BindingManager.Initialize` bara `System.Exception`, med ID 1. Ditt skript får därför alltid ett generellt undantag med värdens meddelande. Om du fångar de här undantagen, använd meddelandet för att skilja dem åt. Typen är densamma för alla.

## Avveckling

`WasmRuntimeBehaviour` skickar vidare `OnDestroy` till modulen om skriptkomponenten har definierat händelsen. Sedan sätter `WasmVM.OnDestroy` flaggan `Disposed`, avslutar prenumerationerna på uppdateringar per bildruta, spelhändelser, insignaler och världsbehörigheter, kopplar bort värdens händelsehanterare, nollställer `VMData.Current`, frigör Store och Module och anropar `WasmNetworkManager.UnregisterVM`. När spelet avslutas frigör `WasmManager.OnDestroy` prop- och världslänkaren samt Engine och Config och stoppar timertråden.

När en värld tas ur minnet återställer `WasmGlobalStateGuards.RestoreAll()` också det globala tillstånd som världsskripten har ändrat (se [Begränsningar](limits.md#guards)).

## Källa

| Källa | Innehåll |
| --- | --- |
| `WasmVM` | Initiering, modulcache, händelser, pott för beräkningstid och avveckling |
| `WasmRuntimeBehaviour` | Unity-återanrop per skriptkomponent |
| `VMData` | Data per virtuell maskin som bindningarna läser |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Koppling till innehållsladdningen och val av länkare |

## Relaterat

[Händelser](events.md) listar vilka händelser du kan använda i skript. [Arkitektur](architecture.md) visar hur delarna kopplas ihop, och [Behörigheter](permissions.md) tar upp vilka undantag en bindning kan kasta.
