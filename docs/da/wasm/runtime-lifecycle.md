---
title: Kørselsforløb
description: WASM-scriptets forløb fra det kompilerede modul på WasmVMAnchor over værtens hændelseskald til oprydningen.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

På indholdets rodobjekt ligger en `WasmVMAnchor` med det kompilerede `WasmModuleAsset`. Når CVR indlæser indholdet, tilføjer spillet en `WasmVM`, indlæser eller kompilerer modulet og instansierer det med verdenslinkeren eller proplinkeren. CVR opretter derefter alle scriptkomponenter med `scripting_create_instance` og deserialiserer dem med `scripting_deserialize_instance`. Når scriptene er klar til at køre, videresender værten Unity-, fysik- og spilhændelser ved at kalde de eksporterede `scripting_call_*`-funktioner.

## Faser fra build til oprydning [#stages]

1. [Buildforløbet](build-pipeline.md) kompilerer C#-koden til `Assets/WasmModule.wasm` og erstatter hver `WasmBehaviour` med en `WasmRuntimeBehaviour`. Det udfylder også felterne på `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. `WasmScriptingBridge` kobler sig forskelligt på indlæsningen afhængigt af indholdstypen. For props og avatarer bruger den en opgave i indlæseren (`SetupWasmOnGameObject`), som kalder `WasmVM.Setup` med `WasmManager.PropLinker`. Når scenens indlæsningshændelse er udløst for en verden, kører den `SetupWasmInScene` med `WasmManager.WorldLinker` for alle de `WasmRuntimeBehaviour`-komponenter, der blev fundet under filtreringen af verdenen.
3. VM'en indlæser modulet, opretter en Store og instansierer derefter modulet. Når VM'en har kaldt de eksporterede initialiseringsfunktioner, opretter og deserialiserer den hver scriptkomponent.
4. Callbacks fra Unity på `WasmVM` og `WasmRuntimeBehaviour` samt spilhændelser fra CVR får værten til at kalde funktioner i gæsten.
5. `WasmVM.OnDestroy` frigiver Store og Module under oprydningen, mens `WasmManager.OnDestroy` frigiver linkerne, Engine og Config, når spillet lukkes.

Hvis behandlingen af en verden sker for sent (`FilteredInCVRWorldAwake` er false), springer indlæsningen hele WASM-opsætningen over. Loggen viser i så fald den engelske meddelelse »World processing was done late, WASM will not be available for this world.«

## Opsætning pr. VM [#setup-per-vm]

Det forkortede uddrag af `WasmVM.Setup` i `WasmVM` viser rækkefølgen under opsætningen.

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

For props og avatarer bruger indlæseren en baggrundsopgave til at indlæse modulet og indsætte stubbe. Modulet instansieres derimod på hovedtråden, hvor alle kald til gæsten også kører. Hvis en undtagelse opstår under opsætningen, skriver CVR den til loggen og markerer VM'en som nedbrudt med `IsCrashed`.

### Modulcache [#module-cache]

`LoadCachedWasmModule` beregner modulets FNV-1a-hash ud fra dets bytes og bruger den til at slå det serialiserede modul op i indholdets cachemappe. Hvis cachen indeholder modulet, indlæses det med `Module.DeserializeFile`. Under Wine eller Proton indlæses det dog fra et bytearray med `Module.Deserialize`. Hvis modulet mangler i cachen, kompilerer metoden det med `Module.FromBytes` og gemmer resultatet af `module.Serialize()` i cachen. Kan cachen ikke læses, kompilerer metoden modulet i stedet.

### Stubbe for manglende importer [#stub-filling]

`FillNonLinkedWithEmptyStubs` gennemgår modulets funktionsimporter og indsætter en stub, der nulstiller resultatfelterne, for hver import, som linkeren ikke definerer. Det gør det muligt at indlæse et propmodul, selv om det importerer en funktion, der kun virker i verdener, og at køre et modul bygget med en nyere CCK-version på en ældre klient.

## Instansiering af scriptkomponenter [#per-behaviour-instantiation]

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` er klassens indeks i buildet. `WasmBuildProcessor` sorterer klasserne efter FNV-1a-hashen af hvert klassenavn og nummererer dem fra 0, så gæsten kan bruge id'et til at oprette en instans af den rigtige underklasse. Hvis kaldet til oprettelse eller deserialisering udløser en WASM-trap, skriver CVR »WasmVM threw a trap exception« til loggen, sætter `IsCrashed` og deaktiverer komponenten `WasmVM`.

Når `WasmUtils.AddWasmBehaviour` tilføjer en scriptkomponent under kørsel, sker initialiseringen i stedet via `WasmRuntimeBehaviour.LateInitialize`.

## Eksporterede gæstefunktioner til hændelser [#event-export-table]

`WasmVM.InitializeEvents` slår de eksporterede gæstefunktioner nedenfor op én gang og gemmer dem i cachen til senere kald.

### Livscyklus og øvrige Unity-hændelser [#unity-lifecycle]

Værten videresender alle hændelser for en enkelt scriptkomponent (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, renderings- og musehændelser osv.) med samme eksporterede funktion, `scripting_call_event(handle, scriptEventId)`. Her er `scriptEventId` en værdi fra `WasmScripting.Enums.ScriptEvent`.

Ved en opdateringshændelse sender værten derimod samme hændelse til alle aktive scriptkomponenter i ét kald.

| Eksporteret gæstefunktion | Kaldes fra |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

For hvert kald peger `behavioursPtr` på et `long[count]`, som værten allokerer i gæstens hukommelse og fylder med referencer til scriptkomponenterne.

### Fysik [#physics]

| Eksporteret gæstefunktion | Betydning |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

Gæsten bruger `colliderTypeId` fra `TypeMap` til at oprette en wrapper til colliderens konkrete type.

### Scripthændelser [#script-events]

Når et UnityEvent er lagt om, går kaldet via de samme funktioner som `TriggerScriptEvent`.

| Eksporteret gæstefunktion | Argument |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | intet |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | streng |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool som i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | objekt i en wrapper |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | hændelsesabonnementer på værtssiden |

### Spilhændelser [#game-events]

| Eksporteret gæstefunktion | Betydning |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned` samt trigger- og kollisionshændelser for spillere |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | triggerhændelser for props |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | kollisionshændelser for props |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange` kaldes kun ved et ejerskifte. `Networking.GetInstanceOwner()` returnerer ingen reel spiller i det nuværende klientbuild, så brug et andet grundlag til at vælge den styrende spiller (se [Netværk](networking.md#authority-patterns)). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | indgående netværksbesked |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | kun VM'er for verdener |
| `CVR_Input_GetInputPointer() -> i32` | adressen, hvor værten skriver `CVRInputStruct`, læses én gang under initialisering |

VM'en bruger `WasmVMAnchor.definedGameEvents` til kun at abonnere på de spilhændelser, som mindst én af modulets scriptkomponenter definerer. Den fulde liste over hændelser, der kan bruges i scripts, findes under [Hændelser](events.md).

## Kørselsrækkefølge ved hændelseskald [#per-call-sequence]

Værten behandler hvert hændelseskald i denne rækkefølge.

1. Værten afbryder straks kaldet, hvis `IsCrashed` er sat, eller hvis der er tale om en opdaterings- eller spilhændelse, og ingen scriptkomponent er aktiv.
2. Værten kalder `StartEpochTimer()` for at sætte `VMData.Current`, fylde tidspuljen op og aktivere beregningsbudgettet. Budgettet er beskrevet under [Grænser](limits.md#compute-budget).
3. Værten konverterer argumenterne, overfører dem til gæstens hukommelse og kalder derefter den eksporterede funktion.
4. Værten kalder `StopEpochTimer()`, der trækker den brugte tid fra tidspuljen og lader timertråden vente.

I dette klientbuild fanger værten kun `TrapException` under opsætning, oprettelse og deserialisering. Hvis der opstår en WASM-trap under en almindelig hændelse, står den i Unitys log, uden at VM'en markeres som nedbrudt.

## Håndtering af undtagelser [#exception-flow]

Alle bindinger kører deres kode i en `try`/`catch`-blok og giver eventuelle undtagelser videre til `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` skriver undtagelsen til loggen som en fejl og gennemgår undtagelsestypens basistyper for at finde det numeriske id. Metoden skriver derefter den UTF-8-kodede fejlmeddelelse til gæstens hukommelse med `scripting_alloc` og kalder `scripting_raise_exception(id, msgPtr, msgLen)`. I dette klientbuild registrerer `BindingManager.Initialize` kun `System.Exception` med id 1, så scriptet modtager altid en generisk undtagelse med værtens fejlmeddelelse. Hvis dit script fanger undtagelsen, er det fejlmeddelelsen, der identificerer den konkrete fejl.

## Oprydning [#teardown]

`WasmRuntimeBehaviour` videresender kun `OnDestroy` til gæsten, hvis scriptkomponenten definerer hændelsen. Derefter sætter `WasmVM.OnDestroy` flaget `Disposed`, fjerner abonnementerne på billedopdateringer, spilhændelser, input og verdenstilladelser og kobler værtens hændelsesmetoder fra. Når metoden har ryddet `VMData.Current` og frigivet Store og Module, kalder den `WasmNetworkManager.UnregisterVM`. Når spillet lukkes, frigiver `WasmManager.OnDestroy` begge linkere samt Engine og Config og stopper desuden timertråden.

Når spillet fjerner en verden fra hukommelsen, gendanner `WasmGlobalStateGuards.RestoreAll()` også den globale tilstand, som verdensscripts har ændret. Se [Grænser](limits.md#guards).

## Kilde [#source]

| Kilde | Indhold |
| --- | --- |
| `WasmVM` | Opsætning, modulcache, hændelser, tidspulje og oprydning |
| `WasmRuntimeBehaviour` | Unity-tilbagekald for hver scriptkomponent |
| `VMData` | Data pr. VM, som bindingerne læser |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Opsætning ved indlæsning af indhold og valg af linker |

## Relaterede sider [#related]

[Hændelser](events.md) samler de hændelser, scripts kan reagere på, mens [Arkitektur](architecture.md) beskriver de faste forbindelser mellem delene af kørselsmiljøet. [Tilladelser og adgangskontrol](permissions.md) gennemgår de undtagelser, en binding kan udløse.
