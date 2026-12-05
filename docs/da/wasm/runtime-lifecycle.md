---
title: Kørselsforløb
description: Sådan indlæser CVR et WASM-script fra modulet på dets WasmVMAnchor, sender hændelser til det og rydder op bagefter.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

Et scripts kørselsforløb begynder med `WasmVMAnchor` på indholdets rodobjekt. Den indeholder det kompilerede `WasmModuleAsset`. Når indholdet indlæses, tilføjer CVR en `WasmVM`, indlæser eller kompilerer modulet og instansierer det med verdenslinkeren eller proplinkeren. CVR kalder derefter `scripting_create_instance` og `scripting_deserialize_instance` for hver scriptkomponent. Fra da af kalder værten de eksporterede `scripting_call_*`-funktioner for at sende Unity-, fysik- og spilhændelser til scriptet.

## Faser

1. Under build kompilerer [buildforløbet](build-pipeline.md) din C#-kode til `Assets/WasmModule.wasm`, erstatter hver `WasmBehaviour` med en `WasmRuntimeBehaviour` og udfylder felterne på `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. Ved indlæsning af indhold tager `WasmScriptingBridge` to forskellige veje. Props og avatarer går gennem en opgave i indlæseren (`SetupWasmOnGameObject`), som kører `WasmVM.Setup` med `WasmManager.PropLinker`. Efter scenens indlæsningshændelse kører verdenen `SetupWasmInScene` med `WasmManager.WorldLinker` for alle de `WasmRuntimeBehaviour`-komponenter, der blev fundet under filtreringen af verdenen.
3. Under VM-opsætningen indlæses modulet, Store oprettes, og modulet instansieres. Derefter kaldes de eksporterede initialiseringsfunktioner, og hver scriptkomponent oprettes og deserialiseres.
4. Unity-tilbagekald på `WasmVM` og `WasmRuntimeBehaviour` samt spilhændelser fra CVR udløser kald til gæsten.
5. Under oprydningen frigiver `WasmVM.OnDestroy` Store og Module. Når spillet lukkes, frigiver `WasmManager.OnDestroy` linkerne, Engine og Config.

Hvis en verden behandles for sent (`FilteredInCVRWorldAwake` er false), springer broen hele opsætningen over og logger "World processing was done late, WASM will not be available for this world."

## Opsætning pr. VM

Her er en forkortet version af `WasmVM.Setup` i `WasmVM`.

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

For props og avatarer indlæses modulet og udfyldes stubs i en baggrundsopgave i indlæseren. Instansieringen og alle kald til gæsten køres på hovedtråden. Hvis opsætningen udløser en undtagelse, bliver den logget, og VM'en markeres med `IsCrashed`.

### Modulcache

`LoadCachedWasmModule` beregner en FNV-1a-hashværdi af modulets bytes og leder efter et serialiseret modul i indholdets cache. Hvis modulet findes, indlæses det med `Module.DeserializeFile`. Hvis klienten kører under Wine eller Proton, indlæses det fra et bytearray med `Module.Deserialize`. Hvis modulet mangler, kompileres det med `Module.FromBytes`, og resultatet af `module.Serialize()` skrives til cachen. Hvis læsning fra cachen fejler, kompileres modulet på ny.

### Udfyldning med stubs

`FillNonLinkedWithEmptyStubs` gennemgår modulets funktionsimporter og giver hver import, som linkeren ikke definerer, en stub, der nulstiller resultatfelterne. Derfor kan et propmodul indlæses, selv om det importerer en funktion, der kun virker i verdener. Af samme grund kan et modul bygget med en nyere CCK køre på en ældre klient.

## Instansiering af hver scriptkomponent

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` er indekset for scriptkomponentens klasse i buildet. `WasmBuildProcessor` sorterer klasserne efter klassenavnets FNV-1a-hashværdi og nummererer dem fra 0. Gæsten bruger id'et til at oprette den rigtige underklasse. Hvis et af de to kald udløser en WASM-trap, logges "WasmVM threw a trap exception", `IsCrashed` sættes, og komponenten `WasmVM` deaktiveres.

Scriptkomponenter, du tilføjer under kørsel med `WasmUtils.AddWasmBehaviour`, initialiseres via `WasmRuntimeBehaviour.LateInitialize`.

## Eksporterede funktioner til hændelser

`WasmVM.InitializeEvents` slår følgende eksporterede gæstefunktioner op én gang og gemmer dem i cachen.

### Unitys livscyklus

Hændelser for den enkelte scriptkomponent (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, render- og musehændelser osv.) går alle gennem den samme eksporterede funktion, `scripting_call_event(handle, scriptEventId)`, hvor `scriptEventId` kommer fra `WasmScripting.Enums.ScriptEvent`.

For opdateringshændelser når ét kald ud til alle aktive scriptkomponenter.

| Eksporteret gæstefunktion | Kaldes fra |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

Her peger `behavioursPtr` på et `long[count]` med referencer til scriptkomponenterne. Værten allokerer arrayet i gæstens hukommelse for hvert kald.

### Fysik

| Eksporteret gæstefunktion | Betydning |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

`colliderTypeId` kommer fra `TypeMap`, så gæsten kan oprette en wrapper til den konkrete collider-type.

### Scripthændelser

Omlagte UnityEvents og `TriggerScriptEvent` bruger disse funktioner.

| Eksporteret gæstefunktion | Argument |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | intet |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | streng |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool som i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | objekt i en wrapper |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | hændelsesabonnementer på værtssiden |

### Spilhændelser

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

VM'en abonnerer kun på en spilhændelse, hvis mindst én scriptkomponent i modulet definerer den (`WasmVMAnchor.definedGameEvents`). Du finder hele listen under [Hændelser](events.md).

## Forløb for hvert kald

Hvert hændelseskald følger de samme fire trin.

1. Afslut kaldet med det samme, hvis `IsCrashed` er sat. For opdaterings- og spilhændelser gælder det også, hvis ingen scriptkomponent er aktiv.
2. Kald `StartEpochTimer()`. Den sætter `VMData.Current`, fylder tidspuljen op og aktiverer beregningsbudgettet (se [Grænser](limits.md#compute-budget)).
3. Konvertér og overfør argumenterne til gæstens hukommelse, og kald den eksporterede funktion.
4. Kald `StopEpochTimer()`, som trækker den brugte tid fra tidspuljen og sætter timertråden til at vente.

I dette build håndteres `TrapException` kun under opsætning, oprettelse og deserialisering. En WASM-trap under en almindelig hændelse ender i Unitys log uden at markere VM'en som nedbrudt.

## Håndtering af undtagelser

Hver binding omslutter sin kode med `try`/`catch` og sender undtagelser til `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` logger undtagelsen som en fejl, slår et numerisk id op for undtagelsestypen ved at gennemgå dens basistyper, skriver UTF-8-beskeden til gæstens hukommelse med `scripting_alloc` og kalder `scripting_raise_exception(id, msgPtr, msgLen)`. I dette build registrerer `BindingManager.Initialize` kun `System.Exception` med id 1, så dit script får altid en generisk undtagelse med værtens besked. Hvis du fanger undtagelsen, skal du bruge beskeden til at afgøre, hvad der skete.

## Oprydning

`WasmRuntimeBehaviour` videresender `OnDestroy` til gæsten, hvis scriptkomponenten definerer hændelsen. Derefter sætter `WasmVM.OnDestroy` flaget `Disposed`, fjerner abonnementerne på billedopdateringer, spilhændelser, input og verdenstilladelser og afkobler værtens hændelseshåndteringer. Metoden rydder også `VMData.Current`, frigiver Store og Module og kalder `WasmNetworkManager.UnregisterVM`. Når spillet lukkes, frigiver `WasmManager.OnDestroy` begge linkere, Engine og Config og stopper timertråden.

Når en verden fjernes fra hukommelsen, gendanner `WasmGlobalStateGuards.RestoreAll()` også den globale tilstand, som verdensscripts har ændret (se [Grænser](limits.md#guards)).

## Kilde

| Kilde | Indhold |
| --- | --- |
| `WasmVM` | Opsætning, modulcache, hændelser, tidspulje og oprydning |
| `WasmRuntimeBehaviour` | Unity-tilbagekald for hver scriptkomponent |
| `VMData` | Data pr. VM, som bindingerne læser |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Opsætning ved indlæsning af indhold og valg af linker |

## Relateret

[Hændelser](events.md) har listen over hændelser, du kan bruge i scripts. [Arkitektur](architecture.md) viser, hvordan delene er forbundet, og [Tilladelser og adgangskontrol](permissions.md) forklarer, hvilke undtagelser en binding kan udløse.
