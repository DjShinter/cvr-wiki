---
title: API-referens
description: Anrop från WASM-skript i CVR, namngivning av importer och skillnader mellan bindningarna för världs-, prop- och avatarskript.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "6a68d70e660f"
---

Ett C#-skript kan anropa Unity-typer och ett fåtal CVR-typer (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, ...), och vid kompileringen blir varje sådant anrop en WASM-import. Spelet slår upp importen i världslänkaren för världsskript och i proplänkaren för prop- och avatarskript. Utöver proplänkarens bindningar ger världslänkaren stöd för att skapa objekt och åtkomst till renderingens och fysikens globala tillstånd, GPU-beräkningar, `Input` och API:erna World, WorldSettings, WorldPermissions och FileStorage.

Referensen gäller CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) tillsammans med spelbuilden public-scripting från 2026-12-08 (build-ID 27217775), den stabila versionen 2026.4.0 med skriptstöd.

## Översikt över API-referensen [#pages-in-this-section]

| Sida | Ämne |
| --- | --- |
| [Bindningsöversikten](bindings-surface.mdx) | Samtliga Unity-typer med bindning, ordnade efter namnrymd, med uppgift om vilka som är tillgängliga i världar och props |
| [CVR:s värdfunktioner](cvr-bindings.md) | Samtliga importer i modulen `CVR` och deras åtkomstkontroller, ordnade efter API |
| [LocalPlayer.CharacterController](character-controller.md) | Rörelse, gravitation, hopp och teleportering för den lokala spelaren |
| [Tillgängliga delar av UnityEngine](unity-surface.md) | Praktisk vägledning för de vanligaste Unity-typerna i skript |
| [API:er som saknas](not-exposed.md) | API:er som inte är tillgängliga i sandlådan och möjliga alternativ |
| [Tillgängliga attribut](available-attributes.md) | Attribut som stöds av WASM-verktygskedjan |
| [BufferReader och BufferWriter](buffer-reader-writer.md) | Hjälpklasser för att packa nätverksmeddelanden och datablock för filer i binärt format |
| [CVR:s insignaler](cvr-input.md) | Avläsning och åsidosättning av den lokala spelarens insignaler med `CVR.CVRInput` |
| [CVR-kameror](cvr-camera.md) | Tillgänglighet och beteende för stubbarna till `CVR.CVRCamera` i den aktuella spelbuilden |
| [Världsinställningar](world-settings.md) | Styrning av vilka props och spelare som syns lokalt med `CVR.WorldSettings` |

## Anropets väg till spelet [#how-a-call-reaches-the-game]

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Vid kompileringen används adaptrarna i CCK:s WASM-modul, som gör varje anrop till en Unity- eller CVR-medlem till en WASM-import. Ett exempel är importen i modulen `UnityEngine` med namnet `Transform_set_position_1`. I spelet hanteras importen av en delegat i världslänkaren eller proplänkaren. Delegaten anropar `WasmAccessManager.CheckAccess` med ägarmasken, åtkomstmasken och målobjektets åtkomstomfång innan den gör själva anropet till Unity eller CVR.

Adaptrarna som används av skripten följer med WASM-modulen som CCK hämtar när innehållet byggs. På värdsidan genereras en bindningsklass per typ enligt mönstret `WasmScripting.Bindings.<Namespace>.<Type>Links` (till exempel `WasmScripting.Bindings.UnityEngine.TransformLinks`). Bindningsklasserna finns i `Assembly-CSharp.dll` hos både CCK och spelet. Några Unity-bindningar är skrivna för hand och finns i `WasmScripting.Bindings.Manual`, medan CVR:s API:er finns i bindningsklasser som `WasmScripting.PlayerBindings`.

## Namngivning av importer [#import-naming]

WASM-modulen för en import får sitt namn från C#-namnrymden för den typ som binds. Modulerna heter `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation` och `TMPro`. CVR:s API:er finns i modulen `CVR`. Själva importens namn följer mönstret i tabellen.

| Mönster | Exempel | Betydelse |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Metod, där `<n>` anger vilken överlagring som avses |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Läsmetod för en egenskap |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Skrivmetod för en egenskap |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Konstruktor |

För nästlade typer skiljs typnamnen åt med understreck (`ParticleSystem_MainModule`). Adaptrarna skriver importnamnen automatiskt, så de blir synliga först vid läsning av en bygglogg, ett felmeddelande från en WASM-trap eller [bindningsinformationen](bindings-surface.mdx).

## Världslänkaren och proplänkaren [#world-linker-versus-prop-linker]

Vid start skapar `WasmManager` två `Linker`-objekt med en gemensam `Engine`. `BindingManager.BindWorld` registrerar bindningarna i världslänkaren och `BindingManager.BindProp` registrerar dem i proplänkaren. När innehållet läses in skapar `WasmScriptingBridge` en instans av världens modul med `WasmManager.WorldLinker` och en instans av varje avatar- eller propmodul med `WasmManager.PropLinker`.

| Bindningsgrupp | Världsskript | Propskript | Avatarskript |
| --- | --- | --- | --- |
| Genererade Unity-bindningar (de flesta typer) | Ja | Ja, om åtkomstkontrollen godkänner anropet | Kastar undantag (se nedan) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, konstruktorerna för `RenderParams` och alla anrop till `Graphics` utom överlagringen av `DrawMeshInstanced` med tolv argument | Ja | Nej (stubbar) | Nej (stubbar) |
| Medlemmar som bara fungerar i världar trots att typen finns i båda länkarna (objektkonstruktorer, skrivmetoder för globalt tillstånd, direkt rendering) | Ja | Nej (stubbar) | Nej (stubbar) |
| `Object.Instantiate`, `GameObject.AddComponent` (handskrivna) | Ja | Nej (stubbar) | Nej (stubbar) |
| Kompatibilitetsimporter för Unity 2022 (`Rigidbody.velocity`, `drag`, `PhysicMaterial`, `Object.GetInstanceID` med flera, se [Kompatibilitetsimporter](unity-surface.md#compatibility-imports)) | Ja | Ja, om åtkomstkontrollen godkänner anropet | Kastar undantag |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (handskrivna, utan åtkomstkontroll) | Ja | Ja | Ja |
| `Object.Destroy`, `GameObject.GetComponent*` (handskrivna) | Ja | Ja, om åtkomstkontrollen godkänner anropet | Kastar undantag |
| `CVR` (Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils) | Ja | Ja | Ja (se nedan) |
| `CVR` (World, WorldSettings, WorldPermissions, FileStorage) | Ja (alla medlemmar i `World` kastar `NotImplementedException`) | Nej (stubbar) | Nej (stubbar) |

Även Unity-typer med bindningar i båda länkarna har medlemmar som bara fungerar i världar, eftersom de skapar objekt eller ändrar globalt tillstånd. Dit hör exempelvis `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()` (alla överlagringar utom en), `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, alla skrivmetoder i `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, skrivmetoderna för skugginställningar i `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` och metoderna för kommandobuffertar. I [Bindningsöversikten](bindings-surface.mdx) är medlemmarna ordnade efter typ.

En modul för en prop eller avatar kan läsas in även om den importerar en funktion som bara fungerar i världar. Innan modulen instansieras kopplar `WasmVM.FillNonLinkedWithEmptyStubs` varje import som saknar definition till en stubb som nollställer returvärdet. Anropet får då ingen effekt och returnerar `0`, `false`, en nollställd struktur eller en tom sträng utan att kasta något undantag. Om anropet ska returnera ett objekt får modulen handtaget `0` och kapslar in det i ett objekt, eftersom endast `-1` betyder null. Resultatet klarar därmed en nullkontroll trots att det begärda objektet aldrig returnerades.

I den här spelbuilden känner `CVRScriptContext` bara igen rotobjekt av typen `CVRSpawnable` (prop) och `CVRWorld` (värld), så en avatars rotobjekt får värdet `None` för både objektkontext och ägarkontext. För att `CheckAccess` ska godkänna anropet måste ägarmasken ha minst en flagga gemensam med skriptets ägarkontext. Värdet `None` matchar ingen flagga, så i avatarskript kastar varje bindning med åtkomstkontroll `WasmAccessDeniedException`, även om kontrollen godtar vilket målobjekt som helst.

Begränsningen gäller alla Unity-medlemmar utom `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` och `Object.ToString`, och den gäller alla metoder som ändrar tillstånd i CVR. Medlemmar utan åtkomstkontroll fungerar fortfarande. Dit hör läsmetoderna i `Player`, `Avatar`, `AvatarPoint`, `Prop` och `Portal`, läsmetoderna i `LocalPlayer.CharacterController`, `Networking.SendMessage` och övriga anrop till `Networking` samt `WasmUtils.GetOwnerContext`. Av de bundna medlemmarna fungerar ungefär 137 i avatarskript, och [Typreferensen](types/) markerar vilka de är. Kod som aldrig anropar värden körs helt i modulen och fungerar för alla innehållstyper. Det gäller till exempel beräkningar med `Vector3`, `Quaternion` och `Mathf`.

## Åtkomstkontroller [#access-checks]

`CheckAccess` tar tre argument, nämligen den ägarmask och den åtkomstmask som krävs samt målobjektets åtkomstomfång. Vilka anrop som är tillgängliga i varje objektkontext avgörs redan av valet av länkare, så objektkontexten prövas inte separat i åtkomstkontrollen.

| Dimension | Värden | Tilldelning |
| --- | --- | --- |
| Ägare | `Self`, `Other`, `Any` | En prop får `Self` på klienten för spelaren som spawnade propen och `Other` på övriga klienter. Världar får `Any` och avatarer `None`. |
| Åtkomstomfång | `Self`, `ExternalContent`, `GameInternal`, `Any` | Varje handtag har ett eget åtkomstomfång. Handtag inom skriptets eget innehåll får `Self`, handtag utanför det får `ExternalContent` och handtag till prefabresurser får `None`. |

De flesta läsmetoder i Unity kräver åtkomstomfånget `Self | ExternalContent`, medan de flesta skrivmetoder kräver `Self`. Ett skript kan alltså läsa från annat innehåll men bara ändra sitt eget. Statiska medlemmar och medlemmar i värdetyper saknar oftast målobjekt, så åtkomstkontrollen prövar bara ägarkontexten. Kontrollen godkänner anropet i alla världs- och propskript men kastar undantag i avatarskript. I typreferensen markeras sådana medlemmar med ”valfritt mål”. Mer om åtkomstkontrollen finns under [Behörigheter](../permissions.md).

## Tabellernas kolumner och typer [#reading-the-tables]

| Kolumn | Betydelse |
| --- | --- |
| Import | Importens namn i modulen `CVR`, utan modulprefix. |
| Ägare / Åtkomstomfång | Maskerna som används vid anropet till `CheckAccess`. Med värdet `none` gör bindningen inget anrop till `CheckAccess`. |

Signaturerna anges med WASM-typer. Typen `i32` är ett 32-bitarsvärde som också används för pekare till modulens minne och för längder, medan `i64` är ett 64-bitarsvärde som används för objekthandtag. Typerna `f32` och `f64` representerar flyttal.

## Handtag och minne [#handles-and-memory]

När ett objekt på värdsidan skickas mellan värden och modulen representeras det som ett 64-bitars handtag. I handtaget anger de 32 lägsta bitarna platsens index i uppslagstabellen i `WasmAccessManager`, medan de 32 högsta bitarna anger platsens version.

Ett handtag är ingen pekare och ska varken användas i beräkningar eller sparas för senare bruk. När platsen i tabellen frigörs ändras versionen, så ett anrop med det gamla handtaget kastar `WasmInvalidHandleException` ("Handle ... is stale"). Värdet `-1` är nullhandtaget.

För resultat med variabel längd, som strängar och arrayer, anropar värden modulens exporterade funktion `scripting_alloc(size)`, skriver resultatet i bufferten som funktionen returnerar och skickar en pekare och en längd tillbaka till modulen. Undantag från värden kastas i modulen via `scripting_raise_exception`, så att de kan fångas med `try`/`catch` i C#.

## Källtyper [#source]

| Typ | Relevanta medlemmar |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Val av länkare för respektive innehållstyp. |
| `CVRScriptContext` | Fastställande av objektkontext och ägarkontext. |
| `WasmAccessManager` | Hantering av handtag och åtkomstomfång samt `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` och `RegisterProp`. |
| `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Kompatibilitetsimporter för Unity 2022 som registreras i båda länkarna. |

## Vidare läsning [#related]

Kompletterande referenser finns på sidorna [Arkitektur](../architecture.md), [Behörigheter](../permissions.md) och [Gränser](../limits.md).
