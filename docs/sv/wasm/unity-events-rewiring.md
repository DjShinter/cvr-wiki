---
title: Omkoppling av Unity-händelser
description: CCK kopplar om beständiga lyssnare i Unity när innehållet byggs, så att knappar, kryssrutor och reglage kan anropa metoder i WASM-skriptkomponenter.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

När en knapp kopplas till ett skript i Inspector sparar Unitys `UnityEvent` kopplingen som ett beständigt anrop, en mekanism som även används av bland annat `Button.onClick`, `Slider.onValueChanged` och utlösare i CCK. Anropets serialiserade data anger vilket `Object` anropet gäller och vad metoden heter.

När innehållet byggs ersätter CCK varje `WasmBehaviour` och kopplar därför om alla beständiga anrop som har komponenten som mål. Anropet riktas då till den nya `WasmRuntimeBehaviour`, där en av flera fördefinierade förmedlingsmetoder använder metodnamnet för att anropa rätt metod i WASM-modulen.

## Uppslagstabell för omkoppling [#the-rewrite-map]

Byggprocessorn slår upp rätt metoder och argumentfält för varje anrop i `WasmBuildProcessor.RewireMap`.

| Ursprunglig argumenttyp (`m_Mode`) | Skrivmetod | Utlösarmetod | Serialiserat argumentfält |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Fältet `m_Mode` anger ett av lägena i Unitys uppräkningstyp `PersistentListenerMode`.

| Värde | Läge | Omkoppling |
| --- | --- | --- |
| 0 | EventDefined | Händelsens generiska argumenttyp avgör vilken skrivmetod och utlösarmetod som används. Om händelsen saknar argument används `TriggerScriptEvent` utan händelseargument. |
| 1 | Void | Inget argument skickas, så ett enda anrop till `TriggerScriptEvent("MethodName")` räcker. |
| 2 | Object | `set__InternalEventObjectArg` + `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Två anrop i följd [#the-two-call-pattern]

I lägen där ett argument skickas ersätter byggprocessorn det serialiserade anropet med två anrop som körs i följd.

1. Skrivmetoden `set__InternalEventXxxArg(value)` lagrar argumentet i den skriptkomponent som används vid körning, oavsett om värdet är hårdkodat eller kommer från händelsen.
2. Utlösarmetoden `TriggerScriptEventXxx("MethodName")` förmedlar anropet till WASM-modulen, som hämtar det lagrade värdet och skickar det som argument till metoden.

Läget för anropet till skrivmetoden motsvarar argumentets ursprungliga typ (2 till 6), medan anropet till utlösarmetoden alltid använder läge `5` (String) eftersom det serialiserade argumentet är metodnamnet.

## Hårdkodade argument och argument från händelsen [#hardcoded-vs-event-defined-arguments]

Om till exempel `42` anges i Inspector för en händelse som tar ett heltal, sparas värdet som ett hårdkodat argument i det serialiserade beständiga anropet. I det fallet gäller `isHardcoded = true`, och skrivmetoden får samma värde som angavs i Inspector.

Ett argument från en händelse får sitt värde vid körning, till exempel när `Slider.onValueChanged(float)` skickar reglagets aktuella värde. När `isHardcoded = false` nollställer CCK skrivmetodens argumentfält när innehållet byggs, och körmiljön fyller sedan i värdet när anropet görs.

## `m_TargetAssemblyTypeName` [#m_targetassemblytypename]

CCK anger `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"` i fältet för varje omkopplat anrop. Det fullständiga typnamnet på värdsidan gör att Unity kan hitta metoden med hjälp av reflektion vid körning, även efter att den ursprungliga MonoScript-resursen har försvunnit.

## Krav på `[ExternallyVisible]` [#externallyvisible-is-required]

Attributet `WasmScripting.ExternallyVisibleAttribute` markerar att en metod får anropas från värden. Sedan Preview.11-WASM måste metoder som värden anropar via namn vara märkta med `WasmScripting.ExternallyVisibleAttribute`, och värden gör anropet via `TriggerScriptEvent(methodName)`.

Metoder som är kopplade till beständiga UnityEvent-lyssnare måste därför vara `public` och ha attributet `[ExternallyVisible]`, exempelvis vid anrop från Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, animationshändelser och CVRInteractable.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Metoder som kräver attributet [#what-needs-the-attribute]

Attributet krävs för alla metoder som en beständig UnityEvent-lyssnare pekar på, även när anropet saknar argument, som med `UnityEngine.UI.Button.onClick`. Kravet gäller också alla metoder som värden anropar via namn, exempelvis vid metodanrop från `CVRInteractable`, vid händelser från `CVRPointer` som förmedlas med `TriggerScriptEvent` och vid återanrop från animationshändelser.

### Metoder som fungerar utan attributet [#what-doesnt]

Unitys livscykelmetoder (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` och metodfamiljerna `OnTrigger*` och `OnCollision*`) behöver inget attribut, eftersom `WasmBuildProcessor.ScanForUnityEvents` matchar metodnamnen mot namnen i en uppräkningstyp. För spelhändelserna `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady` och `OnWorldPermissionsChanged` gör `ScanForGameEvents` samma kontroll. Sökningen hittar alltså även `OnInstanceOwnerChange`, men i den aktuella spelbuilden returnerar `Networking.GetInstanceOwner()` ingen faktisk spelare. Instansägaren kan därför inte användas för att avgöra vem som har skrivrätt. Ett sätt som fungerar beskrivs i [Nätverk](networking.md#authority-patterns).

Vid prenumeration via en delegat, till exempel `Networking.OnReceiveMessage += HandleMessage`, behövs heller inget attribut eftersom värden gör anropet via delegatens pekare utan att slå upp metodnamnet. Direkta anrop mellan skriptkomponenter i samma VM (`other.RunMethod()`) behöver inte heller attributet, eftersom vanliga C#-anrop inom modulen inte passerar gränsen till värden.

### Anrop till metoder utan attributet [#failure-mode]

Om attributet saknas på en metod som ett UnityEvent pekar på visas inget fel i redigeraren eller när innehållet byggs. CCK ersätter ändå lyssnaren med `TriggerScriptEvent("YourMethod")`, men koden som verktygskedjan genererar för att förmedla anrop i modulen saknar en post för metodnamnet. Knappen ser därför ut att vara kopplad i Inspector även om den vid körning varken startar skriptkoden eller ger något felmeddelande.

## Metodsignaturer med stöd för omkoppling [#supported-signatures]

För att CCK ska kunna koppla om anropet får metoden ta högst ett argument.

```csharp
public partial class Panel : WasmBehaviour
{
    public void OnButtonClicked()             { }   // Void mode
    public void OnSliderChanged(float v)      { }   // Float mode
    public void OnNameEntered(string name)    { }   // String mode
    public void OnToggled(bool on)            { }   // Bool mode
    public void OnCountSet(int n)             { }   // Int mode
    public void OnObjectPicked(UnityEngine.Object o) { }  // Object mode
}
```

Gränsen på ett argument gäller redan för Unitys beständiga anrop. En metod som tar flera argument får därför anropas från en händelsehanterare som tar emot värdena samlade i ett enda argument.

## Omkoppling i byggprocessen [#integration-in-the-build-flow]

Byggprocessen i `WasmBuildProcessor.BuildScripts` har tre steg, där omkopplingen kommer sist.

1. Ersätt `WasmBehaviour` med `WasmRuntimeBehaviour` och spara vilket nytt instans-ID som motsvarar varje gammalt ID.
2. Kör `RemapWasmBehaviourReferences(...)` för att låta alla serialiserade objektreferenser till den ursprungliga skriptkomponenten peka på ersättaren.
3. Kör `RewireUnityEvents(...)` för att rekursivt söka igenom varje Component efter `SerializedProperty`-poster av typen `PersistentCall`, och koppla om anrop till ersatta instans-ID:n enligt tabellen ovan.

## Loggning av omkopplingar [#debug-logging]

För varje omkoppling skriver byggprocessorn rader som i följande exempel.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Efter en CCK-build går det att söka efter loggraderna för ett visst beständigt anrop i Unitys Console för att se om det kopplades om.

## Begränsningar för lyssnare och argument [#what-to-avoid]

Dynamiska lyssnare som registreras med `UnityEvent.AddListener(lambda)` är tillfälliga och finns bara i C#:s körmiljö. WASM-skriptkomponenten saknar motsvarande funktion vid körning, så använd beständiga anrop som ställts in i Inspector eller förmedla händelser inom modulen med egen kod. Omkopplingstabellen omfattar bara de fem grundtyper som Unity kan serialisera samt `Object`. CCK kan därför inte koppla om gränssnittsanrop till metoder som tar flera argument eller till metoder vars argumenttyp inte går att serialisera, till exempel en egen struktur.

## Källa [#source]

| Typ | Roll |
| --- | --- |
| `WasmBuildProcessor` | Metoderna `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget` och `RewireEventDefinedTarget` samt uppslagstabellen `RewireMap`, där varje läge kopplas till en skrivmetod och en utlösarmetod. |
| `WasmRuntimeBehaviour` | Målet för de omkopplade anropen, med skrivmetoderna `_InternalEventXxxArg` och förmedlingsmetoderna `TriggerScriptEvent` / `TriggerScriptEvent{String,Int,Float,Bool,Object}`. |
| `WasmScripting.ExternallyVisibleAttribute` | Attribut som avgör vilka metoder modulens förmedlingskod kan anropa. |

## Vidare läsning [#related]

[Händelser](events.md) listar de Unity- och spelhändelser som byggprocessorn identifierar med en separat mekanism. [Modulens livscykel](runtime-lifecycle.md) beskriver hur exporterna `scripting_call_trigger_script_event*` tar emot anropen, och [Skriptarbete i WASM](authoring.md) beskriver vilka metodsignaturer som rekommenderas för skriptkomponenter.
