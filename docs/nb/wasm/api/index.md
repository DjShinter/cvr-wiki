---
title: API-referanse
description: Oversikt over hvilke kall WASM-skript i CVR kan gjøre, hvordan importene navngis, og hvilke ekstra bindinger verdensskript har sammenlignet med propskript og avatarskript.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "6a68d70e660f"
---

C#-skript kan kalle medlemmer av Unity-typer og et lite utvalg CVR-typer (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, ...). Kompilatoren oversetter hvert kall til en WASM-import som spillet slår opp i én av to lenkere. Verdensskript bruker verdenslenkeren, mens propskript og avatarskript bruker proplenkeren. Verdenslenkeren har alle bindingene i proplenkeren og gir i tillegg tilgang til objektoppretting, global tilstand for gjengivelse og fysikk, GPU-beregninger, `Input` og API-ene World, WorldSettings, WorldPermissions og FileStorage.

Referansen gjelder CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) brukt med spillbuilden public-scripting fra 2026-12-08 (build-ID 27217775), den stabile utgaven 2026.4.0 med skriptstøtte.

## Referansesider [#pages-in-this-section]

| Side | Innhold |
| --- | --- |
| [Bindingsoversikt for WASM](bindings-surface.mdx) | Alle Unity-typer med binding, ordnet etter navnerom, med oversikt over hvilke som er tilgjengelige i verdener og propper |
| [Vertsfunksjoner i CVR](cvr-bindings.md) | Alle importene i `CVR`-modulen, ordnet etter API, med tilhørende tilgangskontroller |
| [LocalPlayer.CharacterController](character-controller.md) | Den lokale spillerens bevegelse, tyngdekraft, hopp og teleportering |
| [Oversikt over UnityEngine](unity-surface.md) | Praktisk bruk av de mest relevante Unity-typene |
| [Utilgjengelige API-er](not-exposed.md) | API-er utenfor skriptsandkassen og mulige erstatninger |
| [Attributter i WASM-skript](available-attributes.md) | Attributter med støtte i WASM-verktøykjeden |
| [BufferReader og BufferWriter](buffer-reader-writer.md) | Hjelpeklasser for å pakke data som byte til nettverksmeldinger og datablokker i filer |
| [Inndata i CVR](cvr-input.md) | Lesing og overstyring av den lokale spillerens inndata med `CVR.CVRInput` |
| [CVR-kameraer](cvr-camera.md) | Status for stubbene til `CVR.CVRCamera` i denne spillbuilden |
| [Verdensinnstillinger](world-settings.md) | Lokal synlighet for propper og spillere gjennom `CVR.WorldSettings` |

## Kall fra C# til spillet [#how-a-call-reaches-the-game]

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Når du kompilerer skriptet, bruker kompilatoren mellomlagene i CCKs WASM-modul til å gjøre hvert Unity- eller CVR-medlem om til en WASM-import, for eksempel i modulen `UnityEngine` med navnet `Transform_set_position_1`. På spillsiden tar en vertsdelegat i verdenslenkeren eller proplenkeren imot kallet. Delegaten kjører `WasmAccessManager.CheckAccess` med eiermaske, maske for tilgangsområde og målobjektets tilgangsområde før den kaller selve Unity- eller CVR-medlemmet.

Gjestens mellomlag følger med WASM-modulen som CCK laster ned under bygging. På vertssiden får hver type en generert klasse etter mønsteret `WasmScripting.Bindings.<Namespace>.<Type>Links` (for eksempel `WasmScripting.Bindings.UnityEngine.TransformLinks`) i `Assembly-CSharp.dll`, og både CCK og spillet har en kopi. Noen håndskrevne Unity-bindinger ligger i `WasmScripting.Bindings.Manual`, mens CVR-API-ene ligger i bindingsklasser som `WasmScripting.PlayerBindings`.

## Navngiving av importer [#import-naming]

WASM-modulen for en import har navn etter C#-navnerommet til typen bindingen gjelder, som `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation` eller `TMPro`. For CVR-API-ene heter modulen `CVR`. Selve importnavnet følger mønsteret i tabellen.

| Mønster | Eksempel | Betydning |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Metode der `<n>` angir nummeret på den overlastede varianten |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Lesemetode som henter verdien til en egenskap |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Setter som gir en egenskap en ny verdi |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Konstruktør |

For nestede typer skiller en understrek typenavnene, som i `ParticleSystem_MainModule`. Mellomlagene setter sammen importnavnene, så du ser dem bare i byggeloggen, i meldinger om WASM-avbrudd eller i [bindingsdataene](bindings-surface.mdx).

## Verdenslenkeren og proplenkeren [#world-linker-versus-prop-linker]

Ved oppstart oppretter `WasmManager` to `Linker`-objekter med felles `Engine`. `BindingManager.BindWorld` registrerer bindingene i verdenslenkeren, mens `BindingManager.BindProp` registrerer dem i proplenkeren. Når spillet laster innhold, bruker `WasmScriptingBridge` `WasmManager.WorldLinker` til å instansiere verdensmodulen og `WasmManager.PropLinker` til å instansiere hver modul for en avatar eller prop.

| Bindingsgruppe | Verdensskript | Propskript | Avatarskript |
| --- | --- | --- | --- |
| Genererte Unity-bindinger (de fleste typene) | Ja | Ja, med tilgangskontroll | Kaster unntak (se forklaringen nedenfor) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, konstruktørene for `RenderParams` og alle kall til `Graphics` unntatt varianten av `DrawMeshInstanced` med tolv argumenter | Ja | Bare stubber | Bare stubber |
| Medlemmer som bare er tilgjengelige i verdener, på typer som ellers er felles (objektkonstruktører, settere for global tilstand og direkte gjengivelse) | Ja | Bare stubber | Bare stubber |
| `Object.Instantiate`, `GameObject.AddComponent` (håndskrevne bindinger) | Ja | Bare stubber | Bare stubber |
| Kompatibilitetsimporter for Unity 2022 (`Rigidbody.velocity`, `drag`, `PhysicMaterial`, `Object.GetInstanceID` og flere, se [Kompatibilitetsimporter](unity-surface.md#compatibility-imports)) | Ja | Ja, med tilgangskontroll | Kaster unntak |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (håndskrevne bindinger uten tilgangskontroll) | Ja | Ja | Ja |
| `Object.Destroy`, `GameObject.GetComponent*` (håndskrevne bindinger) | Ja | Ja, med tilgangskontroll | Kaster unntak |
| `CVR` (Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils) | Ja | Ja | Ja (se forklaringen nedenfor) |
| `CVR` (World, WorldSettings, WorldPermissions, FileStorage) | Ja (alle medlemmer av `World` kaster `NotImplementedException`) | Bare stubber | Bare stubber |

På Unity-typer som begge lenkerne støtter, er medlemmer som oppretter objekter eller endrer global tilstand, forbeholdt verdener. Gruppen omfatter for eksempel `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()` (alle overlastede varianter unntatt én), `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, alle setterne i `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, setterne for skyggeinnstillingene i `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` og metodene for kommandobuffere. [Bindingsoversikten](bindings-surface.mdx) viser hvilke medlemmer dette gjelder for hver type.

Spillet kan fortsatt laste en modul for en prop eller avatar selv om modulen importerer en funksjon som bare finnes i verdenslenkeren. Før spillet instansierer modulen, kobler `WasmVM.FillNonLinkedWithEmptyStubs` hver import lenkeren mangler, til en tom stub som nullstiller resultatet. Kallet har ingen virkning utover at det returnerer `0`, `false`, en nullstilt struktur eller en tom streng uten å kaste unntak. Ved kall som skal returnere et objekt, pakker modulen håndtaket `0` inn som et objekt som passerer nullsjekken, siden bare `-1` betyr null. En vellykket nullsjekk betyr derfor ikke at kallet ga deg objektet du ba om.

I denne spillbuilden gjenkjenner `CVRScriptContext` bare rotobjekter av typen `CVRSpawnable`, som får objektkonteksten Prop, og `CVRWorld`, som får World. Rotobjektet til en avatar får derfor `None` som både objektkontekst og eierkontekst. `CheckAccess` krever at eiermasken overlapper med skriptets eierkontekst. Siden `None` ikke overlapper med noen maske, kaster alle bindinger med tilgangskontroll `WasmAccessDeniedException` i avatarskript, også når tilgangskontrollen godtar alle målobjekter. Det gjelder alle Unity-medlemmer med unntak av `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` og `Object.ToString`. Det gjelder dessuten alle CVR-medlemmer som endrer tilstand. Medlemmer uten tilgangskontroll fungerer fortsatt. Det omfatter lesemetodene i `Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` og `LocalPlayer.CharacterController`, i tillegg til `Networking.SendMessage`, de øvrige kallene i `Networking` og `WasmUtils.GetOwnerContext`. [Typereferansen](types/) markerer hvert av de omtrent 137 medlemmene med binding som fungerer i avatarskript. Regneoperasjoner med `Vector3`, `Quaternion` og `Mathf` er eksempler på kode som kjører direkte i modulen uten vertskall og dermed fungerer i alle innholdstyper.

## Tilgangskontroll [#access-checks]

De tre argumentene til `CheckAccess` angir hvilken eiermaske og maske for tilgangsområde kallet krever, og hvilket tilgangsområde målobjektet har. Objektkonteksten avgjør hvilken lenker skriptet bruker, så den trenger ikke å inngå i denne kontrollen.

| Kontrollgrunnlag | Verdier | Grunnlag for verdien |
| --- | --- | --- |
| Eier | `Self`, `Other`, `Any` | For en prop er verdien `Self` på klienten til spilleren som satte den ut, og `Other` på andre klienter. For verdener er den `Any`, mens avatarer får `None`. |
| Tilgangsområde | `Self`, `ExternalContent`, `GameInternal`, `Any` | Hvert håndtak har sitt eget tilgangsområde. Verdien er `Self` for eget innhold, `ExternalContent` for annet innhold og `None` for prefab-ressurser. |

Lesemetodene i Unity krever vanligvis tilgangsområdet `Self | ExternalContent`, mens setterne som regel krever `Self`. Dermed kan et skript lese andres innhold, men bare endre sitt eget. Statiske medlemmer og medlemmer av verdityper har som regel ikke noe målobjekt, så tilgangskontrollen vurderer bare eierkonteksten. Den godtar da kall fra alle verdensskript og propskript, men kaster unntak i avatarskript. Typesidene merker slike medlemmer med «alle mål». Se [tillatelser](../permissions.md).

## Tabellkolonner og signaturer [#reading-the-tables]

| Kolonne | Betydning |
| --- | --- |
| Import | Importnavnet i `CVR`-modulen uten modulprefiks. |
| Eier / tilgangsområde | Maskene bindingen sender til `CheckAccess`. Verdien `none` angir at bindingen ikke kaller `CheckAccess`. |

Signaturene bruker WASM-typer. Typen `i32` har 32 biter og brukes også til pekere til gjesteminnet og lengder. Objekthåndtak bruker `i64`, som har 64 biter, mens `f32` og `f64` er flyttallstyper.

## Håndtak og minne [#handles-and-memory]

Vert og gjest utveksler referanser til vertsobjekter som 64-biters håndtak. De 32 nederste bitene angir plassen i tabellen, mens de 32 øverste angir versjonsnummeret. Tabellen som kobler håndtakene til objektene, ligger i `WasmAccessManager`.

Et håndtak er ingen peker, så unngå å gjøre regneoperasjoner med det eller å lagre det for senere bruk. Når plassen i tabellen frigjøres, endres versjonsnummeret. Hvis du bruker det gamle håndtaket, kaster kjøremiljøet `WasmInvalidHandleException` («Handle ... is stale»). Verdien `-1` angir nullhåndtaket.

Når et resultat har variabel lengde, som en streng eller en tabell, kaller verten gjesteeksporten `scripting_alloc(size)` og skriver resultatet til bufferen den får tilbake. Verten returnerer deretter en peker og en lengde. Hvis verten kaster et unntak, formidler den det til gjesten gjennom `scripting_raise_exception`, slik at du kan fange det med `try`/`catch` i C#.

## Kilde [#source]

| Type | Relevante medlemmer |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Velger lenker etter innholdstype. |
| `CVRScriptContext` | Fastsetter objektkontekst og eierkontekst. |
| `WasmAccessManager` | Håndterer håndtak, fastsetter tilgangsområde og tilbyr `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` og `RegisterProp`. |
| `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Kompatibilitetsimporter for Unity 2022, som spillet registrerer i begge lenkerne. |

## Se også [#related]

Se også [arkitektur](../architecture.md), [tillatelser](../permissions.md) og [grenser](../limits.md).
