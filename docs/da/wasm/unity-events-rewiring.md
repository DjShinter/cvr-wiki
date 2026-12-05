---
title: Omlægning af Unity-hændelser
description: Sådan omskriver CCK kald til faste hændelseslyttere i Unity under build, så knapper, til/fra-knapper og skydere kan kalde metoder på WASM-scriptkomponenter.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Når du knytter en knap til et script i Inspector, gemmer Unitys `UnityEvent` tilknytningen som et kald til en fast hændelseslytter. De serialiserede data peger på et bestemt `Object` og angiver metodens navn. Det gælder blandt andet `Button.onClick`, `Slider.onValueChanged` og CCK-triggere. CCK erstatter hver `WasmBehaviour` under build og omskriver derfor også alle kald, der peger på den. Det nye mål er den tilsvarende `WasmRuntimeBehaviour`, og metoden skiftes ud med en af de faste viderestillingsmetoder, der kalder WASM-metoden ved navn.

## Opslagstabellen for omlægning

`WasmBuildProcessor.RewireMap` bestemmer, hvordan hvert kald omskrives.

| Oprindelig argumenttype (`m_Mode`) | Skrivemetode | Triggermetode | Serialiseret argumentfelt |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Værdierne i `m_Mode` kommer fra Unitys `PersistentListenerMode`.

| Værdi | Navn | Handling |
| --- | --- | --- |
| 0 | EventDefined | Bruger hændelsens generiske argumenttype. Kaldet omskrives til den tilsvarende skrive- og triggermetode eller til et `TriggerScriptEvent`-kald i tilstanden Void, hvis hændelsen ikke har et argument. |
| 1 | Void | Intet argument. Kaldet omskrives til ét kald til `TriggerScriptEvent("MethodName")`. |
| 2 | Object | Omskrives til `set__InternalEventObjectArg` + `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## De to kald

Når tilstanden angiver et argument, deler buildprocessoren det serialiserede kald op i to kald, der kører lige efter hinanden.

1. Skrivemetoden `set__InternalEventXxxArg(value)` gemmer enten det fast angivne argument eller argumentet fra hændelsen på scriptkomponenten under kørsel.
2. Triggermetoden `TriggerScriptEventXxx("MethodName")` sender kaldet videre til gæsten, der henter det gemte argument og kalder gæstemetoden.

Skrivemetodens kaldetilstand (2 til 6) angiver argumentets oprindelige type. Triggermetodens kald bruger altid tilstand `5` (String), fordi det serialiserede argument er metodenavnet som streng.

## Fast angivne argumenter og argumenter fra hændelsen

Et fast angivet argument gemmes i det serialiserede kald til den faste hændelseslytter, f.eks. når du indtaster `42` i Inspector for en hændelse med et int-argument. Her er `isHardcoded = true`, og skrivemetoden modtager den gemte værdi.

Et argument fra hændelsen kommer fra selve kaldet under kørsel, f.eks. den aktuelle værdi fra `Slider.onValueChanged(float)`. Her er `isHardcoded = false`. Under build nulstilles skrivemetodens argumentfelt, og under kørsel udfyldes det med den værdi, hændelsen sender.

## `m_TargetAssemblyTypeName`

Hvert omskrevet kald sætter feltet til `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, det fuldt kvalificerede navn på scriptkomponentens værtstype. Unity bruger navnet til at finde metoden med refleksion under kørsel, selv om det oprindelige MonoScript ikke længere findes.

## `[ExternallyVisible]` er påkrævet

Attributten `WasmScripting.ExternallyVisibleAttribute` (`WasmScripting.ExternallyVisibleAttribute`) gør det muligt at kalde en metode udefra, når værten bruger `TriggerScriptEvent(methodName)`. Siden Preview.11-WASM har det været den eneste måde, værten kan kalde en metode ved navn på.

Hver metode, du knytter til en fast UnityEvent-hændelseslytter (Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, animationshændelser, CVRInteractable osv.), skal derfor være `public` og have attributten `[ExternallyVisible]`.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Metoder, der kræver attributten

Enhver metode, som en fast UnityEvent-hændelseslytter peger på, skal have attributten, også når lytteren ikke modtager argumenter (`UnityEngine.UI.Button.onClick`). Det samme gælder alle metoder, værten kalder ved navn, f.eks. metodekald fra `CVRInteractable`, `CVRPointer`-hændelser sendt via `TriggerScriptEvent` og tilbagekald fra animationshændelser.

### Metoder, der kan bruges uden attributten

Unitys livscyklusmetoder (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` og metoderne i `OnTrigger*` / `OnCollision*`-familien) kan bruges uden attributten, fordi `WasmBuildProcessor.ScanForUnityEvents` finder dem ud fra navnene i enumtypen. `ScanForGameEvents` finder spilhændelser på samme måde (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`). Scanningen finder også `OnInstanceOwnerChange`, men i det nuværende klientbuild returnerer `Networking.GetInstanceOwner()` ingen faktisk spiller. Se, hvordan du kan vælge den styrende spiller i stedet, under [Netværk](networking.md#authority-patterns).

Abonnementer via delegater, f.eks. `Networking.OnReceiveMessage += HandleMessage`, fungerer også uden attributten. Værten kalder metoden via delegatens pointer uden at slå navnet op i hændelsesfordeleren. Direkte kald mellem scriptkomponenter i samme VM (`other.RunMethod()`) er almindelige C#-kald, der bliver i gæsten.

### Hvad sker der, hvis attributten mangler?

Hvis en metode, som en UnityEvent peger på, mangler attributten, får du ingen fejl i editoren eller under build. CCK erstatter stadig lytteren med `TriggerScriptEvent("YourMethod")`, men den hændelsesfordeler, som CCK's værktøjskæde genererer i gæsten, har ingen post for navnet. Kaldet gør derfor ingenting under kørsel. Knappen ser ud til at være knyttet til metoden i Inspector, men den kører aldrig din kode.

## Understøttede signaturer

CCK kan omlægge kald til metoder med højst ét argument.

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

Unitys faste hændelseslyttere kan kun pege på metoder med højst ét argument. Skal du kalde en metode med flere argumenter, så gør det fra en hændelsesmetode med ét argument, der samler de data, du skal bruge.

## Omlægning i buildforløbet

Omlægningen er det sidste af tre trin i `WasmBuildProcessor.BuildScripts`.

1. Buildprocessoren erstatter `WasmBehaviour` med `WasmRuntimeBehaviour` og gemmer sammenhængen mellem de gamle og de nye instans-id'er.
2. `RemapWasmBehaviourReferences(...)` omdirigerer de serialiserede objektreferencer fra den oprindelige scriptkomponent til den nye.
3. `RewireUnityEvents(...)` gennemgår alle Component-objekter rekursivt og leder efter `SerializedProperty`-poster af typen `PersistentCall`. Den finder posterne, der peger på instans-id'er fra de erstattede komponenter, og omskriver dem efter tabellen ovenfor.

## Logning til fejlfinding

Buildprocessoren logger hver omlægning med linjer som disse.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Hvis du har mistanke om, at et kald til en fast hændelseslytter ikke er blevet omlagt, så se efter linjerne for det i Unitys Console efter et CCK-build.

## Det skal du undgå

Dynamiske lyttere fra `UnityEvent.AddListener(lambda)` findes kun i C#-kørselsmiljøet. WASM-scriptkomponenten har ingen tilsvarende funktion, så opret kald til faste hændelseslyttere i Inspector, eller fordel selv hændelserne i gæsten. Kald fra brugerfladen til metoder med flere argumenter kan ikke omlægges. Det samme gælder argumenter, der ikke kan serialiseres, f.eks. en struct, du selv har defineret. Opslagstabellen dækker kun de fem primitive typer, som Unity kan serialisere, samt `Object`.

## Kilde

| Type | Rolle |
| --- | --- |
| `WasmBuildProcessor` | `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget` og opslagstabellen `RewireMap`, der kobler hver tilstand til en skrive- og en triggermetode. |
| `WasmRuntimeBehaviour` | Skrivemetoderne `_InternalEventXxxArg` og viderestillingsmetoderne `TriggerScriptEvent` / `TriggerScriptEvent{String,Int,Float,Bool,Object}`, som de omskrevne kald peger på. |
| `WasmScripting.ExternallyVisibleAttribute` | Attributten, som gæstens hændelsesfordeler leder efter. |

## Se også

Under [Hændelser](events.md) finder du de Unity- og spilhændelser, som buildprocessoren leder efter i en separat gennemgang. [Kørselsforløb](runtime-lifecycle.md) gennemgår de eksporterede funktioner `scripting_call_trigger_script_event*`, der modtager kaldene. Under [Skriv et WASM-script](authoring.md) finder du de anbefalede metodesignaturer til din scriptkomponent.
