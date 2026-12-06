---
title: Modulens livscykel
description: WASM-skriptets livscykel i CVR, från modulen på WasmVMAnchor via värdens händelseanrop till avvecklingen.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

På innehållets rotobjekt sitter komponenten `WasmVMAnchor`, som håller den kompilerade modulresursen `WasmModuleAsset`. När innehållet läses in lägger CVR till en `WasmVM` och laddar eller kompilerar modulen. CVR instansierar sedan modulen med världslänkaren eller proplänkaren och anropar `scripting_create_instance` och `scripting_deserialize_instance` för varje skriptkomponent. Därefter anropar värden modulens `scripting_call_*`-exporter när Unity, fysiken eller spelet utlöser händelser som skriptet ska hantera.

## Livscykelns faser [#stages]

1. [Byggprocessen](build-pipeline.md) kompilerar C#-koden till `Assets/WasmModule.wasm`, ersätter varje `WasmBehaviour` med en `WasmRuntimeBehaviour` och fyller i fälten på `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. `WasmScriptingBridge` kopplar in WASM på olika ställen beroende på vilken typ av innehåll som läses in. För props och avatarer anropar uppgiften `SetupWasmOnGameObject` i innehållsladdaren metoden `WasmVM.Setup` med `WasmManager.PropLinker`. Efter världsscenens inläsningshändelse körs `SetupWasmInScene` med `WasmManager.WorldLinker` för samtliga komponenter av typen `WasmRuntimeBehaviour` som samlades in när världen filtrerades.
3. När den virtuella maskinen initieras läses modulen in, en Store-instans skapas och modulen instansieras. Sedan körs de exporterade initieringsfunktionerna innan skriptkomponenterna skapas och deserialiseras.
4. Unitys återanrop på `WasmVM` och `WasmRuntimeBehaviour` samt CVR:s spelhändelser förmedlas till modulen genom anrop till dess exporter.
5. När den virtuella maskinen avvecklas frigör `WasmVM.OnDestroy` Store-instansen och Module-instansen. När spelet stängs frigör `WasmManager.OnDestroy` proplänkaren, världslänkaren, Engine och Config.

Om världen bearbetas för sent (`FilteredInCVRWorldAwake` har värdet false) loggar bryggan ”World processing was done late, WASM will not be available for this world.” och hoppar över WASM-initieringen helt.

## Initiering per virtuell maskin [#setup-per-vm]

Utdraget ur `WasmVM.Setup` visar i korthet hur `WasmVM` initieras.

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

För props och avatarer sköter en bakgrundsuppgift i innehållsladdaren modulens inläsning och tilldelningen av stubbar, medan instansieringen och samtliga anrop till modulen körs på huvudtråden. Alla undantag under initieringen loggas och leder till att den virtuella maskinen markeras med `IsCrashed`.

### Modulcache [#module-cache]

`LoadCachedWasmModule` beräknar ett FNV-1a-hashvärde utifrån modulens byte och söker efter en serialiserad version av modulen i innehållets cache. Finns den där läses den in med `Module.DeserializeFile`, eller från en bytearray med `Module.Deserialize` om klienten körs under Wine eller Proton. Saknas modulen i cachen kompileras den med `Module.FromBytes` och resultatet från `module.Serialize()` skrivs till cachen. Kompilering används även om cachen inte går att läsa.

### Stubbar för importer utan bindning [#stub-filling]

`FillNonLinkedWithEmptyStubs` går igenom modulens funktionsimporter och tilldelar alla importer som länkaren saknar en stubb som nollställer utrymmet för returvärdena. Därmed kan en WASM-modul för en prop läsas in även om den importerar en funktion som bara fungerar i världar. Av samma skäl kan en äldre klient köra moduler som byggts med en nyare version av CCK.

## Instansiering per skriptkomponent [#per-behaviour-instantiation]

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

Värdet i `behaviourId` anger skriptkomponentens klassindex i den färdiga builden. `WasmBuildProcessor` sorterar klasserna efter klassnamnens FNV-1a-hashvärden och numrerar dem från 0, så att modulen kan använda ID:t för att skapa en instans av rätt underklass. Om något av anropen avbryts av en WASM-trap loggas ”WasmVM threw a trap exception”, flaggan `IsCrashed` sätts och komponenten `WasmVM` inaktiveras.

För skriptkomponenter som läggs till under körning med `WasmUtils.AddWasmBehaviour` sköter i stället `WasmRuntimeBehaviour.LateInitialize` initieringen.

## Exporter för händelser [#event-export-table]

`WasmVM.InitializeEvents` slår upp var och en av följande exporter i modulen en gång och sparar dem i en cache.

### Unitys livscykel [#unity-lifecycle]

Alla händelser som gäller en enskild skriptkomponent (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, renderings- och mushändelser med flera) går genom samma export, `scripting_call_event(handle, scriptEventId)`. Parametern `scriptEventId` får sitt värde från `WasmScripting.Enums.ScriptEvent`.

En uppdateringshändelse skickas i ett gemensamt anrop till alla aktiva skriptkomponenter.

| Modulens export | Anropande metod |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

I `behavioursPtr` ligger adressen till en array av typen `long[count]` med skriptkomponenternas handtag. Värden allokerar arrayen i modulens minne för varje anrop.

### Fysik [#physics]

| Modulens export | Fysikhändelse |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

Med `colliderTypeId` från `TypeMap` kan modulen skapa ett omslag för den aktuella colliderns konkreta typ.

### Skripthändelser [#script-events]

Exporterna i tabellen används för omkopplade Unity-händelser och för anrop via `TriggerScriptEvent`.

| Modulens export | Argument |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | Inget argumentvärde |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | Sträng (string) |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | Heltal (int) |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | Flyttal (float) |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | Booleskt värde (bool), överfört som i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | Objekt som förmedlas via ett omslag |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | Prenumerationer på händelser hos värden |

### Spelhändelser [#game-events]

| Modulens export | Händelse eller funktion |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned` samt utlösar- och kollisionshändelser för spelare |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | Utlösarhändelser för props |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | Kollisionshändelser för props |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange` skickas bara när instansägaren byts. `Networking.GetInstanceOwner()` returnerar ingen faktisk spelare i den nuvarande spelbuilden och kan därför inte användas för att avgöra vem som har skrivrätt (se [Nätverk](networking.md#authority-patterns)). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | Inkommande nätverksmeddelande |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | Anropas bara för virtuella maskiner i världar |
| `CVR_Input_GetInputPointer() -> i32` | Adressen där värden skriver `CVRInputStruct`. Värden läser adressen en gång under initieringen. |

Värden prenumererar på en spelhändelse enbart om någon skriptkomponent i modulen definierar händelsen (`WasmVMAnchor.definedGameEvents`). En fullständig lista över händelser som kan användas i skript finns i [Händelser](events.md).

## Anropsordning för händelser [#per-call-sequence]

Samma fyra steg används varje gång värden skickar en händelse till modulen.

1. Avbryt direkt om flaggan `IsCrashed` är satt eller, vid en uppdaterings- eller spelhändelse, om inga skriptkomponenter är aktiva.
2. Kör `StartEpochTimer()` för att sätta `VMData.Current`, fylla på tidspotten och aktivera tidsgränsen (se [Begränsningar](limits.md#compute-budget)).
3. För över argumenten till modulens minne och anropa sedan exporten.
4. Kör `StopEpochTimer()`, som drar av den förbrukade tiden från tidspotten och låter timertråden gå över i vänteläge.

I den här builden fångas `TrapException` bara när den virtuella maskinen initieras eller när skriptinstanser skapas eller deserialiseras. Vid en vanlig händelse hamnar en eventuell WASM-trap i Unitys logg utan att den virtuella maskinen markeras som kraschad.

## Undantagshantering [#exception-flow]

Varje bindning använder `try` och `catch` runt sin kod för att fånga undantag och lämna dem vidare till `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` loggar undantaget som ett fel och går igenom undantagstypens basklasser för att slå upp dess numeriska ID. Därefter skriver funktionen meddelandet i UTF-8 till modulens minne med hjälp av `scripting_alloc` och anropar `scripting_raise_exception(id, msgPtr, msgLen)`. Eftersom `BindingManager.Initialize` i den här builden bara registrerar `System.Exception` med ID 1 får skriptet alltid ett generellt undantag med värdens meddelande. När skriptet fångar sådana undantag behöver det därför använda meddelandet för att skilja dem åt, eftersom alla har samma typ.

## Avveckling [#teardown]

`WasmRuntimeBehaviour` vidarebefordrar `OnDestroy` till modulen om händelsen är definierad i skriptkomponenten. Därefter sätter `WasmVM.OnDestroy` flaggan `Disposed`, avslutar prenumerationerna på bildruteuppdateringar, spelhändelser, insignaler och världsbehörigheter samt kopplar bort värdens händelsehanterare. Metoden rensar sedan `VMData.Current`, frigör Store-instansen och Module-instansen och anropar `WasmNetworkManager.UnregisterVM`. När spelet stängs frigör `WasmManager.OnDestroy` proplänkaren, världslänkaren, Engine och Config och stoppar timertråden.

När en värld tas ur minnet återställer `WasmGlobalStateGuards.RestoreAll()` också de delar av det globala tillståndet som världsskripten har ändrat (se [Begränsningar](limits.md#guards)).

## Källreferenser [#source]

| Källa | Ansvar |
| --- | --- |
| `WasmVM` | Initiering, modulcache, händelser, tidspott och avveckling |
| `WasmRuntimeBehaviour` | Unitys återanrop för respektive skriptkomponent |
| `VMData` | De uppgifter som bindningarna läser för varje virtuell maskin |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Koppling till inläsningen av innehåll och val av länkare |

## Vidare läsning [#related]

De händelser som står till skriptens förfogande finns samlade i [Händelser](events.md). [Arkitektur](architecture.md) beskriver hur delarna i systemet är kopplade, medan [Behörigheter](permissions.md) förklarar vilka undantag bindningarna kan kasta.
