---
title: API-referens
description: Vad ett WASM-skript i CVR kan anropa, hur importerna får sina namn och vilka bindningar som finns för världsskript, propskript och avatarskript.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a2f8c283798a"
---

Ditt C#-skript anropar Unity-typer och ett fåtal CVR-typer (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, ...). Varje sådant anrop blir en WASM-import vid kompileringen. Spelet slår upp importen i världslänkaren för världsskript och i prop-länkaren för props och avatarer. Världslänkaren har alla bindningar som prop-länkaren har och ger dessutom tillgång till att skapa objekt, till globala renderings- och fysikinställningar, till GPU-beräkningar, till `Input` och till API:erna World, WorldSettings, WorldPermissions och FileStorage.

Avsnittet gäller CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) med spelbygget public-scripting 2026-11-28 (bygg-ID 27001621).

## Sidor i avsnittet

| Sida | Innehåll |
| --- | --- |
| [Bindningsöversikten](bindings-surface.mdx) | Alla bundna Unity-typer per namnrymd och vilka som fungerar i världar och props |
| [CVR:s värdfunktioner](cvr-bindings.md) | Alla importer i modulen `CVR`, grupperade per API, med åtkomstkontroller |
| [LocalPlayer.CharacterController](character-controller.md) | Den lokala spelarens rörelse, gravitation, hopp och teleportering |
| [Tillgängliga delar av UnityEngine](unity-surface.md) | Praktisk guide till de Unity-typer du oftast behöver |
| [API:er som saknas](not-exposed.md) | Vad sandlådan utelämnar och vad du kan använda i stället |
| [Tillgängliga attribut](available-attributes.md) | Attribut som WASM-verktygskedjan känner igen |
| [BufferReader och BufferWriter](buffer-reader-writer.md) | Hjälpklasser för att packa nätverksmeddelanden och datablock för fillagring som byte |
| [CVR:s insignaler](cvr-input.md) | Läs av och åsidosätt den lokala spelarens insignaler med `CVR.CVRInput` |
| [CVR-kameror](cvr-camera.md) | Stubbarna för `CVR.CVRCamera` och hur de fungerar i det här bygget |
| [Världsinställningar](world-settings.md) | Lokal synlighet för props och spelare med `CVR.WorldSettings` |

## Så når ett anrop spelet

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Du kompilerar mot adaptrarna i WASM-modulen för CCK. De gör om varje Unity- eller CVR-medlem till en WASM-import, till exempel en import i modulen `UnityEngine` med namnet `Transform_set_position_1`. På spelsidan hanterar en värddelegat i världs- eller prop-länkaren importen. Delegaten kör `WasmAccessManager.CheckAccess` med ägare, åtkomstomfång och målets åtkomstomfång och gör sedan själva anropet till Unity eller CVR.

Adaptrarna för skriptmodulen ingår i WASM-modulen som CCK laddar ner vid bygget. På värdsidan genereras en klass per typ enligt mönstret `WasmScripting.Bindings.<Namespace>.<Type>Links` (till exempel `WasmScripting.Bindings.UnityEngine.TransformLinks`) i `Assembly-CSharp.dll`. Både CCK och spelet har en kopia. Några Unity-bindningar är handskrivna och finns i `WasmScripting.Bindings.Manual`. CVR:s API:er ligger i bindningsklasser som `WasmScripting.PlayerBindings`.

## Namn på importer

Varje import ligger i en WASM-modul med samma namn som den bundna typens C#-namnrymd. Modulerna är `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro` och, för CVR:s API:er, `CVR`. Importnamnen följer mönstren i tabellen.

| Mönster | Exempel | Betydelse |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Metod där `<n>` är överlagringens nummer |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Läsmetod för en egenskap |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Sättmetod för en egenskap |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Konstruktor |

Nästlade typer använder understreck (`ParticleSystem_MainModule`). Adaptrarna skriver namnen åt dig, så du stöter bara på dem i byggloggen, i ett felmeddelande när WASM-körningen avbryts eller i [bindningsinformationen](bindings-surface.mdx).

## Världslänkaren och prop-länkaren

Vid start skapar `WasmManager` två `Linker`-objekt som delar en `Engine`. `BindingManager.BindWorld` fyller världslänkaren och `BindingManager.BindProp` fyller prop-länkaren. När innehållet läses in instansierar `WasmScriptingBridge` världens modul med `WasmManager.WorldLinker` och modulerna för avatarer och props med `WasmManager.PropLinker`.

| Grupp av bindningar | Världsskript | Propskript | Avatarskript |
| --- | --- | --- | --- |
| Genererade Unity-bindningar (de flesta typer) | Ja | Ja, om åtkomstkontrollen godkänner anropet | Kastar undantag (se nedan) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, konstruktorerna för `RenderParams` och alla anrop till `Graphics` | Ja | Nej (stubbar) | Nej (stubbar) |
| Medlemmar i delade typer som bara fungerar i världar (objektkonstruktorer, globala sättmetoder, direkt rendering) | Ja | Nej (stubbar) | Nej (stubbar) |
| `Object.Instantiate`, `GameObject.AddComponent` (handskrivna) | Ja | Nej (stubbar) | Nej (stubbar) |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (handskrivna, utan åtkomstkontroll) | Ja | Ja | Ja |
| `Object.Destroy`, `GameObject.GetComponent*` (handskrivna) | Ja | Ja, om åtkomstkontrollen godkänner anropet | Kastar undantag |
| `CVR` (Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils) | Ja | Ja | Ja (se nedan) |
| `CVR` (World, WorldSettings, WorldPermissions, FileStorage) | Ja (alla medlemmar i `World` kastar `NotImplementedException`) | Nej (stubbar) | Nej (stubbar) |

De medlemmar i delade typer som bara fungerar i världar är de Unity-medlemmar som skapar objekt eller ändrar globalt tillstånd. Exempel är `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()`, `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, alla sättmetoder i `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, sättmetoderna för skuggor i `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` och metoderna för kommandobuffertar. [Bindningsöversikten](bindings-surface.mdx) listar dem per typ.

En modul för en prop eller avatar kan fortfarande laddas om den importerar en funktion som bara fungerar i världar. Före instansieringen ersätter `WasmVM.FillNonLinkedWithEmptyStubs` varje import som saknar definition med en stubb. Anropet gör då ingenting och returnerar `0`, `false`, en nollställd struktur eller en tom sträng utan att kasta ett undantag. Om anropet ska returnera ett objekt får du handtaget `0`. Modulen kapslar in handtaget som ett objekt eftersom bara `-1` står för null. En nullkontroll kan därför få det att se ut som om du fick det begärda objektet.

För avatarer gäller en särskild begränsning i det här spelbygget. `CVRScriptContext` känner bara igen rotobjekt av typen `CVRSpawnable` (prop) och `CVRWorld` (värld). En avatars rotobjekt får därför `None` som både objektkontext och ägarkontext. `CheckAccess` kräver att ägarmasken överlappar skriptets ägarkontext, och `None` överlappar ingenting. Varje bindning med åtkomstkontroll kastar därför `WasmAccessDeniedException` i avatarskript, även om kontrollen godtar alla mål. Det gäller alla Unity-medlemmar utom `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` och `Object.ToString`, samt alla metoder som ändrar något i CVR. Medlemmar utan kontroll fungerar fortfarande, däribland läsmetoderna i `Player`, `Avatar`, `AvatarPoint`, `Prop` och `Portal`, läsmetoderna i `LocalPlayer.CharacterController`, `Networking.SendMessage` och övriga `Networking`-anrop samt `WasmUtils.GetOwnerContext`. Ungefär 137 bundna medlemmar fungerar i avatarskript. [Typreferensen](types/) markerar var och en. Kod som körs helt i modulen utan värdanrop fungerar överallt, till exempel beräkningar med `Vector3`, `Quaternion` och `Mathf`.

## Åtkomstkontroller

`CheckAccess` tar tre argument. Du anger ägarmasken och åtkomstmasken som krävs samt målobjektets åtkomstomfång. Uppdelningen mellan länkare hanterar objektkontexten, så den behöver ingen egen dimension i åtkomstkontrollen.

| Dimension | Värden | Varifrån värdet kommer |
| --- | --- | --- |
| Ägare | `Self`, `Other`, `Any` | För props gäller `Self` på klienten hos spelaren som spawnade propen och `Other` på övriga klienter. Världar får `Any` och avatarer får `None`. |
| Åtkomstomfång | `Self`, `ExternalContent`, `GameInternal`, `Any` | Bestäms per handtag. Eget innehåll får `Self`, annat innehåll får `ExternalContent` och prefabresurser får `None`. |

De flesta läsmetoder i Unity kräver åtkomstomfånget `Self | ExternalContent` och de flesta sättmetoder kräver `Self`. Du kan alltså läsa från andras innehåll och ändra i ditt eget. Statiska medlemmar och medlemmar i värdetyper har oftast inget målobjekt. Åtkomstkontrollen prövar då bara ägarkontexten. Den går igenom i alla världs- och propskript men kastar undantag i avatarskript. Typsidorna märker dessa med ”valfritt mål”. Se [Behörigheter](../permissions.md).

## Så läser du tabellerna

| Kolumn | Betydelse |
| --- | --- |
| Import | Namnet i modulen `CVR` utan modulprefixet. |
| Ägare / Åtkomstomfång | Maskerna som skickas till `CheckAccess`. `none` betyder att bindningen inte anropar `CheckAccess` alls. |

Signaturerna använder WASM-typer. `i32` är ett 32-bitarsvärde som även används för pekare till modulens minne och för längder. `i64` är ett 64-bitarsvärde som används för objekthandtag. `f32` och `f64` är flyttal.

## Handtag och minne

Värdobjekt skickas mellan värden och modulen som 64-bitars handtag. De lägre 32 bitarna anger platsens index och de övre 32 bitarna anger dess version. Uppslagstabellen finns i `WasmAccessManager`.

Handtag är inte pekare. Gör inga beräkningar på dem och spara dem inte. När en plats frigörs ändras versionen. Om du använder det gamla handtaget kastas `WasmInvalidHandleException` ("Handle ... is stale"). `-1` är nullhandtaget.

För resultat med variabel längd, som strängar och arrayer, anropar värden modulens exporterade funktion `scripting_alloc(size)`. Värden skriver till bufferten den får tillbaka och skickar sedan en pekare och längd till modulen. Värden förmedlar undantag till modulen via `scripting_raise_exception`, så du kan använda `try`/`catch` i C#.

## Källa

| Typ | Relevanta medlemmar |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Vilken länkare varje innehållstyp får. |
| `CVRScriptContext` | Bestämmer objektkontexten och ägarkontexten. |
| `WasmAccessManager` | Handtag, fastställande av åtkomstomfång, `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` och `RegisterProp`. |

## Relaterat

Se [Arkitektur](../architecture.md), [Behörigheter](../permissions.md) och [Gränser](../limits.md).
