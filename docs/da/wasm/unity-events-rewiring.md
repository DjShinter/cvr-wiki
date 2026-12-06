---
title: Omlægning af Unity-hændelser
description: Under build omskriver CCK kald til faste hændelseslyttere i Unity, så knapper, afkrydsningsfelter og skydere kan kalde metoder på WASM-scriptkomponenter.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Når du knytter en knap til et script i Inspector, gemmer Unitys `UnityEvent` tilknytningen som et kald til en fast hændelseslytter. Det vil sige, at Unity gemmer en serialiseret reference til et bestemt `Object` sammen med navnet på den metode, der skal kaldes. Blandt de hændelser, der bruger denne mekanisme, er `Button.onClick`, `Slider.onValueChanged` og CCK-triggere.

Da CCK erstatter hver `WasmBehaviour` under build, omskriver den også alle kald til faste hændelseslyttere, der peger på den oprindelige komponent. De omskrevne kald peger på den tilsvarende `WasmRuntimeBehaviour` og bruger en af de faste viderestillingsmetoder til at kalde den oprindelige metode ved navn i WASM-modulet.

## Opslagstabellen for omlægning [#the-rewrite-map]

Buildprocessoren slår argumenttypen op i `WasmBuildProcessor.RewireMap` for at vælge metoderne til det omskrevne kald.

| Oprindelig argumenttype (`m_Mode`) | Skrivemetode | Triggermetode | Serialiseret argumentfelt |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Feltet `m_Mode` angiver kaldets tilstand med en værdi fra Unitys `PersistentListenerMode`.

| Værdi | Navn | Handling |
| --- | --- | --- |
| 0 | EventDefined | Buildprocessoren vælger skrive- og triggermetoden ud fra hændelsens generiske argumenttype. Hvis hændelsen ikke har et argument, bruger den et enkelt kald til `TriggerScriptEvent` i tilstanden Void. |
| 1 | Void | Da hændelseslytteren ikke tager noget argument, bruger buildprocessoren kun `TriggerScriptEvent("MethodName")`. |
| 2 | Object | Buildprocessoren erstatter kaldet med `set__InternalEventObjectArg` efterfulgt af `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Kald med argument [#the-two-call-pattern]

Hvis kaldet har et argument, erstatter buildprocessoren det ene serialiserede kald med to kald, som kørselsmiljøet udfører umiddelbart efter hinanden.

1. Skrivemetoden `set__InternalEventXxxArg(value)` gemmer argumentet på den nye scriptkomponent, uanset om værdien er fast angivet eller kommer fra hændelsen.
2. Triggermetoden `TriggerScriptEventXxx("MethodName")` videresender kaldet til gæsten, som henter det gemte argument og bruger det til at kalde metoden i WASM-modulet.

Tilstanden for kaldet til skrivemetoden (2 til 6) svarer til argumentets oprindelige type, mens kaldet til triggermetoden altid bruger tilstand `5` (String), fordi triggermetoden får metodenavnet som sit serialiserede strengargument.

## Fast angivne argumenter og argumenter fra hændelsen [#hardcoded-vs-event-defined-arguments]

Hvis du f.eks. indtaster `42` i Inspector som heltalsargument til en hændelse, gemmer Unity værdien i det serialiserede kald til den faste hændelseslytter. I det tilfælde er `isHardcoded = true`, og skrivemetoden får den værdi, der er gemt i kaldet.

Når argumentet kommer fra selve hændelsen, leverer den først værdien under kørsel, f.eks. når `Slider.onValueChanged(float)` sender skyderens aktuelle værdi. I det tilfælde er `isHardcoded = false`, så buildprocessoren nulstiller skrivemetodens argumentfelt, og kørselsmiljøet udfylder feltet, når hændelsen udløses.

## `m_TargetAssemblyTypeName` [#m_targetassemblytypename]

For hvert omskrevet kald sætter buildprocessoren feltet til `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, som er det fuldt kvalificerede navn på scriptkomponentens værtstype. Navnet gør det muligt for Unity at finde metoden ved hjælp af refleksion under kørsel, selv om det oprindelige MonoScript ikke længere findes.

## Krav om `[ExternallyVisible]` [#externallyvisible-is-required]

Attributten `WasmScripting.ExternallyVisibleAttribute` gør en metode tilgængelig uden for WASM-modulet. For værten betyder markeringen med `WasmScripting.ExternallyVisibleAttribute`, at metoden kan kaldes via `TriggerScriptEvent(methodName)`. Siden Preview.11-WASM har det været værtens eneste måde at kalde en metode ved navn på.

Det betyder, at en metode skal være `public` og have attributten `[ExternallyVisible]`, hvis en fast hændelseslytter i UnityEvent peger på den. Det gælder f.eks. lyttere på Button.onClick, Toggle.onValueChanged og Slider.onValueChanged samt lyttere knyttet til animationshændelser og CVRInteractable.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Metoder, der kræver attributten [#what-needs-the-attribute]

En metode, der er knyttet til en fast hændelseslytter i UnityEvent, kræver attributten, også hvis lytteren ikke modtager et argument (`UnityEngine.UI.Button.onClick`). Kravet gælder desuden alle andre metoder, som værten kalder ved navn, f.eks. metoder kaldt fra `CVRInteractable`, metoder knyttet til `CVRPointer`-hændelser, der videresendes via `TriggerScriptEvent`, og callbacks til animationshændelser.

### Metoder, der kan bruges uden attributten [#what-doesnt]

Unitys livscyklusmetoder behøver ikke attributten. Det gælder `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` samt metoderne under `OnTrigger*` og `OnCollision*`, fordi `WasmBuildProcessor.ScanForUnityEvents` finder dem ved at sammenligne metodenavnene med navnene i enumtypen. På samme måde finder `ScanForGameEvents` metoderne til spilhændelserne `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady` og `OnWorldPermissionsChanged`. Opslaget finder også `OnInstanceOwnerChange`, men da `Networking.GetInstanceOwner()` i det nuværende klientbuild ikke returnerer en faktisk spiller, kan instansejeren ikke bruges som styrende spiller. En fremgangsmåde, der virker, er beskrevet under [Netværk](networking.md#authority-patterns).

Abonnementer via delegater, f.eks. `Networking.OnReceiveMessage += HandleMessage`, kræver heller ikke attributten, fordi værten bruger delegatens pointer til at kalde metoden direkte uden navneopslag i hændelsesfordeleren. Det samme gælder direkte kald mellem scriptkomponenter i samme VM (`other.RunMethod()`). De er almindelige C#-kald, som bliver i gæsten.

### Hvorfor bliver metoden ikke kaldt, når Unity-hændelsen udløses? [#failure-mode]

Hvis metoden, som en UnityEvent peger på, mangler attributten, vises der ingen fejl i editoren eller under build. CCK omskriver stadig kaldet til `TriggerScriptEvent("YourMethod")`, men CCK's værktøjskæde medtager ikke metodenavnet i gæstens hændelsesfordeler. Derfor sker der ingenting, når kaldet udføres i spillet. Knappen ser ud til at være knyttet til metoden i Inspector, selv om metoden aldrig kører, når der trykkes på knappen.

## Understøttede signaturer [#supported-signatures]

Ved omlægningen understøtter CCK kun metoder, der tager nul eller ét argument.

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

Da en fast hændelseslytter i Unity heller ikke kan pege direkte på en metode med flere argumenter, skal du kalde sådanne metoder fra en hændelsesmetode, hvor ét argument samler de nødvendige data.

## Omlægning i buildforløbet [#integration-in-the-build-flow]

Kald til faste hændelseslyttere omlægges i det sidste af de tre trin i `WasmBuildProcessor.BuildScripts`.

1. Buildprocessoren erstatter `WasmBehaviour` med `WasmRuntimeBehaviour` og registrerer de nye instans-id'er sammen med de id'er, de erstatter.
2. `RemapWasmBehaviourReferences(...)` ændrer de serialiserede objektreferencer til de oprindelige scriptkomponenter, så de peger på de tilsvarende nye komponenter.
3. `RewireUnityEvents(...)` gennemgår rekursivt alle objekter af typen Component for at finde `SerializedProperty`-poster af typen `PersistentCall`. Funktionen omskriver de poster, der peger på et erstattet instans-id, efter opslagstabellen ovenfor.

## Omlægninger i Unitys Console [#debug-logging]

Buildprocessoren skriver hver omlægning til loggen, som i dette eksempel.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Hvis du vil kontrollere, om et kald til en fast hændelseslytter er blevet omlagt, så søg efter loglinjerne for kaldet i Unitys Console efter et CCK-build.

## Begrænsninger ved omlægning [#what-to-avoid]

Dynamiske hændelseslyttere, der tilføjes med `UnityEvent.AddListener(lambda)`, er ikke faste hændelseslyttere. De findes kun i C#-kørselsmiljøet, og da WASM-scriptkomponenten ikke har en tilsvarende funktion, skal du enten oprette kald til faste hændelseslyttere i Inspector eller selv fordele hændelserne i gæsten. Buildprocessoren kan ikke omlægge kald fra brugerfladen til metoder med flere argumenter eller kald med argumenttyper, der ikke kan serialiseres, f.eks. en selvdefineret struct. Opslagstabellen omfatter kun de fem primitive typer, som Unity kan serialisere, samt `Object`.

## Kilde [#source]

| Type | Rolle |
| --- | --- |
| `WasmBuildProcessor` | Omlægningen foregår i `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget` og `RewireEventDefinedTarget`. Opslagstabellen `RewireMap` angiver, hvilken skrive- og triggermetode der hører til hver tilstand. |
| `WasmRuntimeBehaviour` | De omskrevne kald bruger skrivemetoderne `_InternalEventXxxArg` og viderestillingsmetoderne `TriggerScriptEvent` og `TriggerScriptEvent{String,Int,Float,Bool,Object}`. |
| `WasmScripting.ExternallyVisibleAttribute` | Gæstens hændelsesfordeler ser efter denne attribut på metoden. |

## Relaterede sider [#related]

[Hændelser](events.md) viser, hvilke Unity- og spilhændelser buildprocessoren finder gennem det særskilte opslag af hændelsesmetoder. [Kørselsforløb](runtime-lifecycle.md) beskriver de eksporterede gæstefunktioner `scripting_call_trigger_script_event*`, der modtager kaldene, mens [Udvikling af et WASM-script](authoring.md) viser de anbefalede metodesignaturer til scriptkomponenten.
