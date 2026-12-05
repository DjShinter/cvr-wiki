---
title: Omkobling av Unity-hendelser
description: Slik kobler CCK om vedvarende hendelseslyttere i Unity under bygging, slik at knapper, av/på-brytere og glidebrytere kan kalle metoder i WASM-skriptkomponenter.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Når du kobler en knapp til et skript i Inspector, lagrer Unitys `UnityEvent` koblingen som et vedvarende kall. Blant annet `Button.onClick`, `Slider.onValueChanged` og CCK-utløsere bruker slike kall. Hvert kall lagres som serialiserte data som peker på et bestemt `Object` og et metodenavn. CCK erstatter hver `WasmBehaviour` under bygging og kobler samtidig om alle vedvarende kall som peker på den. Kallet får den nye `WasmRuntimeBehaviour`-komponenten som mål og bruker en av et fast sett med videresendingsmetoder til å kalle WASM-metoden ved navn.

## Omkoblingstabellen

Byggeprosessoren bruker `WasmBuildProcessor.RewireMap` til å slå opp hvilke metoder kallet skal bruke.

| Opprinnelig argumenttype (`m_Mode`) | Setter | Utløsermetode | Serialisert argumentfelt |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Verdiene for `m_Mode` kommer fra Unitys `PersistentListenerMode`.

| Verdi | Navn | Handling |
| --- | --- | --- |
| 0 | EventDefined | Bruker hendelsens generiske argumenttype. Kallet kobles om til den tilhørende setteren og utløsermetoden, eller til `TriggerScriptEvent` i Void-modus hvis hendelsen ikke har noe argument. |
| 1 | Void | Uten argument. Kallet erstattes med ett kall til `TriggerScriptEvent("MethodName")`. |
| 2 | Object | Kallet kobles om til `set__InternalEventObjectArg` + `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## De to kallene

For hver modus med et argument erstatter byggeprosessoren det ene serialiserte kallet med to kall etter hverandre.

1. Setteren `set__InternalEventXxxArg(value)` lagrer det hardkodede eller hendelsesbestemte argumentet i skriptkomponenten som brukes under kjøring.
2. Utløsermetoden `TriggerScriptEventXxx("MethodName")` sender hendelsen videre til gjesten, som henter det lagrede argumentet og kaller gjestemetoden.

Setterkallet bruker modus 2 til 6, alt etter den opprinnelige argumenttypen. Kallet til utløsermetoden bruker alltid modus `5` (String), fordi det serialiserte argumentet er metodenavnet som tekststreng.

## Hardkodede og hendelsesbestemte argumenter

Et hardkodet argument lagres i det vedvarende kallet, for eksempel når du skriver inn `42` i Inspector for en hendelse med et heltallsargument. Da er `isHardcoded = true`, og setteren får verdien du skrev inn.

Et hendelsesbestemt argument kommer fra selve kallet under kjøring, for eksempel gjeldende verdi fra `Slider.onValueChanged(float)`. Da er `isHardcoded = false`. Byggeprosessoren nullstiller argumentfeltet til setteren, og kjøremiljøet fyller det inn når hendelsen inntreffer.

## `m_TargetAssemblyTypeName`

For hvert omkoblet kall settes feltet til `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, det fullstendig kvalifiserte navnet på vertstypen som kjører skriptkomponenten. Unity bruker navnet til å slå opp metoden med refleksjon under kjøring, selv om den opprinnelige MonoScript ikke lenger finnes.

## `[ExternallyVisible]` er påkrevd

Attributtet `WasmScripting.ExternallyVisibleAttribute` (`WasmScripting.ExternallyVisibleAttribute`) gjør en metode tilgjengelig utenfor WASM-modulen. Verten kan da kalle den via `TriggerScriptEvent(methodName)`. Fra og med Preview.11-WASM er dette den eneste måten verten kan kalle en metode ved navn.

Alle metoder du kobler til en vedvarende UnityEvent-lytter (Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, animasjonshendelser, CVRInteractable og lignende) må derfor være `public` og ha `[ExternallyVisible]`.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Metoder som trenger attributtet

Alle metoder en vedvarende UnityEvent-lytter peker på, trenger attributtet. Det gjelder også lyttere uten argumenter (`UnityEngine.UI.Button.onClick`). Det samme gjelder alle metoder verten kaller ved navn, for eksempel metodekall fra `CVRInteractable`, `CVRPointer`-hendelser som går gjennom `TriggerScriptEvent`, og tilbakekall for animasjonshendelser.

### Metoder som klarer seg uten attributtet

Unitys livssyklusmetoder (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` og metodene i familiene `OnTrigger*` og `OnCollision*`) trenger ikke attributtet. `WasmBuildProcessor.ScanForUnityEvents` finner dem ved å sammenligne med navnene i en enum. Spillhendelsene (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`) finner den på samme måte med `ScanForGameEvents`. Byggeprosessoren finner `OnInstanceOwnerChange` på samme måte som de andre, men `Networking.GetInstanceOwner()` gir deg ingen faktisk spiller i det gjeldende spillbygget. Bruk framgangsmåten i [Nettverk](networking.md#authority-patterns) når du trenger å avgjøre hvem som har autoritet.

Når du abonnerer via en delegat (for eksempel `Networking.OnReceiveMessage += HandleMessage`), trenger metoden heller ikke attributtet. Verten kaller metoden gjennom delegatpekeren uten å slå opp navnet. Direkte kall mellom skriptkomponenter i samme virtuelle maskin (`other.RunMethod()`) er vanlige C#-kall som aldri går via verten.

### Når attributtet mangler

Hvis en metode som en UnityEvent peker på, mangler attributtet, får du ingen feil i editoren eller under bygging. Omkoblingen erstatter fremdeles lytteren med `TriggerScriptEvent("YourMethod")`. Koden som CCK-verktøykjeden genererer for å sende hendelsen videre i gjesten, har imidlertid ingen oppføring for metodenavnet. Knappen ser ut til å være koblet til i Inspector, men kallet gjør ingenting under kjøring og gir ingen feilmelding.

## Støttede metodesignaturer

Omkobling støtter metoder med høyst ett argument.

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

Et vedvarende Unity-kall kan bare peke på en metode med høyst ett argument. Pakk verdiene i ett argument til hendelsesbehandleren, og kall metoden med flere argumenter derfra.

## Omkobling i byggeprosessen

I `WasmBuildProcessor.BuildScripts` er omkoblingen det siste av tre trinn.

1. Erstatt `WasmBehaviour` med `WasmRuntimeBehaviour`, og lagre koblingen mellom gamle og nye instans-ID-er.
2. Kjør `RemapWasmBehaviourReferences(...)` for å oppdatere serialiserte objektreferanser som pekte på den gamle skriptkomponenten, slik at de peker på den nye.
3. Kjør `RewireUnityEvents(...)` for å gå rekursivt gjennom hver Component og se etter `SerializedProperty`-oppføringer av typen `PersistentCall`. Koble om oppføringene som peker på en erstattet instans-ID, i tråd med tabellen over.

## Feilsøking med loggen

Byggeprosessoren logger hver omkobling med linjer som disse.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Hvis du mistenker at et vedvarende kall ikke ble koblet om, kan du se etter logglinjene for kallet i Unity-konsollen etter at du har bygd med CCK.

## Hva du bør unngå

Dynamiske lyttere fra `UnityEvent.AddListener(lambda)` finnes bare i C#-kjøremiljøet. WASM-skriptkomponenten har ingen tilsvarende funksjon, så sett opp vedvarende kall i Inspector eller send hendelsene videre selv inne i gjesten. Omkoblingen støtter verken UI-kall til metoder med flere argumenter eller argumenter av typer som ikke kan serialiseres, for eksempel en struktur du har definert selv. Tabellen dekker bare de fem primitivtypene Unity kan serialisere, samt `Object`.

## Kilde

| Type | Rolle |
| --- | --- |
| `WasmBuildProcessor` | `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget` og oppslagsverket `RewireMap`, som kobler hver modus til en setter og en utløsermetode. |
| `WasmRuntimeBehaviour` | Setterne `_InternalEventXxxArg` og videresendingsmetodene `TriggerScriptEvent` / `TriggerScriptEvent{String,Int,Float,Bool,Object}` som kallene kobles om til. |
| `WasmScripting.ExternallyVisibleAttribute` | Attributtet som styrer hvilke metoder gjesten kan slå opp ved videresending. |

## Se også

[Hendelser](events.md) viser Unity-hendelsene og spillhendelsene som byggeprosessoren finner med et eget oppslag. [Livssyklusen til skript](runtime-lifecycle.md) beskriver eksportene `scripting_call_trigger_script_event*` som tar imot kallene. I [Skriv et WASM-skript](authoring.md) finner du anbefalte metodesignaturer for skriptkomponenten din.
