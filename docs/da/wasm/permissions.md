---
title: Tilladelser og adgangskontrol
description: Adgangskontrol for WASM-scripts i CVR, fra valget af linker til den enkelte bindings kontrol af ejerkontekst og adgangsområde.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "12ac8b74d05c"
---

CVR afgrænser et WASM-scripts adgang i to lag. Indholdstypen afgør først, hvilken linker scriptet bruger, så de API'er, der er forbeholdt verdener, slet ikke er tilgængelige for props og avatarer. I det næste lag sammenholder `WasmAccessManager.CheckAccess` scriptets ejerkontekst og målobjektets adgangsområde med de masker, som er fastlagt i den enkelte bindings kode. Metoden kaster `WasmAccessDeniedException`, hvis en af værdierne falder uden for den tilhørende maske.

## Valg af linker (første lag) [#layer-1-the-linker]

Fra CCK 4.0.2 Preview.3 foregår der ikke længere en kontrol af objektkonteksten under kørsel. CVR instansierer verdener med verdenslinkeren og bruger proplinkeren til props og avatarer (se [Arkitektur](architecture.md#two-linkers-world-and-prop)). Proplinkeren definerer derfor ingen af de funktioner, der er forbeholdt verdener, f.eks. `Object.Instantiate`, `FileStorage.WriteFile` og `RenderSettings.fog = ...`. Når scriptet indlæses, får importen en tom stub, så kaldet fra en prop eller avatar returnerer en standardværdi uden at kaste en undtagelse. Det kan gøre årsagen svær at finde første gang.

| Indholdstype | Linker | Adgang til API'er forbeholdt verdener |
| --- | --- | --- |
| Verden | Verdenslinker | Ja |
| Prop | Proplinker | Nej |
| Avatar | Proplinker | Nej |

Brug præprocessorsymbolerne `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` og `CVR_SCRIPTING_CONTEXT_AVATAR` til at kompilere forskellige dele af koden alt efter indholdstypen (se [Udvikling af et WASM-script](authoring.md#compile-defines)).

## Scriptets kontekst (andet lag) [#layer-2-the-script-context]

`CVRScriptContext` bruger rodobjektets `ICleanableContent`-komponent til at fastlægge VM'ens objekt- og ejerkontekst.

| Komponent på rodobjektet | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable`, som den lokale spiller har spawnet | `Prop` | `Self` |
| `CVRSpawnable`, som en anden spiller har spawnet | `Prop` | `Other` |
| Andre tilfælde, inklusive `CVRAvatar` | `None` | `None` |

Konteksterne er defineret i enumtypen `CVRScriptObjectContext` og de beslægtede enumtyper, som også findes i CCK, f.eks. som `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar` indgår ikke længere som værdi i `CVRScriptObjectContext`, men det er stadig objektkonteksten, der afgør scriptets beregningsbudget (se [Grænser](limits.md#compute-budget)).

:::caution[Avatarscripts i dette build]
Avatarens rodobjekt får ejerkonteksten `None`, og ingen ejermaske matcher `None`, heller ikke `Any`. I klientbuildet public-scripting 2026-12-08 (build 27217775) fejler derfor alle kald fra avatarscripts til bindinger, der bruger `CheckAccess`. Avatarscripts kan stadig bruge bindinger uden adgangskontrol, bl.a. de fleste af CVR's læsemetoder som `Player.GetAllPlayers` og `Avatar.GetWearer` samt netværkskaldene. Selv almindelig læsning af en egenskab som `Transform.position` får den genererede Unity-binding til at kaste `WasmAccessDeniedException`. Fordi CCK's testtilstand i editoren altid bruger `Self` / `Any`, viser fejlen sig først, når du tester i selve klienten.
:::

## Målobjektets adgangsområde [#scope-of-a-target-object]

Når værten danner en reference til et objekt, registrerer `WasmAccessManager.GetWrappedObjectScope` objektets adgangsområde ud fra den første regel på listen, der gælder for objektet.

1. Hvis objektet er en del af et prefabasset, får det `None`, som ingen maske accepterer.
2. Hvis objektet er internt i CVR (`ContentTools.IsInternalObject`), får det `ExternalContent`.
3. Hvis VM'en tilhører en prop, og objektet ligger under proppens rodobjekt, får objektet `Self`.
4. Hvis VM'en tilhører en verden, og objektet ligger i verdenens scene (uden for `DontDestroyOnLoad`), får objektet `Self`.
5. Øvrige objekter får `ExternalContent`, herunder andre spillere, avatarer og props.

Når værten sender referencer til scriptkomponenter videre til scriptet, får de altid `Self`. Værdien `GameInternal` er defineret i enumtypen og kan ses i fejlmeddelelser, men i dette build tildeler koden den aldrig.

Scriptet kan slå et objekts adgangsområde op med `WasmUtils.GetScopeContext(obj)` og sin egen ejerkontekst med `WasmUtils.GetOwnerContext()`.

## CheckAccess [#checkaccess]

`WasmScripting.WasmAccessManager` udfører kontrollen med følgende metode.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

Metoden kontrollerer først adgangsområdet, hvor den kaster en undtagelse, hvis `scopeContextMask & targetScopeContext` er nul. Derefter kontrollerer den ejerkonteksten og kaster en undtagelse, hvis `ownerContextMask & OwnerContext` er nul. En fejl i kontrollen af adgangsområdet kan f.eks. lyde `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Ved en fejl i kontrollen af ejerkonteksten kan meddelelsen være `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Bindingen bruger `WasmBindingUtils.CheckAccess` til at kalde metoden. Hvis kontrollen kaster en undtagelse, fanger bindingen den og sender den videre til gæsten med `WasmBindingUtils.RaiseException`, så scriptet kan håndtere den med `try`/`catch`. Værten skriver desuden hver videresendt undtagelse til loggen som en fejl.

## Eksempler [#worked-examples]

### Transform.position [#transformposition]

Læse- og skrivemetoden i `TransformLinks` kontrollerer adgangsområdet mod hver sin maske.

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

Scriptet kan læse positionen for enhver transform, det har en reference til, med undtagelse af transformer i prefabassets. Skriveadgangen rækker kun til transformer i scriptets eget indhold.

### Prop.Destroy [#propdestroy]

`PropBindings` kræver ejerkonteksten `Self`, men accepterer alle adgangsområder. Funktionen kan kaldes fra et verdensscript (ejerkontekst `Any`) og fra et propscript hos spilleren, der spawnede proppen. Hos andre spillere kan kopier af det samme propscript ikke foretage kaldet.

### LocalPlayer.Respawn [#localplayerrespawn]

Da `LocalPlayerBindings` kontrollerer `(Any, Any, Any)`, og funktionen findes i begge linkere, kan både verdensscripts og propscripts respawne den lokale spiller.

## Adgangsregler for bindinger [#rules-of-thumb]

De fleste genererede bindinger følger reglerne i tabellen, men enkelte bindinger kan afvige.

| Type af kald | Ejerkontekst | Adgangsområde |
| --- | --- | --- |
| Læsemetoder på instanser | `Any` | `Self` eller `ExternalContent` |
| Skrivemetoder på instanser og andre metoder, der ændrer instansen | `Any` | `Self` |
| Objekter, der overføres som referencer i parametre | `Any` | Kontrollen bruger normalt samme maske som for målobjektet |
| Statiske hjælpefunktioner på værdityper (`Vector3`, `Mathf`, `Quaternion`) | Ingen kontrol | Ingen kontrol, da funktionerne kører i gæsten |
| CVR's læsemetoder (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Normalt ingen kontrol | Normalt ingen kontrol |
| CVR-metoder, der ændrer tilstand (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, med `Self` for `Prop.Destroy` | `Any` eller målobjektets adgangsområde |

Som hovedregel har scriptet fri læseadgang, mens skriveadgangen er begrænset til scriptets eget indhold. Hvis et kald fejler, viser symptomet, hvilken kontrol der standsede det.

| Symptom | Årsag og løsning |
| --- | --- |
| "requires Self scope" | Scriptet forsøgte at tilgå et objekt uden for sit eget indholds rodobjekt. Brug en reference til et af rodobjektets underobjekter. |
| "requires Self owner context" | Kun klienten hos indholdets ejer kan foretage kaldet. Kontrollér først `WasmUtils.GetOwnerContext()`. |
| Kaldet har ingen virkning og kaster ingen undtagelse | Scriptet kører i en prop eller avatar og kalder en funktion, der er forbeholdt verdener. |

## Kilde [#source]

| Type | Rolle |
| --- | --- |
| `CVRScriptContext` | Fastlægger objekt- og ejerkonteksten ud fra rodobjektets komponent. |
| `WasmAccessManager` | Indeholder referencetabellen, `GetWrappedObjectScope` og `CheckAccess`. |
| `WasmBindingUtils` | Indeholder wrapperen til `CheckAccess` samt `RaiseException` og navnene på adgangsområder og ejerkontekster. |
| `WasmAccessDeniedException` | Den type undtagelse, adgangskontrollen kaster ved afslag. |
| `WasmScripting.CVRScriptContext` | Kopien i CCK, som også rummer de editorspecifikke reserveværdier `Self` / `Any`. |

## Relaterede sider [#related]

[Verdenstilladelser](world-permissions.md) beskriver de funktioner, der både er omfattet af adgangskontrollen og kræver spillerens tilladelse. Opdelingen mellem linkerne er beskrevet i [Arkitektur](architecture.md), mens [CVR-værtsfunktioner](api/cvr-bindings.md) viser de masker, der gælder for hver funktion.
