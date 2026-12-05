---
title: Tillatelser og tilgangskontroll
description: Slik begrenser CVR hva et WASM-skript får tilgang til, med verdens- eller rekvisittlenkeren, eierkontekst, tilgangsområde og tilgangskontroll i hver binding.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

Tilgangen til et WASM-skript avgjøres i to lag. Først bestemmer innholdstypen hvilken lenker skriptet bruker. API-er som bare er tilgjengelige i verdener, mangler derfor i rekvisitter og avatarer. I hver binding sammenligner så `WasmAccessManager.CheckAccess` skriptets eierkontekst og målobjektets tilgangsområde med maskene som er hardkodet i bindingen. Hvis en av dem faller utenfor maska, kastes `WasmAccessDeniedException`.

## Lenkeren i første lag

Fra og med CCK 4.0.2 Preview.3 blir objektkonteksten ikke lenger sjekket under kjøring. Verdener instansieres med verdenslenkeren, mens rekvisitter og avatarer bruker rekvisittlenkeren (se [Arkitektur](architecture.md#two-linkers-world-and-prop)). Funksjoner og egenskaper som bare er tilgjengelige i verdener, som `Object.Instantiate`, `FileStorage.WriteFile` og `RenderSettings.fog = ...`, er ikke definert i rekvisittlenkeren. Ved innlasting får importen en tom stub. I en rekvisitt eller avatar returnerer kallet derfor en standardverdi uten å kaste et unntak. Det kan være vanskelig å oppdage første gang.

| Innhold | Lenker | Får tilgang til API-er som bare finnes i verdener |
| --- | --- | --- |
| Verden | Verdenslenker | Ja |
| Rekvisitt | Rekvisittlenker | Nei |
| Avatar | Rekvisittlenker | Nei |

Bruk de betingede kompileringssymbolene `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` og `CVR_SCRIPTING_CONTEXT_AVATAR` for å velge kodegren ved kompilering (se [Skriptskriving](authoring.md#compile-defines)).

## Skriptkonteksten i andre lag

`CVRScriptContext` klassifiserer VM-en ut fra komponenten `ICleanableContent` på rotobjektet.

| Komponent på rotobjektet | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` satt ut av den lokale spilleren | `Prop` | `Self` |
| `CVRSpawnable` satt ut av en annen spiller | `Prop` | `Other` |
| Alt annet, inkludert `CVRAvatar` | `None` | `None` |

Enumene er `CVRScriptObjectContext` og de beslektede typene. Kopiene i CCK ligger i `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar` er ikke lenger en verdi i `CVRScriptObjectContext`. Objektkonteksten avgjør fortsatt hvilket beregningsbudsjett skriptet får (se [Grenser](limits.md#compute-budget)).

:::caution[Avatar scripts in this build]
En avatarrot får eierkonteksten `None`. Ingen eiermaske godtar `None`, heller ikke `Any`. I spillbygget public-scripting 2026-11-28 (bygg 27001621) feiler derfor alle bindinger som kaller `CheckAccess`, når et avatarskript bruker dem. Avatarskript kan fortsatt bruke bindinger uten tilgangskontroll. Det gjelder de fleste lesemetodene i CVR, som `Player.GetAllPlayers` og `Avatar.GetWearer`, samt nettverkskallene. Genererte Unity-bindinger, også enkle lesemetoder som `Transform.position`, kaster `WasmAccessDeniedException`. Testmodusen i CCK-editoren bruker alltid `Self` / `Any`, så du ser det først når du tester i klienten.
:::

## Tilgangsområdet til et målobjekt

Når verten pakker inn et objekt i et håndtak, registrerer `WasmAccessManager.GetWrappedObjectScope` tilgangsområdet etter den første regelen som passer.

1. Objektet er del av en prefab-ressurs. Det får `None`, som ingen tilgangskontroll godtar.
2. Objektet er internt i CVR (`ContentTools.IsInternalObject`). Det får `ExternalContent`.
3. VM-en tilhører en rekvisitt, og objektet ligger under rekvisittens rotobjekt. Det får `Self`.
4. VM-en tilhører en verden, og objektet ligger i verdensscenen (ikke `DontDestroyOnLoad`). Det får `Self`.
5. Alle andre objekter, som andre spillere, avatarer og rekvisitter, får `ExternalContent`.

Håndtakene til skriptkomponentene som sendes inn til skriptet ditt, pakkes alltid inn med `Self`. `GameInternal` finnes i enumen og vises i feilmeldinger. Ingen kode i dette bygget tildeler den verdien.

I skriptet kan du bruke `WasmUtils.GetScopeContext(obj)` til å finne tilgangsområdet til et objekt og `WasmUtils.GetOwnerContext()` til å finne skriptets eierkontekst.

## CheckAccess

Tilgangskontrollen ligger i `WasmScripting.WasmAccessManager`.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

Metoden sjekker først tilgangsområdet og kaster et unntak hvis `scopeContextMask & targetScopeContext` er 0. Deretter sjekker den eierkonteksten og kaster et unntak hvis `ownerContextMask & OwnerContext` er 0. Hvis tilgangsområdet avvises, kan du få `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Hvis eierkonteksten avvises, kan du få `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Bindingene kaller metoden gjennom `WasmBindingUtils.CheckAccess`. Bindingen fanger unntaket og sender det videre til gjesten med `WasmBindingUtils.RaiseException`, så du kan håndtere det med `try`/`catch`. Verten logger hvert videresendte unntak som en feil.

## Eksempler

### Transform.position

I `TransformLinks` bruker lesemetoden og setteren hver sin maske for tilgangsområde.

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

Du kan lese posisjonen til alle transformene du får et håndtak til, med unntak av prefab-ressurser. Du kan bare flytte transformer i ditt eget innhold.

### Prop.Destroy

`PropBindings` krever eierkonteksten `Self` og godtar alle tilgangsområder. Verdensskript (eierkontekst `Any`) kan gjøre kallet. Et rekvisittskript kan bare gjøre det på klienten til spilleren som satte ut rekvisitten.

### LocalPlayer.Respawn

`LocalPlayerBindings` sjekker `(Any, Any, Any)`. Funksjonen finnes i begge lenkerne, så både verdensskript og rekvisittskript kan gjenopplive den lokale spilleren.

## Tommelfingerregler

Tabellen gjelder for de fleste genererte bindingene. Enkeltbindinger kan ha andre regler.

| Type kall | Eierkontekst | Tilgangsområde |
| --- | --- | --- |
| Lesemetoder på en instans | `Any` | `Self` eller `ExternalContent` |
| Settere og metoder som endrer en instans | `Any` | `Self` |
| Parametere som er innpakkede objekter | `Any` | Sjekkes vanligvis mot samme maske som målobjektet |
| Statiske hjelpemetoder på verdityper (`Vector3`, `Mathf`, `Quaternion`) | Ingen | Ingen, de kjører i gjesten |
| Lesemetoder i CVR (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Som regel ingen sjekk | Som regel ingen sjekk |
| Metoder som endrer tilstand i CVR (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, `Self` for `Prop.Destroy` | `Any` eller målobjektets tilgangsområde |

Du kan lese fritt, mens skriving er begrenset til ditt eget innhold. Når et kall feiler, kan du se på hva som skjer for å finne sjekken som stoppet det.

| Symptom | Årsak og løsning |
| --- | --- |
| "requires Self scope" | Kallet brukte et objekt utenfor innholdsrota di. Bruk et underobjekt av ditt eget rotobjekt. |
| "requires Self owner context" | Kallet fungerer bare på klienten som eier innholdet. Sjekk `WasmUtils.GetOwnerContext()` først. |
| Ingenting skjer, og du får ikke noe unntak | Funksjonen finnes bare for verdener, og skriptet kjører i en rekvisitt eller avatar. |

## Kilde

| Type | Rolle |
| --- | --- |
| `CVRScriptContext` | Finner objektkonteksten og eierkonteksten fra komponenten på rotobjektet. |
| `WasmAccessManager` | Håndtakstabellen, `GetWrappedObjectScope` og `CheckAccess`. |
| `WasmBindingUtils` | Innpakning for `CheckAccess`, `RaiseException` og navn for tilgangsområder og eierkontekster. |
| `WasmAccessDeniedException` | Unntakstypen. |
| `WasmScripting.CVRScriptContext` | CCK-kopien, med reserveverdiene `Self` / `Any` som bare brukes i editoren. |

## Se også

[Verdenstillatelser](world-permissions.md) beskriver funksjonene som også krever godkjenning fra brukeren. [Arkitektur](architecture.md) forklarer oppdelingen i to lenkere, og [Vertsfunksjoner i CVR](api/cvr-bindings.md) lister maskene for hver funksjon.
