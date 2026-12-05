---
title: Livssyklusen til skript
description: Slik laster CVR inn WASM-modulen på WasmVMAnchor, sender hendelser fra verten til skriptet og rydder opp til slutt.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

Livssyklusen til et skript begynner med `WasmVMAnchor` på innholdsroten, som inneholder den kompilerte modulen som et `WasmModuleAsset`. Når innholdet lastes inn, legger CVR til en `WasmVM`, laster inn eller kompilerer modulen og instansierer den med verdens- eller rekvisittlenkeren. Deretter kaller CVR `scripting_create_instance` og `scripting_deserialize_instance` for hver skriptkomponent. Verten driver så skriptet ved å kalle eksportene `scripting_call_*` for Unity-, fysikk- og spillhendelser.

## Faser

1. Under bygging kompilerer [byggeprosessen](build-pipeline.md) C#-koden din til `Assets/WasmModule.wasm`, erstatter hver `WasmBehaviour` med en `WasmRuntimeBehaviour` og fyller ut `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. Når innholdet lastes inn, kobler `WasmScriptingBridge` seg inn på to steder. For rekvisitter og avatarer kjører innlastingsoppgaven `SetupWasmOnGameObject`, som bruker `WasmVM.Setup` med `WasmManager.PropLinker`. For en verden kjøres `SetupWasmInScene` etter hendelsen for innlasting av scenen. Den bruker `WasmManager.WorldLinker` for alle `WasmRuntimeBehaviour`-komponentene som ble samlet inn da verdenen ble filtrert.
3. Når den virtuelle maskinen settes opp, lastes modulen inn, Wasmtime-lageret opprettes og modulen instansieres. Deretter kjøres initialiseringseksportene, og hver skriptkomponent opprettes og deserialiseres.
4. Når hendelser sendes ut, kaller Unity-tilbakekall på `WasmVM` og `WasmRuntimeBehaviour` inn i gjesten. Det samme skjer ved spillhendelser i CVR.
5. Under oppryddingen frigjør `WasmVM.OnDestroy` Wasmtime-lageret og modulen. Når spillet avsluttes, frigjør `WasmManager.OnDestroy` lenkerne, Engine og Config.

Hvis verdenen behandles for sent (`FilteredInCVRWorldAwake` er usann), logger broen "World processing was done late, WASM will not be available for this world." og hopper over hele oppsettet.

## Oppsett per virtuell maskin

Her er en forkortet utgave av `WasmVM.Setup` i `WasmVM`.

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

For rekvisitter og avatarer lastes modulen inn og stubbene fylles ut i en bakgrunnsoppgave under innlastingen. Instansieringen og alle gjestekall skjer på hovedtråden. Hvis et unntak oppstår under oppsettet, logges det, og den virtuelle maskinen merkes med `IsCrashed`.

### Modulbuffer

`LoadCachedWasmModule` beregner FNV-1a-hashen for modulens byte og leter etter en serialisert modul på bufferstien for innholdet. Hvis den finner modulen, laster den den inn med `Module.DeserializeFile`. Kjører klienten under Wine eller Proton, brukes `Module.Deserialize` på en tabell med byte. Hvis modulen mangler i bufferen, kompilerer metoden den med `Module.FromBytes` og lagrer resultatet av `module.Serialize()` i bufferen. Hvis lesing fra bufferen mislykkes, kompilerer metoden modulen på nytt.

### Utfylling med stubber

`FillNonLinkedWithEmptyStubs` går gjennom funksjonsimportene til modulen. Hver import lenkeren mangler en definisjon for, får en stub som nullstiller plassene for returverdier. Slik kan en rekvisittmodul lastes inn selv om den importerer en funksjon som bare finnes i verdener. En modul som er bygd med en nyere CCK, kan dermed også kjøres på en eldre klient.

## Instansiering av hver skriptkomponent

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` er indeksen til klassen som skriptkomponenten tilhører i bygget. `WasmBuildProcessor` sorterer klassene etter FNV-1a-hashen av klassenavnet og nummererer dem fra 0. Gjesten bruker ID-en til å opprette riktig underklasse. Et WASM-avbrudd i et av kallene logger "WasmVM threw a trap exception", setter `IsCrashed` og deaktiverer `WasmVM`-komponenten.

Skriptkomponenter som legges til under kjøring med `WasmUtils.AddWasmBehaviour`, initialiseres via `WasmRuntimeBehaviour.LateInitialize`.

## Eksporter for hendelser

`WasmVM.InitializeEvents` slår opp disse gjesteeksportene én gang og lagrer dem i en buffer.

### Livssyklus i Unity

Hendelser for hver skriptkomponent (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, gjengivelses- og musehendelser og lignende) går alle gjennom én eksport, `scripting_call_event(handle, scriptEventId)`, der `scriptEventId` kommer fra `WasmScripting.Enums.ScriptEvent`.

Ved oppdateringshendelser går ett kall til alle aktive skriptkomponenter.

| Gjesteeksport | Kalles fra |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

Her peker `behavioursPtr` på en `long[count]` med håndtak til skriptkomponentene. Verten tildeler plass til tabellen i gjesteminnet for hvert kall.

### Fysikk

| Gjesteeksport | Betydning |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

`colliderTypeId` kommer fra `TypeMap`, slik at gjesten kan pakke inn den konkrete typen kolliderer.

### Skripthendelser

Omkoblede UnityEvents og `TriggerScriptEvent` bruker disse eksportene.

| Gjesteeksport | Argument |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | ingen |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | streng |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool som i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | innpakket objekt |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | hendelsesabonnementer hos verten |

### Spillhendelser

| Gjesteeksport | Betydning |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, trigger- og kollisjonshendelser for spillere |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | triggerhendelser for rekvisitter |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | kollisjonshendelser for rekvisitter |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange`, bare når eieren endres. `Networking.GetInstanceOwner()` returnerer ingen faktisk spiller i det nåværende spillbygget, så du kan ikke bruke det til å avgjøre hvem som har autoritet (se [Nettverk](networking.md#authority-patterns)). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | innkommende nettverksmelding |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | bare virtuelle maskiner for verdener |
| `CVR_Input_GetInputPointer() -> i32` | leses én gang ved initialisering og peker til stedet der verten skriver `CVRInputStruct` |

Verten abonnerer på en spillhendelse bare hvis minst én skriptkomponent i modulen definerer den (`WasmVMAnchor.definedGameEvents`). Hele lista over hendelser du kan bruke, står under [Hendelser](events.md).

## Rekkefølge for hvert kall

Alle hendelseskall følger de samme fire trinnene.

1. Avslutt kallet tidlig hvis `IsCrashed` er satt. For oppdaterings- og spillhendelser avsluttes kallet også hvis ingen skriptkomponenter er aktive.
2. Kall `StartEpochTimer()`, som setter `VMData.Current`, fyller opp beregningspotten og aktiverer tidsgrensa (se [Grenser](limits.md#compute-budget)).
3. Overfør argumentene til gjesteminnet og kall eksporten.
4. Kall `StopEpochTimer()`, som trekker medgått tid fra potten og setter tråden til tidsuret på vent.

I dette bygget fanges `TrapException` bare under oppsett, oppretting og deserialisering. Et WASM-avbrudd under en vanlig hendelse havner i Unity-loggen uten at den virtuelle maskinen merkes som krasjet.

## Håndtering av unntak

Hver binding pakker inn koden sin i `try`/`catch` og sender unntak videre til `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` logger unntaket som en feil, slår opp en numerisk ID for unntakstypen ved å gå gjennom basistypene, skriver UTF-8-meldingen til gjesteminnet med `scripting_alloc` og kaller `scripting_raise_exception(id, msgPtr, msgLen)`. I dette bygget registrerer `BindingManager.Initialize` bare `System.Exception`, med ID 1. Skriptet ditt får derfor alltid et generelt unntak med meldingen fra verten. Hvis du fanger slike unntak, kan du bruke meldingsteksten til å skille dem fra hverandre.

## Opprydding

`WasmRuntimeBehaviour` videresender `OnDestroy` til gjesten hvis skriptkomponenten har definert hendelsen. Deretter setter `WasmVM.OnDestroy` flagget `Disposed`, melder seg av hendelser fra bildeoppdateringen, spillet, inndatasystemet og verdenstillatelsene, kobler fra vertens hendelsesbehandlere, nullstiller `VMData.Current`, frigjør Wasmtime-lageret og modulen og kaller `WasmNetworkManager.UnregisterVM`. Når spillet avsluttes, frigjør `WasmManager.OnDestroy` begge lenkerne, Engine og Config, og stopper tråden til tidsuret.

Når en verden lastes ut, gjenoppretter `WasmGlobalStateGuards.RestoreAll()` også den globale tilstanden som verdensskriptene endret (se [Grenser](limits.md#guards)).

## Kilde

| Kilde | Innhold |
| --- | --- |
| `WasmVM` | Oppsett, modulbuffer, hendelser, beregningspott, opprydding |
| `WasmRuntimeBehaviour` | Unity-tilbakekall for hver skriptkomponent |
| `VMData` | Data som bindingene leser for hver virtuelle maskin |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Kobling til innlasting av innhold og valg av lenker |

## Relatert

[Hendelser](events.md) viser hvilke hendelser du kan håndtere i skript. [Arkitektur](architecture.md) beskriver hvordan delene er koblet sammen, og [Tillatelser](permissions.md) forklarer hvilke unntak en binding kan kaste.
