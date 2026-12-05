---
title: Levenscyclus tijdens het uitvoeren
description: Hoe CVR een WASM-script laadt vanaf de WasmVMAnchor, er gebeurtenissen aan doorgeeft en het weer opruimt.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

De levenscyclus van een script begint bij de `WasmVMAnchor` op het hoofdobject van de content. Die bevat de gecompileerde `WasmModuleAsset`. Bij het laden van de content voegt CVR een `WasmVM` toe, laadt of compileert het de module en maakt het via de wereldlinker of proplinker een instantie van de module. Voor elke behaviour roept het `scripting_create_instance` en `scripting_deserialize_instance` aan. Vanaf dat moment stuurt de host het script aan door voor Unity-, fysica- en spelgebeurtenissen de bijbehorende `scripting_call_*`-exports aan te roepen.

## Fasen

1. Tijdens de build compileert het [buildproces](build-pipeline.md) je C#-code naar `Assets/WasmModule.wasm`. Het vervangt elke `WasmBehaviour` door een `WasmRuntimeBehaviour` en vult op de `WasmVMAnchor` de velden `behaviourInfos`, `moduleAsset`, `definedGameEvents` en `bindingVersion`.
2. Bij het laden van de content haakt `WasmScriptingBridge` op twee plekken in. Props en avatars gaan via de laadtaak `SetupWasmOnGameObject`, die `WasmVM.Setup` aanroept met `WasmManager.PropLinker`. Voor een wereld draait na de laadgebeurtenis van de scène `SetupWasmInScene` met `WasmManager.WorldLinker`. Die aanroep verwerkt alle `WasmRuntimeBehaviour`-componenten die tijdens het filteren van de wereld zijn verzameld.
3. Bij het opzetten van de VM laadt de host de module, maakt hij de Store en een instantie van de module aan en roept hij de initialisatie-exports aan. Daarna maakt hij elke behaviour aan en deserialiseert hij de gegevens ervan.
4. Unity-callbacks op `WasmVM` en `WasmRuntimeBehaviour` en spelgebeurtenissen van CVR leiden tot aanroepen in de gastmodule.
5. Bij het opruimen geeft `WasmVM.OnDestroy` de Store en Module vrij. Bij het afsluiten geeft `WasmManager.OnDestroy` ook de linkers, Engine en Config vrij.

Wordt een wereld pas laat verwerkt (`FilteredInCVRWorldAwake` is false), dan slaat de bridge de initialisatie over en logt hij "World processing was done late, WASM will not be available for this world."

## Initialisatie per VM

Dit is een verkorte versie van `WasmVM.Setup` in `WasmVM`.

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

Voor props en avatars laadt een achtergrondtaak van de contentloader de module en vult die de stubs in. De hoofdthread maakt de instantie aan en voert alle aanroepen naar de gastmodule uit. Bij een uitzondering tijdens de initialisatie logt de host de fout en zet hij `IsCrashed` op de VM.

### Modulecache

`LoadCachedWasmModule` berekent met FNV-1a een hash van de modulebytes en zoekt in de cachemap van de content naar de geserialiseerde module. Als die er is, laadt de functie de module met `Module.DeserializeFile`. Als de client onder Wine of Proton draait, gebruikt ze in plaats daarvan `Module.Deserialize` met een bytearray. Bij een ontbrekende of onleesbare cache compileert de functie de module met `Module.FromBytes` en schrijft ze het resultaat van `module.Serialize()` naar de cache.

### Stubs invullen

`FillNonLinkedWithEmptyStubs` loopt alle functie-imports van de module langs. Elke import die de linker niet definieert, krijgt een stub die de retourwaarden op nul zet. Daardoor kan een propmodule ook laden als ze een functie importeert die alleen in werelden beschikbaar is. Om dezelfde reden draait een module die met een nieuwere CCK is gebouwd ook op een oudere client.

## Een instantie per behaviour aanmaken

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` is de index van de klasse van de behaviour in de build. `WasmBuildProcessor` sorteert de klassen op de FNV-1a-hash van hun naam en nummert ze vanaf 0. De gastmodule gebruikt de ID om een instantie van de juiste subklasse te maken. Als een van beide aanroepen een WASM-trap veroorzaakt, logt de host "WasmVM threw a trap exception", zet hij `IsCrashed` en schakelt hij de component `WasmVM` uit.

Behaviours die je tijdens het uitvoeren met `WasmUtils.AddWasmBehaviour` toevoegt, worden via `WasmRuntimeBehaviour.LateInitialize` geïnitialiseerd.

## Exports voor gebeurtenissen

`WasmVM.InitializeEvents` zoekt de volgende gastexports eenmaal op en bewaart ze in de cache.

### Unity-levenscyclus

Gebeurtenissen per behaviour (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, render- en muisgebeurtenissen, enzovoort) lopen allemaal via dezelfde export, `scripting_call_event(handle, scriptEventId)`. De waarde van `scriptEventId` komt uit `WasmScripting.Enums.ScriptEvent`.

Updategebeurtenissen bereiken alle actieve behaviours met één aanroep.

| Gastexport | Aangeroepen vanuit |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

Hier wijst `behavioursPtr` naar een `long[count]` met handles van behaviours. De host wijst voor die array bij elke aanroep ruimte toe in het gastgeheugen.

### Fysica

| Gastexport | Betekenis |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

`colliderTypeId` komt uit `TypeMap`. Daarmee kan de gastmodule een wrapper maken voor het concrete collidertype.

### Scriptgebeurtenissen

Omgeleide UnityEvents en `TriggerScriptEvent` gebruiken de volgende exports.

| Gastexport | Argument |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | Geen |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | Tekenreeks |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool als i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | Object met wrapper |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | Abonnementen op gebeurtenissen aan de hostkant |

### Spelgebeurtenissen

| Gastexport | Betekenis |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, triggergebeurtenissen en botsingsgebeurtenissen voor spelers |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | Triggergebeurtenissen voor props |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | Botsingsgebeurtenissen voor props |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange`, alleen bij een wijziging. `Networking.GetInstanceOwner()` geeft in de huidige build geen echte speler terug. Gebruik die uitkomst dus niet om te bepalen wie de toestand beheert (zie [Netwerkcommunicatie](networking.md#authority-patterns)). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | Binnenkomend netwerkbericht |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | Alleen voor VM's van werelden |
| `CVR_Input_GetInputPointer() -> i32` | Wordt eenmaal uitgelezen bij de initialisatie en geeft aan waar de host `CVRInputStruct` schrijft. |

De host abonneert zich alleen op een spelgebeurtenis als minstens één behaviour in de module die definieert (`WasmVMAnchor.definedGameEvents`). In [Gebeurtenissen](events.md) vind je alle gebeurtenissen die je in je script kunt gebruiken.

## Volgorde per aanroep

De host doorloopt bij elke gebeurtenis dezelfde vier stappen.

1. Stop meteen als `IsCrashed` is gezet. Stop bij update- en spelgebeurtenissen ook als er geen actieve behaviours zijn.
2. Roep `StartEpochTimer()` aan. Die stelt `VMData.Current` in, vult de tijdreserve aan en activeert het rekenbudget (zie [Limieten](limits.md#compute-budget)).
3. Zet de argumenten om naar de indeling van de gastmodule, schrijf ze naar het gastgeheugen en roep de export aan.
4. Roep `StopEpochTimer()` aan. Die trekt de verbruikte tijd af van de tijdreserve en zet de timerthread in de wacht.

In deze build vangt de host `TrapException` alleen af bij het opzetten van de VM, het aanmaken van een behaviour en het deserialiseren. Een WASM-trap tijdens een gewone gebeurtenis verschijnt in het Unity-logbestand en de VM blijft gebeurtenissen ontvangen.

## Afhandeling van uitzonderingen

Elke binding voert haar code uit in een `try`/`catch` en geeft uitzonderingen door aan `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` logt de uitzondering als fout en zoekt de numerieke ID van het uitzonderingstype op, zo nodig via de basistypen. De functie schrijft de UTF-8-melding met `scripting_alloc` naar het gastgeheugen en roept `scripting_raise_exception(id, msgPtr, msgLen)` aan. In deze build registreert `BindingManager.Initialize` alleen `System.Exception`, met ID 1. Je script krijgt dus altijd een algemene uitzondering met de melding van de host. Als je deze uitzonderingen opvangt, onderscheid ze dan aan de hand van de melding.

## Opruimen

`WasmRuntimeBehaviour` geeft `OnDestroy` door aan de gastmodule als de behaviour die gebeurtenis heeft gedefinieerd. Daarna zet `WasmVM.OnDestroy` de vlag `Disposed`, zegt het de abonnementen op de framedriver, spelgebeurtenissen, invoer en wereldrechten op en koppelt het de gebeurtenishandlers van de host los. Vervolgens wist het `VMData.Current`, geeft het de Store en Module vrij en roept het `WasmNetworkManager.UnregisterVM` aan. Bij het afsluiten geeft `WasmManager.OnDestroy` beide linkers, de Engine en de Config vrij en stopt het de timerthread.

Wanneer een wereld wordt ontladen, herstelt `WasmGlobalStateGuards.RestoreAll()` ook de globale toestand die wereldscripts hebben gewijzigd (zie [Limieten](limits.md#guards)).

## Bron

| Bron | Inhoud |
| --- | --- |
| `WasmVM` | Initialisatie, modulecache, gebeurtenissen, tijdreserve en opruimen |
| `WasmRuntimeBehaviour` | Unity-callbacks per behaviour |
| `VMData` | Gegevens per VM die bindings uitlezen |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Aansluiting op het laden van content en keuze van de linker |

## Zie ook

In [Gebeurtenissen](events.md) vind je de gebeurtenissen die je in je script kunt gebruiken. [Architectuur](architecture.md) beschrijft hoe de onderdelen met elkaar verbonden zijn. In [Rechten](permissions.md) lees je welke uitzonderingen bindings kunnen opleveren.
