---
title: API-referanse
description: Hva et WASM-skript i CVR kan kalle, hvordan importene får navn, og hvilke bindinger som er tilgjengelige i verdensskript, rekvisittskript og avatarskript.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a2f8c283798a"
---

Fra C#-skriptet ditt kan du bruke Unity-typer og et lite utvalg CVR-typer (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, ...). Kompilatoren gjør hvert kall om til en WASM-import, og spillet slår opp importen i verdenslenkeren for verdensskript eller i rekvisittlenkeren for rekvisitter og avatarer. Verdenslenkeren har alle bindingene i rekvisittlenkeren og støtter i tillegg objektoppretting, global tilstand for gjengivelse og fysikk, GPU-beregninger, `Input` og API-ene World, WorldSettings, WorldPermissions og FileStorage.

Denne delen gjelder CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) i kombinasjon med spillbygget public-scripting 2026-11-28 (bygg 27001621).

## Sider i denne delen

| Side | Innhold |
| --- | --- |
| [Bindingsoversikt](bindings-surface.mdx) | Alle bundne Unity-typer etter navnerom, med tilgjengelighet i verdener og rekvisitter |
| [Vertsfunksjoner i CVR](cvr-bindings.md) | Alle importene i `CVR`-modulen, gruppert etter API, med tilgangskontroller |
| [LocalPlayer.CharacterController](character-controller.md) | Bevegelse, tyngdekraft, hopping og teleportering for den lokale spilleren |
| [Oversikt over UnityEngine](unity-surface.md) | Praktisk veiledning til Unity-typene du kommer til å bruke |
| [API-er som ikke er tilgjengelige](not-exposed.md) | Hva sandkassen utelater, og hva du kan bruke i stedet |
| [Tilgjengelige attributter](available-attributes.md) | Attributtene som WASM-verktøykjeden støtter |
| [BufferReader og BufferWriter](buffer-reader-writer.md) | Hjelpeklasser for å pakke binærdata til nettverksmeldinger og filer |
| [Inndata i CVR](cvr-input.md) | Les og overstyr den lokale spillerens inndata med `CVR.CVRInput` |
| [CVR-kameraer](cvr-camera.md) | Stubbene for `CVR.CVRCamera` og statusen deres i dette bygget |
| [Verdensinnstillinger](world-settings.md) | Lokal synlighet for rekvisitter og spillere med `CVR.WorldSettings` |

## Slik når et kall fram til spillet

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Du kompilerer mot mellomlagene i CCKs WASM-modul. De gjør hvert Unity- eller CVR-medlem om til en WASM-import, for eksempel med modulen `UnityEngine` og navnet `Transform_set_position_1`. I spillet håndterer en vertsdelegat i verdenslenkeren eller rekvisittlenkeren importen. Delegaten kjører `WasmAccessManager.CheckAccess` (eier, tilgangsområde og målets tilgangsområde) og utfører så selve Unity- eller CVR-kallet.

Mellomlagene på gjestesiden følger med WASM-modulen som CCK laster ned når du bygger. På vertssiden genereres det en `WasmScripting.Bindings.<Namespace>.<Type>Links`-klasse per type (for eksempel `WasmScripting.Bindings.UnityEngine.TransformLinks`) i `Assembly-CSharp.dll`. Både CCK og spillet har hver sin kopi. Noen Unity-bindinger er skrevet for hånd i `WasmScripting.Bindings.Manual`, og CVR-API-ene ligger i bindingsklasser som `WasmScripting.PlayerBindings`.

## Navn på importer

Hver import ligger i en WASM-modul som har navn etter C#-navnerommet til den bundne typen. Modulene heter `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro` og `CVR` for CVR-API-ene. Importnavnene følger mønstrene i tabellen.

| Mønster | Eksempel | Betydning |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Metode, der `<n>` nummererer overlastingene |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Lesemetode for en egenskap |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Setter for en egenskap |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Konstruktør |

Nestede typer bruker understrek (`ParticleSystem_MainModule`). Mellomlagene skriver navnene for deg, så du ser dem bare når du leser en byggelogg, en WASM-feilmelding eller [bindingsdataene](bindings-surface.mdx).

## Verdenslenkeren og rekvisittlenkeren

Ved oppstart oppretter `WasmManager` to `Linker`-objekter som deler én `Engine`. `BindingManager.BindWorld` fyller verdenslenkeren, og `BindingManager.BindProp` fyller rekvisittlenkeren. Når innholdet lastes, instansierer `WasmScriptingBridge` verdensmodulen med `WasmManager.WorldLinker` og hver avatar- og rekvisittmodul med `WasmManager.PropLinker`.

| Gruppe av bindinger | Verdensskript | Rekvisittskript | Avatarskript |
| --- | --- | --- | --- |
| Genererte Unity-bindinger (de fleste typer) | Ja | Ja, hvis tilgangskontrollen tillater det | Kaster unntak (se merknaden nedenfor) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, konstruktørene for `RenderParams` og alle kall til `Graphics` | Ja | Nei (stubber) | Nei (stubber) |
| Medlemmer av delte typer som bare er tilgjengelige i verdener (objektkonstruktører, globale settere, direkte gjengivelse) | Ja | Nei (stubber) | Nei (stubber) |
| `Object.Instantiate`, `GameObject.AddComponent` (håndskrevet) | Ja | Nei (stubber) | Nei (stubber) |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (håndskrevet, uten tilgangskontroll) | Ja | Ja | Ja |
| `Object.Destroy`, `GameObject.GetComponent*` (håndskrevet) | Ja | Ja, hvis tilgangskontrollen tillater det | Kaster unntak |
| `CVR`: Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils | Ja | Ja | Ja (se merknaden nedenfor) |
| `CVR`: World, WorldSettings, WorldPermissions, FileStorage | Ja (alle medlemmer av `World` kaster `NotImplementedException`) | Nei (stubber) | Nei (stubber) |

Medlemmene av delte typer som bare er tilgjengelige i verdener, er Unity-medlemmer som oppretter objekter eller endrer global tilstand. Eksempler er `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()`, `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, alle settere i `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, settermetodene for skygger i `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` og metodene for kommandobuffere. I [bindingsoversikten](bindings-surface.mdx) finner du dem under hver type.

En rekvisitt- eller avatarmodul kan fortsatt lastes når den importerer en funksjon som bare er tilgjengelig i verdener. Før instansiering erstatter `WasmVM.FillNonLinkedWithEmptyStubs` hver import som mangler en binding, med en stub som nullstiller resultatet. Kallet gjør ingenting og returnerer `0`, `false`, en nullstilt struktur eller en tom streng, uten å kaste unntak. Vær særlig oppmerksom på kall som returnerer et objekt. De får håndtaket `0`, som modulen pakker inn som et objekt som ikke er null (bare `-1` betyr null). Objektet passerer dermed nullsjekken, selv om det er et annet objekt enn det du ba om.

I dette spillbygget gjenkjenner `CVRScriptContext` bare rotobjekter av typene `CVRSpawnable` (Prop) og `CVRWorld` (World). For en avatar blir både objektkonteksten og eierkonteksten derfor `None`. `CheckAccess` krever at eiermasken overlapper med skriptets eierkontekst, og `None` overlapper ikke med noen maske. I et avatarskript vil derfor alle bindinger med tilgangskontroll kaste `WasmAccessDeniedException`, også når de godtar alle målobjekter. Dette gjelder alle Unity-medlemmer bortsett fra `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` og `Object.ToString`, og alle CVR-medlemmer som endrer tilstand. Medlemmer uten tilgangskontroll fungerer fortsatt. Det gjelder lesemetodene i `Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` og `LocalPlayer.CharacterController`, samt `Networking.SendMessage`, de andre kallene i `Networking` og `WasmUtils.GetOwnerContext`. Omtrent 137 bundne medlemmer fungerer i avatarskript. De er merket i [typereferansen](types/). Kode uten vertskall, som regneoperasjoner med `Vector3`, `Quaternion` og `Mathf`, kjører inne i modulen og fungerer for alle innholdstyper.

## Tilgangskontroller

`CheckAccess` tar tre argumenter som angir påkrevd eiermaske, påkrevd maske for tilgangsområde og målobjektets tilgangsområde. Valget av lenker tar allerede hensyn til objektkonteksten, så den inngår ikke i kontrollen.

| Hva som sjekkes | Verdier | Hvor verdien kommer fra |
| --- | --- | --- |
| Eier | `Self`, `Other`, `Any` | Rekvisitter får `Self` på klienten til spilleren som satte dem ut, og `Other` på andre klienter. Verdener får `Any`. Avatarer får `None`. |
| Tilgangsområde | `Self`, `ExternalContent`, `GameInternal`, `Any` | Avgjøres per håndtak. `Self` gjelder eget innhold, `ExternalContent` gjelder annet innhold, og `None` gjelder prefab-ressurser. |

Lesemetoder i Unity krever som regel `Self | ExternalContent`, mens settere som regel krever `Self`. Du kan dermed lese andres innhold og endre ditt eget. Statiske medlemmer og medlemmer av verdityper har vanligvis ikke noe målobjekt. Kontrollen sjekker da bare eierkonteksten, så den slipper gjennom alle verdens- og rekvisittskript og kaster unntak i avatarskript. Typesidene merker slike medlemmer med «alle mål». Se [tillatelser](../permissions.md).

## Slik leser du tabellene

| Kolonne | Betydning |
| --- | --- |
| Import | Navnet i `CVR`-modulen, uten modulprefiks. |
| Eier / tilgangsområde | Maskene som sendes til `CheckAccess`. `none` betyr at bindingen hopper over `CheckAccess`. |

Signaturene bruker WASM-typer. `i32` er en 32-bitsverdi som også brukes for pekere til gjesteminnet og for lengder. `i64` er en 64-bitsverdi som brukes for objekthåndtak, og `f32` og `f64` er flyttall.

## Håndtak og minne

Vertsobjekter passerer grensen mellom vert og gjest som 64-bitshåndtak. Et håndtak har en plassindeks i de 32 laveste bitene og et versjonsnummer i de 32 høyeste. Tabellen som knytter håndtakene til objektene, ligger i `WasmAccessManager`.

Unngå å regne på et håndtak eller lagre det for senere bruk. Håndtaket viser til en plass i tabellen, og versjonen endres når plassen frigjøres. Bruker du det gamle håndtaket, kastes `WasmInvalidHandleException` («Handle ... is stale»). `-1` er nullhåndtaket.

For resultater med variabel lengde, som strenger og tabeller, kaller verten gjesteeksporten `scripting_alloc(size)`, skriver til bufferen den får tilbake, og returnerer en peker og en lengde. Verten sender unntak videre til gjesten via `scripting_raise_exception`, så du kan fange dem med `try`/`catch` i C#.

## Kilde

| Type | Relevante medlemmer |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Valg av lenker for hver innholdstype. |
| `CVRScriptContext` | Bestemmer objekt- og eierkontekst. |
| `WasmAccessManager` | Håndtak, fastsettelse av tilgangsområde og `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` og `RegisterProp`. |

## Se også

Se [arkitektur](../architecture.md), [tillatelser](../permissions.md) og [grenser](../limits.md).
