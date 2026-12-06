---
title: Omkobling av Unity-hendelser
description: Under bygging kobler CCK om lagrede UnityEvent-lyttere slik at knapper, av/på-brytere og glidebrytere i brukergrensesnittet kan kalle metoder i WASM-skriptkomponenter.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Når du kobler en knapp til et skript i Inspector, lagrer Unitys `UnityEvent` koblingen som et vedvarende kall. Blant annet `Button.onClick`, `Slider.onValueChanged` og utløsere i CCK bruker slike kall, som består av serialiserte data med en referanse til et bestemt `Object` og navnet på metoden. Under bygging erstatter CCK alle `WasmBehaviour`-komponenter og kobler derfor også om de vedvarende kallene som peker på dem. Det nye målet er `WasmRuntimeBehaviour`, og kallet går via én av flere faste videresendingsmetoder som kaller WASM-metoden ved navn.

## Omkoblingstabellen [#the-rewrite-map]

`WasmBuildProcessor.RewireMap` angir hvilke metoder byggeprosessoren bruker for hver argumenttype.

| Opprinnelig argumenttype (`m_Mode`) | Setter | Utløsermetode | Felt for det serialiserte argumentet |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Unity definerer verdiene for `m_Mode` i `PersistentListenerMode`.

| Verdi | Navn | Handling |
| --- | --- | --- |
| 0 | EventDefined | Hendelsens generiske argumenttype avgjør hvilken setter og utløsermetode byggeprosessoren velger. Har hendelsen ingen argumenter, velger den `TriggerScriptEvent` i Void-modus. |
| 1 | Void | Når kallet ikke har noe argument, erstatter byggeprosessoren det med ett kall til `TriggerScriptEvent("MethodName")`. |
| 2 | Object | Byggeprosessoren bruker `set__InternalEventObjectArg` etterfulgt av `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Kall til setter og utløsermetode [#the-two-call-pattern]

I moduser med argumenter deler byggeprosessoren det serialiserte kallet i to kall som kjøres etter hverandre.

1. Se først på setteren `set__InternalEventXxxArg(value)`, som lagrer det hardkodede eller hendelsesbestemte argumentet i skriptkomponenten som brukes under kjøring.
2. Følg deretter kallet fra utløsermetoden `TriggerScriptEventXxx("MethodName")` til gjesten, som henter argumentet fra skriptkomponenten og kaller gjestemetoden.

For setteren angir modus 2 til 6 typen på det opprinnelige argumentet, mens utløsermetoden alltid får modus `5` (String) fordi det serialiserte argumentet er metodenavnet i form av en streng.

## Hardkodede og hendelsesbestemte argumenter [#hardcoded-vs-event-defined-arguments]

Hvis du skriver inn `42` i Inspector for en hendelse med et heltallsargument, lagrer Unity verdien i det serialiserte vedvarende kallet. Med et slikt hardkodet argument er `isHardcoded = true`, og setteren får nøyaktig den verdien som ble lagret.

Et hendelsesbestemt argument får verdien sin fra kallet under kjøring, som når `Slider.onValueChanged(float)` sender den gjeldende verdien. Da er `isHardcoded = false`, og byggeprosessoren nullstiller setterens argumentfelt slik at kjøremiljøet kan fylle det inn når hendelsen utløses.

## `m_TargetAssemblyTypeName` [#m_targetassemblytypename]

Byggeprosessoren setter feltet til `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"` i alle kall den kobler om. Med dette fullstendig kvalifiserte navnet på skriptkomponentens vertstype kan Unity finne metoden ved hjelp av refleksjon under kjøring, selv om det opprinnelige MonoScript-objektet er borte.

## Krav til `[ExternallyVisible]` [#externallyvisible-is-required]

Attributtet `WasmScripting.ExternallyVisibleAttribute` (`WasmScripting.ExternallyVisibleAttribute`) gjør metoden tilgjengelig utenfor WASM-modulen, slik at verten kan kalle den via `TriggerScriptEvent(methodName)`. Siden Preview.11-WASM har dette vært den eneste måten verten kan kalle metoden ved navn.

Når du kobler en metode til en lagret UnityEvent-lytter, må metoden derfor være `public` og ha `[ExternallyVisible]`. Dette gjelder blant annet Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, animasjonshendelser og CVRInteractable.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Metoder med krav om attributtet [#what-needs-the-attribute]

En metode som er koblet til en lagret UnityEvent-lytter, trenger attributtet selv om lytteren ikke tar noe argument, som ved `UnityEngine.UI.Button.onClick`. Kravet gjelder også alle metoder verten kaller ved navn, blant annet fra `CVRInteractable`, ved `CVRPointer`-hendelser som går via `TriggerScriptEvent`, og i callbacker for animasjonshendelser.

### Metoder uten krav om attributtet [#what-doesnt]

Unitys livssyklusmetoder (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` og metodene i familiene `OnTrigger*` og `OnCollision*`) trenger ikke attributtet, fordi `WasmBuildProcessor.ScanForUnityEvents` finner dem ut fra navnene i en enum. Det samme gjelder spillhendelsene (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`), som byggeprosessoren finner på tilsvarende måte med `ScanForGameEvents`. Byggeprosessoren finner også `OnInstanceOwnerChange`, men fordi `Networking.GetInstanceOwner()` ikke returnerer en faktisk spiller i gjeldende spillbuild, kan du ikke bruke instanseieren til å avgjøre hvem som har styringsrett. Bruk mønsteret i [Nettverk](networking.md#authority-patterns).

Ved abonnement via en delegat, som i `Networking.OnReceiveMessage += HandleMessage`, kaller verten metoden gjennom delegatpekeren uten å slå opp metodenavnet. Metoden trenger derfor ikke attributtet. Det samme gjelder direkte kall mellom skriptkomponenter i samme virtuelle maskin (`other.RunMethod()`), fordi de er vanlige C#-kall som aldri går via verten.

### Hvorfor har et omkoblet UnityEvent-kall ingen virkning? [#failure-mode]

Når en UnityEvent-lytter peker på en metode som mangler attributtet, melder verken Unity-editoren eller byggeprosessen fra om feilen. Byggeprosessoren erstatter fortsatt lytteren med `TriggerScriptEvent("YourMethod")`, men CCK-verktøykjeden legger ikke inn metodenavnet i koden som videresender kallet hos gjesten. Derfor ser knappen ut til å være riktig koblet i Inspector, selv om kallet verken kjører metoden eller gir en feilmelding.

## Støttede metodesignaturer [#supported-signatures]

Byggeprosessoren kan bare koble om kall til metoder som tar høyst ett argument.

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

Unitys system for vedvarende kall kan i utgangspunktet ikke peke på metoder med flere argumenter. Samle verdiene i ett argument til hendelsesbehandleren, som deretter kan kalle metoden med de enkelte argumentene.

## Omkobling i byggeprosessen [#integration-in-the-build-flow]

Omkoblingen skjer i det tredje og siste trinnet i `WasmBuildProcessor.BuildScripts`.

1. Bytt ut `WasmBehaviour` med `WasmRuntimeBehaviour`, og ta vare på sammenhengen mellom de gamle og de nye instans-ID-ene.
2. Bruk `RemapWasmBehaviourReferences(...)` til å la alle serialiserte objektreferanser til den gamle skriptkomponenten peke på den nye.
3. Bruk `RewireUnityEvents(...)` til å lete rekursivt gjennom alle komponentene etter `SerializedProperty`-oppføringer av typen `PersistentCall`. Koble om kallene som peker på en erstattet instans-ID, etter reglene i omkoblingstabellen.

## Loggmeldinger fra omkoblingen [#debug-logging]

For hver omkobling skriver byggeprosessoren logglinjer som disse.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Hvis du er usikker på om byggeprosessoren har koblet om et vedvarende kall, se etter logglinjene for kallet i Console etter en CCK-build.

## Begrensninger ved omkobling [#what-to-avoid]

Dynamiske lyttere som registreres med `UnityEvent.AddListener(lambda)`, finnes bare i C#-kjøremiljøet og inngår ikke blant de vedvarende kallene. Siden WASM-skriptkomponenten ikke har noen tilsvarende funksjon, kan du sette opp vedvarende kall i Inspector eller håndtere videresendingen i gjesten selv. Byggeprosessoren kan heller ikke koble om kall fra brukergrensesnittet til metoder med flere argumenter eller kall med argumenter av typer som Unity ikke kan serialisere, for eksempel en egendefinert struktur. Omkoblingstabellen omfatter bare de fem primitivtypene Unity kan serialisere, i tillegg til `Object`.

## Kilde [#source]

| Type | Rolle |
| --- | --- |
| `WasmBuildProcessor` | Metodene `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget` og `RewireEventDefinedTarget` samt oppslagstabellen `RewireMap`, som angir setter og utløsermetode for hver modus. |
| `WasmRuntimeBehaviour` | Kallene kobles om til setterne `_InternalEventXxxArg` og videresendingsmetodene `TriggerScriptEvent` / `TriggerScriptEvent{String,Int,Float,Bool,Object}`. |
| `WasmScripting.ExternallyVisibleAttribute` | Attributtet gjestens videresendingskode ser etter. |

## Relatert dokumentasjon [#related]

[Hendelser](events.md) viser hvilke Unity-hendelser og spillhendelser byggeprosessoren finner gjennom et eget oppslag. [Livssyklusen til skript](runtime-lifecycle.md) beskriver eksportene `scripting_call_trigger_script_event*` som tar imot de omkoblede kallene, og [WASM-skript fra bunnen av](authoring.md) viser metodesignaturene som anbefales for skriptkomponenten.
