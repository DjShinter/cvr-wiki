---
title: Tillgängliga delar av UnityEngine
description: Hur spelet genererar och namnger bindningarna för Unity och TMPro, vilka bindningar som bara finns i världar och vilka gränser åtkomstkontrollerna och skyddsklasserna sätter.
tags: [wasm, api, unity]
sourceHash: "5b05b72aa3d9"
---

När ett skript använder en Unity-typ går anropet via en genererad bindningsklass. För varje typ som har bindningar finns en klass med namnet `<Type>Links`, där metoderna `BindWorld` och `BindProp` registrerar funktioner i varsin länkare. Världsskript har tillgång till cirka 7 100 Unity-funktioner, medan avatar- och propskript har tillgång till cirka 6 770. Skillnaden ligger i att bara världsskript kan skapa objekt, ändra globalt tillstånd, göra GPU-beräkningar och rendera direkt. Åtkomstomfånget kontrolleras vid varje anrop, och anrop som innebär större risk går dessutom via skyddsklasser som begränsar eller avvisar värden.

Här beskrivs hur bindningarna fungerar. En fullständig lista över typerna med bindningar finns i [Bindningsöversikten](bindings-surface.mdx).

## Bindningsklassernas placering [#where-the-binders-live]

| Förekomst | Namnrymd (samtliga i `Assembly-CSharp.dll`) | Innehåll |
| --- | --- | --- |
| Både CCK och spelet | `WasmScripting.Bindings.<Namespace>` (exempelvis `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | En bindningsklass genereras för varje typ |
| Både CCK och spelet | `WasmScripting.Bindings.Manual` | De handskrivna bindningsklasserna `DebugLinks`, `ObjectLinks`, `GameObjectLinks` och `GraphicsBufferLinks` |
| Både CCK och spelet | `WasmScripting` | Skyddsklasser |
| Bara i spelet | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Kompatibilitetsimporter för Unity 2022 som registreras i båda länkarna |

`WasmScripting.Bindings.RegisterBindings` anropar varje bindningsklass och har ett filhuvud som anger att koden är automatiskt genererad. CCK har en egen kopia så att skript kan köras i Unity-redigerarens testläge, medan spelklienten använder spelets kopia.

## Importmoduler och namn [#import-modules-and-names]

Unity-bindningarna definieras i importmoduler för WASM som får namn efter respektive .NET-namnrymd.

| Importmodul | Antal funktioner i världslänkaren |
| --- | --- |
| `UnityEngine` | cirka 5 200 |
| `TMPro` | 639 |
| `UnityEngine.UI` | 559 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 224 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

Tabellen räknar de funktioner som genereras i spelbuilden, inklusive [kompatibilitetsimporterna](#compatibility-imports). De handskrivna bindningsklasserna bidrar med ytterligare några (`Debug_fn_Log_1`, `Object_fn_Instantiate_1`, ...).

Mönstret för funktionsnamnen är `<Type>_<kind>_<Member>_<overload>`.

| Typ av medlem | Exempel | Betydelse |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Läsmetod för en egenskap |
| `set` | `Transform_set_position_1` | Skrivmetod för en egenskap |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Metod med numrerade överlagringar i suffixet |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Konstruktor |

För nästlade typer skiljs typnamnen åt med understreck (`ParticleSystem_MainModule_get_duration_1`). Importnamnen behöver aldrig skrivas ut i skriptet, eftersom modulens körmiljö, som CCK laddar ner (modul 0.0.86), gör dem tillgängliga via det vanliga Unity-API:t.

## Världslänkaren och proplänkaren [#two-linkers]

`BindingManager` skapar världslänkaren och proplänkaren en gång per session.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    // ... CVR world APIs
}
```

`BindProp` anropar enbart `RegisterBindings.RegisterProp` och de handskrivna bindningsklasser som är gemensamma för världs- och proplänkaren. Världar länkas mot `WasmManager.WorldLinker`, medan både avatarer och props länkas mot `WasmManager.PropLinker` (`WasmScriptingBridge`). Avatarer har inga egna bindningar, så avatar- och propskript får tillgång till precis samma uppsättning.

Modulen kan läsas in även om en funktion saknas i länkaren, eftersom `WasmVM` före instansieringen ersätter varje import utan bindning med en stubb som nollställer resultatet. Ett propskript som anropar en funktion som bara finns i världar får därför `0`, `false`, en nollställd struktur eller en tom sträng utan att något undantag kastas. Ska resultatet vara ett objekt returneras handtaget `0`. Eftersom bara `-1` betyder null behandlar modulen handtaget som en objektreferens och skapar ett omslag, trots att handtaget inte motsvarar det begärda objektet. Om samma kod kan köras i en prop behöver skriptet kontrollera innehållstypen innan det förlitar sig på ett anrop som bara fungerar i världar.

## Typer med bindningar enbart för världsskript [#world-only-types]

Metoden `BindProp` är tom i bindningsklasserna för sju typer, nämligen `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` och `AvatarBuilder`. Även de handskrivna bindningarna för `GraphicsBuffer.SetData` och `GetData` finns bara i världar. Kompatibilitetsbindningarna registrerar samma funktioner i båda länkarna, så två av medlemmarna går att anropa från props. Det gäller överlagringen av `Graphics.DrawMeshInstanced` med tolv argument (den vars sista parametrar är `Camera`, `LightProbeUsage` och `LightProbeProxyVolume`) samt `RenderParams.lightProbeProxyVolume`. Vid anrop till den överlagringen av `DrawMeshInstanced` från ett propskript måste meshen, materialet, egenskapsblocket, kameran och probvolymen tillhöra propens eget innehåll eller vara null. Alla övriga anrop till `Graphics` och alla konstruktorer för `RenderParams` går till stubbar i props.

## Medlemmar med bindningar enbart för världsskript [#world-only-members]

Vissa medlemmar i de gemensamma bindningsklasserna registreras bara i världslänkaren. Det gäller medlemmar för att skapa objekt, ändra globalt tillstånd och rendera direkt.

| Grupp | Medlemmar |
| --- | --- |
| Skapande av objekt | `Object.Instantiate` (samtliga fyra överlagringar) samt `GameObject.AddComponent` (handskriven bindning, `BindWorldOnly`) |
| Skapande av objekt | Konstruktorer för `GameObject`, `Material`, `Mesh`, `Texture2D` (alla överlagringar utom `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer` och `RenderParams`. Kompatibilitetsbindningarna lägger till `new PhysicMaterial(...)` och konstruktorn för `Texture2D` med åtta argument i båda länkarna, så båda fungerar i props. |
| Skapande av objekt | Fabriksmetoderna `Sprite.Create` och `AudioClip.Create`, metodparet `RenderTexture.GetTemporary` och `ReleaseTemporary` samt `Texture2D.PackTextures` och `Collider2D.CreateMesh` |
| Globalt tillstånd | Samtliga skrivmetoder i `RenderSettings` för dimma, omgivningsljus, skybox, sol och reflektioner |
| Globalt tillstånd | `Shader.SetGlobal*` |
| Globalt tillstånd | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Globalt tillstånd | `Time.timeScale`, `Random.InitState` |
| Globalt tillstånd | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Globalt tillstånd | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Globalt tillstånd | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Globalt tillstånd | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Direkt rendering | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent` och `CopyFrom` samt metodfamiljerna `AddCommandBuffer` och `RemoveCommandBuffer` |
| Direkt rendering | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Direkt rendering | `Texture2D.ReadPixels` |

Alla innehållstyper kan fortfarande läsa egenskaper som `RenderSettings.fogColor` och `Time.timeScale`. Det är bara skrivning som kräver ett världsskript.

## Åtkomstkontroller [#access-checks]

Innan en genererad funktion anropar Unity slår den upp objekten som handtagen pekar på och kontrollerar åtkomsten med `CheckAccess`, som i exemplet nedan.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Eftersom länkaren redan avgör vad skriptet kan anropa tar åtkomstkontrollen inte längre emot något argument för innehållstypen. Den utgår från två uppgifter.

| Kontroll | Värden |
| --- | --- |
| Åtkomstomfång för varje handtag som används i anropet | `Self` för objekt i innehållet där skriptet körs, `ExternalContent` för allt annat i scenen, inklusive CVR:s egna objekt, eller `None` för prefabresurser, som aldrig är åtkomliga |
| Det körande skriptets ägarkontext | `Self` eller `Other` för props och `Any` för världar |

I de genererade bindningarna avgör typen av medlem vilken åtkomstmask som används.

| Typ av medlem | Åtkomstmask | Effekt |
| --- | --- | --- |
| Läsmetoder och andra metoder som bara läser | `Self` eller `ExternalContent` | Skriptet kan läsa allt i scenen, även spelare och spelets egna objekt, men kommer inte åt prefabresurser. |
| Skrivmetoder och andra metoder som gör ändringar | `Self` | Skriptet kan bara ändra objekt i det egna innehållet. Kontrollen omfattar även åtkomstomfånget för objekt som skickas som argument. |
| Statiska medlemmar | `Self` eller `Self` / `ExternalContent` | Eftersom målets åtkomstomfång anges som `Any` godkänns den kontrollen alltid, så bara ägarkontrollen avgör om anropet tillåts. |

Alla genererade bindningsklasser skickar `Any` som ägarmask. I den aktuella spelbuilden känner `CVRScriptContext` bara igen `CVRSpawnable` (prop) och `CVRWorld` (värld), så avatarens rotobjekt får ägarkontexten `None`. Den avvisas även med ägarmasken `Any`, vilket innebär att alla Unity-anrop från avatarskript som går via `CheckAccess` nekas. Reglerna beskrivs i [Behörigheter](../permissions.md).

Om åtkomstkontrollen underkänns kastas `WasmAccessDeniedException` i WASM-modulen, exempelvis med meddelandet `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Dessutom kastar varje bindning `InvalidOperationException` om anropet kommer från någon annan tråd än huvudtråden.

### Träffobjekt från stråltest och överlappningstest [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` och andra fysiktest kan hitta colliders som tillhör spelare, avatarer, andra props eller spelet självt. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` ger varje befintligt scenobjekt åtkomstomfånget `Self` om det tillhör innehållet där skriptet körs. Övriga scenobjekt får `ExternalContent`, även de som har taggen `ABI_INTERNAL_OBJECT`. I den aktuella spelbuilden godkänns därför åtkomsten när skriptet läser en sådan colliders `transform`, `gameObject`, `parent` eller `position`. Spelets uppräkningstyp innehåller även `GameInternal`, men inget objekt tilldelas det värdet.

Anropet kastar undantag i tre fall. Handtaget kan ha åtkomstomfånget `None` om det gäller en prefabresurs, objektet kan ha förstörts sedan skriptet fick handtaget (ett inaktuellt handtag ger `WasmInvalidHandleException`), eller så kan anropet gälla en skrivmetod som kräver `Self`. I alla tre fallen är det en enkel försiktighetsåtgärd att låta skriptet kontrollera `WasmUtils.GetScopeContext(obj)` innan det går igenom det träffade objektets hierarki. Kontroll vid stråltest beskrivs i [guiden till propskript](../prop-scripting.md#raycasting-from-a-prop).

## Skyddsklasser [#guards]

Vissa bindningar anropar Unity via en skyddsklass. Det gäller `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` och `WasmScripting.WasmInputGate`, som även finns i CCK:s egen namnrymd `WasmScripting` (Assembly-CSharp.dll).

| Skyddsklass | Kontroller och gränser |
| --- | --- |
| `WasmTextureGuards` | Texturkonstruktorerna och `RenderTexture.GetTemporary` avvisar texturer om något mått överstiger 16 384 eller om texturen upptar mer än 1 GiB. Försök att skapa en textur utan initialisering (`createUninitialized: true`) kastar ett undantag. Om skriptet lämnar en tillfällig textur efter sig frigörs den när världen tas ur minnet. |
| `WasmShaderGuards` | `Shader.SetGlobal*` godtar bara ID:n som `Shader.PropertyToID` har tagit fram för namn som börjar med `_CCK`, `_AudioTexture` eller `_Udon`. När världen tas ur minnet återställs de globala värden som har ändrats. |
| `WasmGlobalStateGuards` | Gravitationens belopp måste vara ändligt och får vara högst 1 000. Skuggavståndet hålls inom intervallet 0 till 10 000 och skuggkaskadernas delningsvärden inom 0 till 1. Index för lager och områden får bara ligga mellan 0 och 31. Skyddsklassen håller reda på de NavMesh-data, länkar och agentinställningar som skripten lägger till, så `RemoveSettings` tar bara bort inställningar som har skapats i den aktuella världen. |
| `WasmEngineGuards` | När ett skript skriver till `Light.cullingMask` rensas lager 13 till 15 ur masken (mask `57344`). `AudioClip.Create` kräver mellan 1 och 8 kanaler, en samplingsfrekvens på mellan 1 000 och 192 000 Hz och högst 48 000 000 sampel sammanlagt. Ljud från `AudioSource.PlayClipAtPoint` och `GameObject.AddComponent<AudioSource>` leds till världens ljudmixergrupp. `Destroy` stryker även objektet från innehållets lista över objekt som ska tas bort. |
| `WasmInputGate` | När CVR blockerar insignaler, exempelvis när en meny har fokus, returnerar läsningar via `Input` värdet `0`, `false` eller en tom sträng. |

När världen tas ur minnet återställer `WasmGlobalStateGuards.RestoreAll` det globala tillståndet genom att sätta `Time.timeScale = 1` och återställa gravitationen till `(0, -9.81, 0)`. Metoden återställer även alla kollisionsmasker för 2D-lager samt skuggavståndet och skuggkaskaderna, och hanterar shaders, texturer och NavMesh-data enligt reglerna i tabellen.

## Kompatibilitetsimporter [#compatibility-imports]

CCK:s WASM-modul genererades för Unity 2022, medan spelet körs med Unity 6, där flera av medlemmarna har bytt namn eller fått en ny signatur. Både `RegisterBindings.RegisterWorld` och `RegisterBindings.RegisterProp` avslutas med ett anrop till `WasmScripting.Bindings.Legacy2022.Legacy2022Links.Register`. En ny bindning får då skugga en tidigare bindning med samma namn, och samma 134 funktioner registreras i både världslänkaren och proplänkaren. Bindningsklassen finns bara i spelet och registreras i både public-scripting- och public-nightly-builden.

De flesta funktionerna hanterar importer som saknas i Unity 6-bindningsklasserna och skickar anropet vidare till medlemmen med det nya namnet.

| Namn i CCK-modulen | Medlem som spelet anropar |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag` (även i `Rigidbody2D`, `AreaEffector2D`, `PointEffector2D`) | `linearDamping`, `angularDamping` |
| `PhysicMaterial` (konstruktorer och alla egenskaper) | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (endast läsning) | `Physics2D.bounceThreshold` |

Övriga funktioner anropar medlemmar med samma namn. Dit hör `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` och `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` och `GetPhysicsShapePointCount`, `Physics.BakeMesh`. Både `Physics` och `Physics2D` har kompatibilitetsbindningar för läsmetoderna till `autoSyncTransforms`. I `Physics2D` ingår även sökmetoderna `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc` och `LinecastNonAlloc` samt fyra överlagringar av `RaycastNonAlloc` och två av `GetRayIntersectionNonAlloc`. Detsamma gäller `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` och `valid` samt medlemmarna i `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` och `TMP_CharacterInfo`. Bland överlagringarna finns `TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, konstruktorn för `Texture2D` med åtta argument och `BaseMeshEffect.ModifyMesh(Mesh)`. Både `TMP_TextInfo.Clear` och `ClearLineInfo` har bindningar, men anropen gör bara åtkomstkontrollen utan att rensa något.

Nio av funktionerna ersätter bindningar som de genererade klasserna redan definierar, eftersom modulen anropar dem med en annan signatur. Det gäller `NavMeshLink.costModifier` (ett heltal i modulen och ett flyttal i Unity 6). För `CommandBuffer` gäller det de överlagringar av `EnableKeyword`, `DisableKeyword` och `SetKeyword` som tar ett `GlobalKeyword`. Även konstruktorn för `GlobalKeyword` och dess medlemmar `Create`, `name` och `ToString` får ersättningsbindningar. I modulen representeras `GlobalKeyword` av ett handtag, vilket kompatibilitetsbindningarna också hanterar.

Alla kompatibilitetsfunktioner använder ägarkontexten `Any` och de vanliga maskerna för åtkomstomfång. De flesta läsmetoder godtar mål inom `Self` eller `ExternalContent`, medan skrivmetoder och metoder som ändrar tillstånd kräver `Self`. Några läsmetoder kräver också `Self`. Det gäller `Object.GetInstanceID` och läsmetoderna i `TMP_Asset` för `hashCode`, `instanceID` och `materialHashCode`. Kravet gäller också `TMP_FontAsset.version` och `TMP_SpriteAsset.version`. Ett anrop till `GetInstanceID` på en annan spelares eller props objekt kastar därför ett undantag. I avatarskript kastar alla kompatibilitetsfunktioner undantag, precis som andra anrop med åtkomstkontroll.

## Vidare läsning [#related]

[Bindningsöversikten](bindings-surface.mdx) listar alla typer med bindningar och markerar dem som bara är tillgängliga i världar. Funktioner utan bindning beskrivs i [API:er som saknas](not-exposed.md). De fullständiga reglerna för ägarkontext och åtkomstomfång finns i [Behörigheter](../permissions.md), och importmodulen `CVR` beskrivs i [CVR:s värdfunktioner](cvr-bindings.md).
