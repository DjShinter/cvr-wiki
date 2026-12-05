---
title: Tilladelser og adgangskontrol
description: Sådan begrænser CVR et WASM-scripts adgang gennem verdenslinkeren eller proplinkeren, ejerkonteksten, adgangsområdet og adgangskontrollen i hver binding.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

To lag afgør, hvad et WASM-script har adgang til. Først bestemmer indholdstypen, hvilken linker scriptet bruger. API'er, der er forbeholdt verdener, findes derfor slet ikke til props og avatarer. Derefter sammenholder `WasmAccessManager.CheckAccess` scriptets ejerkontekst og målobjektets adgangsområde med de masker, der er hardkodet i den enkelte binding. Hvis en maske ikke matcher, kastes `WasmAccessDeniedException`.

## Første lag (linkeren)

Siden CCK 4.0.2 Preview.3 har der ikke været kontrol af objektkonteksten under kørsel. Verdener instansieres med verdenslinkeren, mens props og avatarer instansieres med proplinkeren (se [Arkitektur](architecture.md#two-linkers-world-and-prop)). Funktioner som `Object.Instantiate`, `FileStorage.WriteFile` eller `RenderSettings.fog = ...` er forbeholdt verdener og findes derfor ikke i proplinkeren. Ved indlæsning udfyldes importen med en tom stub. Derfor får du en standardværdi uden en undtagelse, hvis du foretager kaldet fra en prop eller avatar. Det kan være svært at gennemskue første gang.

| Indhold | Linker | Har adgang til API'er, der er forbeholdt verdener |
| --- | --- | --- |
| Verden | Verdenslinker | Ja |
| Prop | Proplinker | Nej |
| Avatar | Proplinker | Nej |

Brug præprocessorsymbolerne `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` og `CVR_SCRIPTING_CONTEXT_AVATAR` til at vælge, hvilken kode der skal med i kompileringen (se [Sådan skriver du scripts](authoring.md#compile-defines)).

## Andet lag (scriptets kontekst)

`CVRScriptContext` klassificerer VM'en ud fra rodobjektets `ICleanableContent`-komponent.

| Rodobjektets komponent | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable`, som den lokale spiller har spawnet | `Prop` | `Self` |
| `CVRSpawnable`, som en anden spiller har spawnet | `Prop` | `Other` |
| Alt andet, herunder `CVRAvatar` | `None` | `None` |

Enumtyperne er `CVRScriptObjectContext` og de beslægtede typer. CCK har sine egne kopier, herunder `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar` er ikke længere en værdi i `CVRScriptObjectContext`. Objektkonteksten bestemmer stadig beregningsbudgettet (se [Grænser](limits.md#compute-budget)).

:::caution[Avatar scripts in this build]
En avatars rodobjekt får ejerkonteksten `None`. Ingen ejermaske matcher `None`, heller ikke `Any`. Derfor fejler alle bindinger, der kalder `CheckAccess`, når de bruges fra avatarscripts i klientbuildet public-scripting 2026-11-28 (build 27001621). Avatarscripts kan stadig kalde bindinger, der springer kontrollen over, herunder de fleste CVR-læsemetoder, f.eks. `Player.GetAllPlayers` og `Avatar.GetWearer`, samt netværkskaldene. Genererede Unity-bindinger, selv almindelige læsekald som `Transform.position`, kaster `WasmAccessDeniedException`. Testtilstanden i CCK-editoren bruger altid `Self` / `Any`. Du ser derfor først fejlen, når du tester i klienten.
:::

## Målobjektets adgangsområde

Når værten pakker et objekt ind som en reference, registrerer `WasmAccessManager.GetWrappedObjectScope` adgangsområdet efter den første regel, der passer.

1. Objektet er en del af et prefab-asset og får `None`. Ingen maske accepterer det.
2. Objektet er internt i CVR (`ContentTools.IsInternalObject`) og får `ExternalContent`.
3. VM'en tilhører en prop, og objektet ligger under proppens rodobjekt. Det får `Self`.
4. VM'en tilhører en verden, og objektet ligger i verdensscenen (uden for `DontDestroyOnLoad`). Det får `Self`.
5. Alle andre objekter, f.eks. andre spillere, avatarer og props, får `ExternalContent`.

Referencerne til scriptkomponenterne, som sendes til dit script, får altid `Self`. `GameInternal` findes i enumtypen og optræder i fejlmeddelelser, men ingen kode i dette build tildeler den værdi.

Fra dit script kan du bruge `WasmUtils.GetScopeContext(obj)` til at se et objekts adgangsområde og `WasmUtils.GetOwnerContext()` til at se scriptets egen ejerkontekst.

## CheckAccess

Kontrollen ligger i `WasmScripting.WasmAccessManager`.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

Først kontrollerer metoden adgangsområdet og kaster en undtagelse, hvis `scopeContextMask & targetScopeContext` er nul. Derefter kontrollerer den ejeren og kaster en undtagelse, hvis `ownerContextMask & OwnerContext` er nul. Hvis kontrollen af adgangsområdet fejler, kan du f.eks. få beskeden `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Hvis ejerkontrollen fejler, kan du få beskeden `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Bindingerne kalder metoden gennem `WasmBindingUtils.CheckAccess`. Bindingen fanger undtagelsen og videresender den til gæsten med `WasmBindingUtils.RaiseException`, så du kan fange den med `try`/`catch`. Værten logger også alle videresendte undtagelser som fejl.

## Eksempler

### Transform.position

I `TransformLinks` bruger læsemetoden og skrivemetoden forskellige masker for adgangsområde.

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

Du kan læse positionen på alle transformer, du kan få en reference til, bortset fra transformer i prefab-assets. Du kan kun flytte transformer i dit eget indhold.

### Prop.Destroy

`PropBindings` kræver ejerkonteksten `Self` og accepterer alle adgangsområder. Verdensscripts (ejerkontekst `Any`) kan kalde funktionen. Det kan et prop-script også på den klient, der spawnede proppen. Kaldet fejler på andre klienter, hvor samme prop kører.

### LocalPlayer.Respawn

`LocalPlayerBindings` kontrollerer `(Any, Any, Any)`, og funktionen findes i begge linkere. Både verdensscripts og prop-scripts kan derfor respawne den lokale spiller.

## Tommelfingerregler

Tabellen gælder for de fleste genererede bindinger. Enkelte bindinger kan afvige.

| Kaldtype | Ejer | Adgangsområde |
| --- | --- | --- |
| Læsemetoder på instanser | `Any` | `Self` eller `ExternalContent` |
| Skrivemetoder og andre metoder, der ændrer instansen | `Any` | `Self` |
| Parametre med objekter, der er pakket ind som referencer | `Any` | Kontrolleres normalt mod samme maske som målobjektet |
| Statiske hjælpefunktioner på værdityper (`Vector3`, `Mathf`, `Quaternion`) | Ingen kontrol | Ingen kontrol. De kører i gæsten |
| CVR-læsemetoder (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Som regel ingen kontrol | Som regel ingen kontrol |
| CVR-metoder, der ændrer værdier (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, dog `Self` for `Prop.Destroy` | `Any` eller målobjektets adgangsområde |

Som tommelfingerregel kan du læse frit, men kun skrive i dit eget indhold. Når et kald fejler, kan du se på symptomet, hvilken kontrol der standsede det.

| Symptom | Årsag og løsning |
| --- | --- |
| "requires Self scope" | Du tilgik et objekt uden for indholdets rodobjekt. Brug i stedet en reference til et underobjekt under dit eget rodobjekt. |
| "requires Self owner context" | Kaldet virker kun på den klient, der ejer indholdet. Kontrollér først `WasmUtils.GetOwnerContext()`. |
| Ingen undtagelse, men der sker ingenting | Funktionen er forbeholdt verdener, og scriptet kører i en prop eller avatar. |

## Kilde

| Type | Rolle |
| --- | --- |
| `CVRScriptContext` | Objekt- og ejerkontekst fra rodobjektets komponent. |
| `WasmAccessManager` | Referencetabel, `GetWrappedObjectScope` og `CheckAccess`. |
| `WasmBindingUtils` | Wrapper til `CheckAccess`, `RaiseException` og navne på adgangsområder og ejerkontekster. |
| `WasmAccessDeniedException` | Undtagelsestypen. |
| `WasmScripting.CVRScriptContext` | CCK-kopien, herunder reserveværdierne `Self` / `Any`, som kun bruges i editoren. |

## Se også

[Verdenstilladelser](world-permissions.md) beskriver funktionerne, der ud over disse kontroller kræver spillerens tilladelse. [Arkitektur](architecture.md) forklarer opdelingen mellem linkerne. [CVR-værtsfunktioner](api/cvr-bindings.md) viser maskerne for hver funktion.
