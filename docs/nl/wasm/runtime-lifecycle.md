---
title: Levenscyclus tijdens het uitvoeren
description: Hoe CVR de WASM-module op de WasmVMAnchor laadt, gebeurtenissen aan het script doorgeeft en de VM opruimt.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

De `WasmVMAnchor` op het hoofdobject van de content bevat de gecompileerde `WasmModuleAsset` waarmee het script start. Zodra de content wordt geladen, voegt CVR een `WasmVM` toe, laadt of compileert het de module en maakt het met de wereldlinker of proplinker een instantie van die module. Voor elke scriptinstantie roept CVR vervolgens `scripting_create_instance` en `scripting_deserialize_instance` aan. Daarna geeft de host Unity-gebeurtenissen, fysicagebeurtenissen en spelgebeurtenissen door aan het script via de bijbehorende `scripting_call_*`-exports.

## Fasen van de levenscyclus [#stages]

1. Het [buildproces](build-pipeline.md) compileert de C#-code naar `Assets/WasmModule.wasm` en vervangt elke `WasmBehaviour` door een `WasmRuntimeBehaviour`. Daarbij krijgt de `WasmVMAnchor` waarden voor `behaviourInfos`, `moduleAsset`, `definedGameEvents` en `bindingVersion`.
2. Bij het laden van de content kiest `WasmScriptingBridge` een van twee routes. Voor props en avatars roept de laadtaak `SetupWasmOnGameObject` de methode `WasmVM.Setup` aan met `WasmManager.PropLinker`. Na de laadgebeurtenis van een wereldscène verwerkt `SetupWasmInScene` met `WasmManager.WorldLinker` alle `WasmRuntimeBehaviour`-componenten die bij het filteren van de wereld zijn verzameld.
3. Bij de initialisatie van de VM laadt de host de module, maakt hij de Store en een instantie van de module aan en roept hij de initialisatie-exports aan. Daarna maakt de host de scriptinstanties aan en deserialiseert hij hun veldwaarden.
4. De host roept functies in de gastmodule aan wanneer `WasmVM` of `WasmRuntimeBehaviour` een Unity-callback ontvangt of wanneer CVR een spelgebeurtenis doorgeeft.
5. `WasmVM.OnDestroy` geeft bij het opruimen van de VM de Store en Module vrij. Bij het afsluiten geeft `WasmManager.OnDestroy` ook de linkers, Engine en Config vrij.

Als een wereld te laat wordt verwerkt (`FilteredInCVRWorldAwake` is false), blijft de initialisatie helemaal achterwege en verschijnt de melding "World processing was done late, WASM will not be available for this world." in het logbestand.

## Initialisatie per VM [#setup-per-vm]

De verkorte code hieronder toont `WasmVM.Setup` van `WasmVM`.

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

Voor props en avatars laadt een laadtaak op de achtergrond de module en voegt die de stubs toe. Het aanmaken van de module-instantie en alle aanroepen naar de gastmodule gebeuren op de hoofdthread. Bij elke uitzondering tijdens de initialisatie schrijft de host de fout naar het logbestand en markeert hij de VM als gecrasht met `IsCrashed`.

### Modulecache [#module-cache]

`LoadCachedWasmModule` berekent met FNV-1a een hash van de bytes van de module en zoekt in de cachemap van de content naar de geserialiseerde module. Als de module in de cache staat, laadt de functie die met `Module.DeserializeFile`. Onder Wine of Proton leest de functie de module uit een bytearray met `Module.Deserialize`. Als de module ontbreekt of het lezen uit de cache mislukt, compileert de functie de module met `Module.FromBytes` en schrijft ze het resultaat van `module.Serialize()` naar de cache.

### Stubs voor imports zonder binding [#stub-filling]

`FillNonLinkedWithEmptyStubs` doorloopt de functie-imports van de module. Voor elke functie waarvoor de linker geen definitie heeft, voegt de methode een stub toe die de velden voor het resultaat op nul zet. Daardoor kan een propmodule ook laden als ze een functie importeert die alleen in werelden beschikbaar is. Om dezelfde reden kan een module die met een nieuwere CCK is gebouwd op een oudere client draaien.

## Aanmaak van scriptinstanties [#per-behaviour-instantiation]

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` is de index die de klasse van de scriptinstantie in de build krijgt. `WasmBuildProcessor` sorteert de klassen op de FNV-1a-hash van hun klassenaam en nummert ze vanaf 0, zodat de gastmodule aan de hand van het ID de juiste subklasse kan instantiëren. Leidt een van beide aanroepen tot een WASM-trap, dan schrijft de host "WasmVM threw a trap exception" naar het logbestand, zet hij `IsCrashed` en schakelt hij de component `WasmVM` uit.

Voor scriptinstanties die tijdens het uitvoeren met `WasmUtils.AddWasmBehaviour` worden toegevoegd, verloopt de initialisatie via `WasmRuntimeBehaviour.LateInitialize`.

## Gastexports voor gebeurtenissen [#event-export-table]

`WasmVM.InitializeEvents` zoekt de volgende gastexports eenmalig op en slaat ze op in de cache.

### Levenscyclus in Unity [#unity-lifecycle]

Unity-gebeurtenissen voor afzonderlijke scriptinstanties (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, render- en muisgebeurtenissen, enzovoort) gaan via één gastexport, `scripting_call_event(handle, scriptEventId)`, die het gebeurtenis-ID `scriptEventId` uit `WasmScripting.Enums.ScriptEvent` meekrijgt.

Voor updategebeurtenissen bereikt één aanroep alle actieve scriptinstanties tegelijk.

| Gastexport | Aanroepende methode |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

`behavioursPtr` wijst naar een array van het type `long[count]` met de handles van de scriptinstanties. De host reserveert bij elke aanroep ruimte voor die array in het gastgeheugen.

### Fysica [#physics]

| Gastexport | Betekenis |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

Met de waarde van `colliderTypeId` uit `TypeMap` kan de gastmodule een wrapper voor het specifieke collidertype maken.

### Scriptgebeurtenissen [#script-events]

Omgeleide UnityEvents en aanroepen via `TriggerScriptEvent` lopen via de volgende gastexports.

| Gastexport | Argument |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | Geen |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | Tekenreeks |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool als i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | Object via een wrapper |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | Abonnementen op gebeurtenissen bij de host |

### Spelgebeurtenissen [#game-events]

| Gastexport | Betekenis |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned` en trigger- en botsingsgebeurtenissen voor spelers |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | Triggergebeurtenissen voor props |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | Botsingsgebeurtenissen voor props |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange`, alleen wanneer de eigenaar van de instantie verandert. Gebruik `Networking.GetInstanceOwner()` niet om aan te wijzen welke speler de toestand bepaalt. In de huidige build geeft die aanroep geen echte speler terug (zie [Netwerkcommunicatie](networking.md#authority-patterns)). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | Binnenkomend netwerkbericht |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | Alleen voor VM's van werelden |
| `CVR_Input_GetInputPointer() -> i32` | Geeft het adres waar de host `CVRInputStruct` schrijft en wordt bij de initialisatie eenmaal uitgelezen. |

De host abonneert zich alleen op spelgebeurtenissen die ten minste één script in de module definieert (`WasmVMAnchor.definedGameEvents`). [Gebeurtenissen](events.md) bevat de volledige lijst voor scripts.

## Volgorde per aanroep [#per-call-sequence]

De host verwerkt elke aanroep in deze vier stappen.

1. Breek de aanroep af als `IsCrashed` is ingesteld of als het om een update- of spelgebeurtenis gaat en er geen actieve scriptinstanties zijn.
2. Roep `StartEpochTimer()` aan om `VMData.Current` in te stellen, de tijdreserve aan te vullen en het rekenbudget te activeren (zie [Limieten](limits.md#compute-budget)).
3. Zet de argumenten om voor de gastmodule, schrijf ze naar het gastgeheugen en roep de gastexport aan.
4. Roep `StopEpochTimer()` aan om de verstreken tijd van de tijdreserve af te trekken en de timerthread te laten wachten.

In deze build vangt de host `TrapException` alleen af bij het initialiseren van de VM en het aanmaken of deserialiseren van een scriptinstantie. Een WASM-trap tijdens de afhandeling van een gewone gebeurtenis komt in het logbestand van Unity terecht zonder dat de host de VM als gecrasht markeert.

## Afhandeling van uitzonderingen [#exception-flow]

Elke binding voert de aanroep uit binnen een `try`/`catch` en geeft opgevangen uitzonderingen door aan `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` schrijft de uitzondering als fout naar het logbestand en zoekt het numerieke ID van het uitzonderingstype op, zo nodig via de basistypen. Daarna schrijft de functie het bericht in UTF-8 met `scripting_alloc` naar het gastgeheugen en roept ze `scripting_raise_exception(id, msgPtr, msgLen)` aan. Omdat `BindingManager.Initialize` in deze build alleen `System.Exception` registreert, met ID 1, ontvangt het script altijd een algemene uitzondering met de melding van de host. Gebruik bij het opvangen van zulke uitzonderingen de melding om ze te onderscheiden, aangezien het type steeds hetzelfde is.

## Opruiming van de VM [#teardown]

`WasmRuntimeBehaviour` geeft `OnDestroy` aan de gastmodule door als de scriptinstantie die gebeurtenis definieert. Vervolgens zet `WasmVM.OnDestroy` de vlag `Disposed`, meldt het zich af bij de framedriver en voor spelgebeurtenissen, invoer en wijzigingen van wereldrechten, en koppelt het de afhandelingsfuncties van de host los. Daarna wist de methode `VMData.Current`, geeft ze de Store en Module vrij en roept ze `WasmNetworkManager.UnregisterVM` aan. Bij het afsluiten stopt `WasmManager.OnDestroy` de timerthread nadat het beide linkers, de Engine en de Config heeft vrijgegeven.

Bij het ontladen van een wereld herstelt `WasmGlobalStateGuards.RestoreAll()` ook de globale toestand die wereldscripts hebben gewijzigd (zie [Limieten](limits.md#guards)).

## Bron [#source]

| Bron | Inhoud |
| --- | --- |
| `WasmVM` | Initialisatie, modulecache, gebeurtenissen, tijdreserve en opruiming |
| `WasmRuntimeBehaviour` | Unity-callbacks per scriptinstantie |
| `VMData` | Gegevens die bindings per VM uitlezen |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Laden van content en keuze van de linker |

## Verwante onderwerpen [#related]

[Gebeurtenissen](events.md) geeft aan welke gebeurtenissen scripts kunnen afhandelen. [Architectuur](architecture.md) beschrijft hoe de onderdelen met elkaar verbonden zijn en [Rechten](permissions.md) behandelt de uitzonderingen die bindings kunnen opleveren.
