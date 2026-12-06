---
title: Livssyklusen til et WASM-skript
description: Hvordan ChilloutVR tar i bruk WASM-modulen på WasmVMAnchor, sender hendelser til skriptet og frigjør ressursene ved avslutning.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

Utgangspunktet for et WASM-skript er `WasmVMAnchor` på innholdets rotobjekt, der den kompilerte modulen ligger som et `WasmModuleAsset`. Når innholdet lastes inn, legger CVR til en `WasmVM`, laster inn eller kompilerer modulen og instansierer den med verdenslenkeren eller proplenkeren. CVR kaller så `scripting_create_instance` og `scripting_deserialize_instance` for hver skriptkomponent. Deretter sender verten Unity-, fysikk- og spillhendelser til skriptet ved å kalle `scripting_call_*`-eksportene.

## Livssyklusens faser [#stages]

1. Under bygging kompilerer [byggeprosessen](build-pipeline.md) C#-koden til `Assets/WasmModule.wasm`. Den erstatter hver `WasmBehaviour` med en `WasmRuntimeBehaviour` og fyller ut opplysningene i `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. Ved innlasting kobler `WasmScriptingBridge` WASM-oppsettet inn på to steder. For propper og avatarer kaller innlastingsoppgaven `SetupWasmOnGameObject` metoden `WasmVM.Setup` med `WasmManager.PropLinker`. For verdener kjører `SetupWasmInScene` etter hendelsen for fullført sceneinnlasting. Metoden bruker `WasmManager.WorldLinker` for alle `WasmRuntimeBehaviour`-komponentene som ble samlet inn under filtreringen av verdenen.
3. Under VM-oppsettet laster kjøremiljøet inn modulen, oppretter Wasmtime-lageret og instansierer modulen. Det kjører så eksportene for initialisering og oppretter og deserialiserer hver skriptkomponent.
4. Unity-callbackene på `WasmVM` og `WasmRuntimeBehaviour` og spillhendelsene i CVR utløser kall til gjesten.
5. `WasmVM.OnDestroy` rydder opp ved å frigjøre Wasmtime-lageret og modulen, mens `WasmManager.OnDestroy` frigjør lenkerne, Engine og Config når spillet avsluttes.

Hvis en verden blir behandlet for sent (`FilteredInCVRWorldAwake` er usann), logger broen «World processing was done late, WASM will not be available for this world.» og hopper over hele oppsettet.

## Oppsett av hver virtuell maskin [#setup-per-vm]

Kodeutdraget viser en forkortet versjon av `WasmVM.Setup` i `WasmVM`.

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

For propper og avatarer bruker innlasteren en bakgrunnsoppgave til å laste inn modulen og fylle inn stubber, mens instansieringen og alle gjestekall skjer på hovedtråden. Hvis det oppstår et unntak under oppsettet, logger kjøremiljøet det og setter flagget `IsCrashed` på den virtuelle maskinen.

### Mellomlager for moduler [#module-cache]

`LoadCachedWasmModule` beregner en FNV-1a-hash av modulens byte og leter etter en serialisert modul i innholdets mellomlager. Ved treff laster metoden inn den serialiserte modulen med `Module.DeserializeFile`, eller med `Module.Deserialize` fra en tabell med byte hvis klienten kjører under Wine eller Proton. Hvis modulen mangler i mellomlageret, kompilerer metoden den med `Module.FromBytes` og lagrer resultatet av `module.Serialize()` i mellomlageret. Metoden kompilerer også hvis den ikke får lest fra mellomlageret.

### Stubber for funksjonsimporter [#stub-filling]

`FillNonLinkedWithEmptyStubs` går gjennom funksjonsimportene i modulen. For hver import som lenkeren ikke definerer, legger metoden inn en stub som nullstiller plassene for returverdier. Dermed kan kjøremiljøet laste inn en modul for en prop selv om den importerer en funksjon som bare finnes i verdener. Av samme grunn kan en modul som er bygd med en nyere CCK, fortsatt kjøre på en eldre klient.

## Instansiering per skriptkomponent [#per-behaviour-instantiation]

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` angir hvilken indeks klassen til skriptkomponenten har i builden. `WasmBuildProcessor` sorterer klassene etter FNV-1a-hashen av klassenavnet og nummererer dem fra 0, slik at gjesten kan bruke ID-en til å opprette riktig underklasse. Hvis et av kallene gir et WASM-avbrudd, logger kjøremiljøet «WasmVM threw a trap exception», setter `IsCrashed` og deaktiverer `WasmVM`-komponenten.

Når `WasmUtils.AddWasmBehaviour` legger til en skriptkomponent under kjøring, går initialiseringen via `WasmRuntimeBehaviour.LateInitialize`.

## Gjesteeksporter for hendelser [#event-export-table]

`WasmVM.InitializeEvents` slår opp gjesteeksportene nedenfor én gang og legger dem i mellomlageret.

### Livssyklushendelser i Unity [#unity-lifecycle]

Unity-hendelser for den enkelte skriptkomponenten, som `Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy` og hendelser for gjengivelse og mus, går gjennom én felles eksport, `scripting_call_event(handle, scriptEventId)`. Verdien for `scriptEventId` kommer fra `WasmScripting.Enums.ScriptEvent`.

Ved oppdateringshendelser når ett kall alle aktive skriptkomponenter.

| Gjesteeksport | Kallested |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

Argumentet `behavioursPtr` peker på en `long[count]`-tabell med håndtak til skriptkomponentene. Verten setter av plass til tabellen i gjesteminnet ved hvert kall.

### Fysikkhendelser [#physics]

| Gjesteeksport | Unity-hendelse |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

Verdien `colliderTypeId` kommer fra `TypeMap`, slik at gjesten kan pakke inn collideren som riktig konkret type.

### Skripthendelser [#script-events]

UnityEvents som er koblet om, og kall til `TriggerScriptEvent` bruker eksportene i tabellen.

| Gjesteeksport | Argument eller bruk |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | Uten argument |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | Streng |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | Heltall |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | Flyttall |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | Boolsk verdi som i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | Innpakket objekt |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | Hendelser verten abonnerer på |

### Spillhendelser [#game-events]

| Gjesteeksport | Hendelser og bruk |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned` og trigger- og kollisjonshendelser for spillere |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | Triggerhendelser for propper |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | Kollisjonshendelser for propper |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange` utløses bare når instansen får en ny eier. I gjeldende spillbuild returnerer `Networking.GetInstanceOwner()` ingen faktisk spiller, så kallet kan ikke brukes til å avgjøre hvem som har styringsrett (se [Nettverk](networking.md#authority-patterns)). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | Mottak av nettverksmeldinger |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | Gjelder bare virtuelle maskiner for verdener |
| `CVR_Input_GetInputPointer() -> i32` | Verten leser pekeren én gang ved initialisering, slik at den vet hvor den skal skrive `CVRInputStruct`. |

Verten abonnerer bare på spillhendelser som minst én skriptkomponent i modulen definerer (`WasmVMAnchor.definedGameEvents`). [Hendelser](events.md) gir en fullstendig oversikt over hendelsene som er tilgjengelige for skript.

## Rekkefølge for hvert hendelseskall [#per-call-sequence]

Verten følger fire faste trinn hver gang den sender en hendelse.

1. Gå ut av kallet med en gang hvis `IsCrashed` er satt, eller hvis det gjelder en oppdaterings- eller spillhendelse og ingen skriptkomponenter er aktive.
2. Kall `StartEpochTimer()`, som setter `VMData.Current`, fyller opp beregningspotten og aktiverer beregningsbudsjettet (se [Grenser](limits.md#compute-budget)).
3. Klargjør argumentene for overføring til gjesteminnet, overfør dem og kall gjesteeksporten.
4. Kall `StopEpochTimer()`, som trekker den brukte tiden fra beregningspotten og setter tråden som kjører tidsuret, på vent.

I denne spillbuilden fanger kjøremiljøet bare `TrapException` under oppsett, oppretting og deserialisering. Hvis det oppstår et WASM-avbrudd mens skriptet behandler en vanlig hendelse, går feilen til loggen i Unity uten at den virtuelle maskinen merkes som krasjet.

## Håndtering av unntak [#exception-flow]

Alle bindingene bruker `try`/`catch` rundt metodekoden og gir eventuelle unntak videre til `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` logger unntaket som en feil og finner den numeriske ID-en for unntakstypen ved å gå gjennom basistypene. Metoden skriver meldingen som UTF-8 til gjesteminnet med `scripting_alloc` og kaller `scripting_raise_exception(id, msgPtr, msgLen)`. Fordi `BindingManager.Initialize` bare registrerer `System.Exception` med ID 1 i denne spillbuilden, får skriptet alltid et generelt unntak med meldingen fra verten. Bruk derfor meldingsteksten til å skille unntakene fra hverandre hvis du fanger dem i skriptet.

## Opprydding [#teardown]

`WasmRuntimeBehaviour` videresender `OnDestroy` til gjesten hvis skriptkomponenten har definert hendelsen. Deretter setter `WasmVM.OnDestroy` flagget `Disposed`, avslutter abonnementene på bildeoppdateringer, spillhendelser, inndata og endringer i verdenstillatelser og kobler fra vertens hendelsesbehandlere. Metoden nullstiller så `VMData.Current`, frigjør Wasmtime-lageret og modulen og kaller `WasmNetworkManager.UnregisterVM`. Når spillet avsluttes, frigjør `WasmManager.OnDestroy` begge lenkerne, Engine og Config og stopper tidsurets tråd.

Når spillet laster ut en verden, gjenoppretter `WasmGlobalStateGuards.RestoreAll()` også den globale tilstanden fra før verdensskriptene gjorde endringer (se [Grenser](limits.md#guards)).

## Kildereferanser [#source]

| Kilde | Ansvar |
| --- | --- |
| `WasmVM` | Oppsett, mellomlagring av moduler, hendelser, beregningspott og opprydding |
| `WasmRuntimeBehaviour` | Unity-callbacker for hver skriptkomponent |
| `VMData` | Data som bindingene leser for den enkelte virtuelle maskinen |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Oppsett ved innlasting av innhold og valg av lenker |

## Videre lesing [#related]

[Hendelser](events.md) viser hvilke hendelser som er tilgjengelige for skript. [Arkitektur](architecture.md) beskriver de faste koblingene mellom delene av kjøremiljøet, mens [Tillatelser](permissions.md) forklarer hvilke unntak en binding kan kaste.
