---
title: Tillatelser og tilgangskontroll
description: Tilgangskontroll for WASM-skript i CVR med valg av verdenslenker eller proplenker og kontroll av eierkontekst og tilgangsområde i hver binding.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

CVR begrenser tilgangen for WASM-skript i to lag. Innholdstypen avgjør først hvilken lenker skriptet bruker, slik at propper og avatarer ikke får tilgang til API-er som bare finnes i verdener. I hver binding sammenligner deretter `WasmAccessManager.CheckAccess` skriptets eierkontekst og målobjektets tilgangsområde med maskene som ligger fast i bindingen. Metoden kaster `WasmAccessDeniedException` hvis en av verdiene faller utenfor den tilhørende masken.

## Lenker og innholdstype (første lag) [#layer-1-the-linker]

Fra og med CCK 4.0.2 Preview.3 kontrollerer spillet ikke lenger objektkonteksten under kjøring. Spillet bruker verdenslenkeren når det oppretter en skriptinstans for en verden, og proplenkeren for propper og avatarer. Se [Arkitektur](architecture.md#two-linkers-world-and-prop). Proplenkeren mangler funksjoner og egenskaper som bare er tilgjengelige i verdener, som `Object.Instantiate`, `FileStorage.WriteFile` og `RenderSettings.fog = ...`. Når spillet laster inn skriptet, erstatter det en slik import med en tom stub, slik at kallet i en prop eller avatar gir en standardverdi uten å kaste et unntak. Første gang det skjer, kan det være vanskelig å se hvorfor kallet ikke har noen virkning.

| Innholdstype | Lenker | Tilgang til API-er som bare finnes i verdener |
| --- | --- | --- |
| Verden | Verdenslenker | Ja |
| Prop | Proplenker | Nei |
| Avatar | Proplenker | Nei |

Hvis du vil kompilere ulike kodegrener for ulike innholdstyper, bruker du de betingede kompileringssymbolene `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` og `CVR_SCRIPTING_CONTEXT_AVATAR`. Se [Skriptskriving](authoring.md#compile-defines).

## Skriptkontekst (andre lag) [#layer-2-the-script-context]

`CVRScriptContext` fastsetter VM-ens objektkontekst og eierkontekst ut fra hvilken `ICleanableContent`-komponent som sitter på rotobjektet.

| Komponent på rotobjektet | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` for en prop den lokale spilleren satte ut | `Prop` | `Self` |
| `CVRSpawnable` for en prop en annen spiller satte ut | `Prop` | `Other` |
| Øvrige tilfeller, inkludert `CVRAvatar` | `None` | `None` |

`CVRScriptObjectContext` og de tilhørende enumene er definert som vist nedenfor. CCK har egne kopier av typene, blant annet `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar` er ikke lenger en verdi i `CVRScriptObjectContext`, men objektkonteksten avgjør fortsatt hvilket beregningsbudsjett skriptet får. Se [Grenser](limits.md#compute-budget).

:::caution[Avatarskript i denne builden]
Spillet gir VM-en eierkonteksten `None` når rotobjektet tilhører en avatar. Ingen eiermaske godtar `None`, heller ikke `Any`. I spillbuilden public-scripting 2026-11-28 (build 27001621) avvises derfor alle kall fra avatarskript til bindinger som bruker `CheckAccess`. Avatarskript kan fortsatt bruke nettverkskallene og andre bindinger som hopper over kontrollen, blant annet de fleste lesemetodene i CVR, som `Player.GetAllPlayers` og `Avatar.GetWearer`. Selv ved vanlig avlesning av en egenskap som `Transform.position` kaster de genererte Unity-bindingene `WasmAccessDeniedException`. Siden testmodusen i CCK-editoren alltid bruker `Self` / `Any`, blir feilen først synlig når du tester i spillklienten.
:::

## Målobjektets tilgangsområde [#scope-of-a-target-object]

Når verten gir et objekt et håndtak, registrerer `WasmAccessManager.GetWrappedObjectScope` tilgangsområdet. Reglene brukes i denne rekkefølgen, og den første som passer, avgjør verdien.

1. Gi objekter som er del av en prefab-ressurs, verdien `None`, som ingen tilgangskontroll godtar.
2. Gi interne CVR-objekter (`ContentTools.IsInternalObject`) verdien `ExternalContent`.
3. Gi objektet verdien `Self` hvis VM-en tilhører en prop og objektet ligger under proppens rotobjekt.
4. Kontroller om VM-en tilhører en verden og objektet ligger i verdensscenen (utenfor `DontDestroyOnLoad`). Hvis begge deler stemmer, får objektet `Self`.
5. Gi alle øvrige objekter, for eksempel andre spillere, avatarer og propper, verdien `ExternalContent`.

Når verten sender håndtak til skriptkomponenter inn i skriptet, gir den alltid håndtakene tilgangsområdet `Self`. `GameInternal` finnes i enumen og kan dukke opp i feilmeldinger, men ingen kode i denne builden tildeler verdien.

Fra et skript kan du lese et objekts tilgangsområde med `WasmUtils.GetScopeContext(obj)` og skriptets egen eierkontekst med `WasmUtils.GetOwnerContext()`.

## CheckAccess [#checkaccess]

Metoden for tilgangskontroll i `WasmScripting.WasmAccessManager` har følgende signatur.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

Metoden kontrollerer først tilgangsområdet og kaster et unntak hvis `scopeContextMask & targetScopeContext` gir 0. Så kontrollerer den eierkonteksten og kaster et unntak hvis `ownerContextMask & OwnerContext` gir 0. Når målobjektets tilgangsområde avvises, kan feilmeldingen være `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Når skriptets eierkontekst avvises, kan feilmeldingen være `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Bindingene kaller metoden gjennom `WasmBindingUtils.CheckAccess`. Hvis kontrollen kaster et unntak, fanger bindingen det opp og sender det videre til gjesten med `WasmBindingUtils.RaiseException`, slik at du kan håndtere det med `try`/`catch`. Verten skriver en feilmelding til loggen for hvert unntak den sender videre.

## Eksempler på tilgangskontroll [#worked-examples]

### Transform.position [#transformposition]

I `TransformLinks` kontrollerer lesemetoden og setteren tilgangsområdet mot hver sin maske.

```csharp
// Transform_get_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent,
    current.AccessManager.GetScope(selfId), "Transform_get_position_1");

// Transform_set_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self,
    current.AccessManager.GetScope(selfId), "Transform_set_position_1");
```

Skriptet kan dermed lese posisjonen til enhver Transform-komponent det har et håndtak til, bortsett fra komponenter i prefab-ressurser. Det kan bare flytte objekter i sitt eget innhold.

### Prop.Destroy [#propdestroy]

`PropBindings` krever eierkonteksten `Self` og tillater alle tilgangsområder. Verdensskript, som har eierkonteksten `Any`, kan gjøre kallet, mens et propskript bare kan gjøre det på klienten til spilleren som satte ut proppen.

### LocalPlayer.Respawn [#localplayerrespawn]

`LocalPlayerBindings` bruker `(Any, Any, Any)` i tilgangskontrollen. Siden funksjonen finnes i begge lenkerne, kan både verdensskript og propskript gjenopplive den lokale spilleren.

## Vanlige tilgangskrav [#rules-of-thumb]

De fleste genererte bindinger følger reglene i tabellen, men enkelte bindinger kan ha andre krav.

| Type kall | Eierkontekst | Tilgangsområde |
| --- | --- | --- |
| Lesemetoder på en instans | `Any` | `Self` eller `ExternalContent` |
| Settere og metoder som endrer instansen | `Any` | `Self` |
| Parametere med innpakkede objekter | `Any` | Kontrolleres vanligvis mot samme maske som målobjektet |
| Statiske hjelpemetoder for verdityper (`Vector3`, `Mathf`, `Quaternion`) | Ingen kontroll | Ingen kontroll fordi metodene kjører i gjesten |
| Lesemetoder i CVR (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Vanligvis ingen kontroll | Vanligvis ingen kontroll |
| Metoder som endrer tilstand i CVR (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, med `Self` for `Prop.Destroy` | `Any` eller tilgangsområdet til målobjektet |

Som hovedregel kan skriptet lese fritt, men bare skrive til objekter i sitt eget innhold. Hvis et kall mislykkes, viser symptomet hvilken kontroll som hindret det.

| Symptom | Årsak og løsning |
| --- | --- |
| "requires Self scope" | Kallet viser til et objekt utenfor skriptets eget innhold. Bruk et objekt under innholdets eget rotobjekt. |
| "requires Self owner context" | Bare klienten som eier innholdet, kan gjøre kallet. Kontroller eierkonteksten med `WasmUtils.GetOwnerContext()` først. |
| Kallet har ingen virkning og kaster ikke noe unntak | Skriptet kjører i en prop eller avatar, men funksjonen er bare tilgjengelig i verdener. |

## Kilde [#source]

| Type | Rolle |
| --- | --- |
| `CVRScriptContext` | Fastsetter objektkontekst og eierkontekst ut fra rotobjektets komponent. |
| `WasmAccessManager` | Holder oversikt over håndtak og inneholder `GetWrappedObjectScope` og `CheckAccess`. |
| `WasmBindingUtils` | Inneholder innpakningen rundt `CheckAccess`, `RaiseException` og navnene på tilgangsområder og eierkontekster. |
| `WasmAccessDeniedException` | Unntakstypen ved avvist tilgang. |
| `WasmScripting.CVRScriptContext` | Kopien i CCK, med `Self` / `Any` som reserveverdier bare i Unity-editoren. |

## Se også [#related]

[Verdenstillatelser](world-permissions.md) beskriver hvilke funksjoner brukeren må godkjenne i tillegg til disse kontrollene. Du finner bakgrunnen for de to lenkerne i [Arkitektur](architecture.md) og maskene for hver funksjon i [Vertsfunksjoner i CVR](api/cvr-bindings.md).
