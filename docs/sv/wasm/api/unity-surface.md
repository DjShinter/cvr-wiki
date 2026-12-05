---
title: Tillgängliga delar av UnityEngine
description: Hur spelet genererar och namnger bindningarna för Unity och TMPro, vilka som bara finns för världsskript och hur åtkomstkontroller och skyddsklasser begränsar dem.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

När ditt skript använder en Unity-typ går anropet genom en genererad bindningsklass. Varje bunden typ har en `<Type>Links`-klass med metoderna `BindWorld` och `BindProp`, som registrerar funktioner i varsin länkare. Världsskript får tillgång till ungefär 6 970 Unity-funktioner och avatar- och propskript till ungefär 6 640. Bara världsskript kan skapa objekt, ändra globalt tillstånd, göra GPU-beräkningar och rendera direkt. Varje anrop kontrollerar åtkomstomfånget, och anrop som innebär större risk går också genom skyddsklasser som begränsar eller avvisar värden.

[Bindningsöversikten](bindings-surface.mdx) listar alla bundna typer. Här kan du läsa hur bindningarna fungerar.

## Var bindningsklasserna finns

| Var | Namnrymd (alla i `Assembly-CSharp.dll`) | Innehåll |
| --- | --- | --- |
| CCK och spelet | `WasmScripting.Bindings.<Namespace>` (till exempel `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | En genererad bindningsklass per typ |
| CCK och spelet | `WasmScripting.Bindings.Manual` | Handskrivna `DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks` |
| CCK och spelet | `WasmScripting` | Skyddsklasser |
| Endast i spelet, public-nightly | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Kompatibilitetsimporter för Unity 2022. De registreras inte i bygget public-scripting. |

`WasmScripting.Bindings.RegisterBindings` anropar varje bindningsklass. I filhuvudet står det att koden är automatiskt genererad. CCK har en egen kopia för att kunna köra skript i redigerarens testläge. Spelklienten kör spelets kopia.

## Importmoduler och namn

Unity-bindningarna definieras i WASM-importmoduler som har samma namn som motsvarande .NET-namnrymd.

| Importmodul | Funktioner (världslänkaren) |
| --- | --- |
| `UnityEngine` | cirka 5 110 |
| `TMPro` | 620 |
| `UnityEngine.UI` | 558 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 203 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

Antalen avser de genererade funktionerna i spelbygget. De handskrivna bindningsklasserna lägger till några funktioner till (`Debug_fn_Log_1`, `Object_fn_Instantiate_1`, ...).

Funktionsnamnen följer mönstret `<Type>_<kind>_<Member>_<overload>`.

| Slag | Exempel | Betydelse |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Läsmetod för en egenskap |
| `set` | `Transform_set_position_1` | Sättmetod för en egenskap |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Metod där suffixet anger vilken överlagring det är |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Konstruktor |

Nästlade typer har ett understreck i typdelen (`ParticleSystem_MainModule_get_duration_1`). Du använder det vanliga Unity-API:t i ditt skript. Modulens körmiljö, som CCK laddar ner (modul 0.0.86), hanterar de faktiska importnamnen.

## Två länkare

`BindingManager` bygger länkarna en gång per session.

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

`BindProp` anropar bara `RegisterBindings.RegisterProp` och de gemensamma handskrivna bindningsklasserna. Världsinnehåll länkas mot `WasmManager.WorldLinker`, medan både avatarer och props länkas mot `WasmManager.PropLinker` (`WasmScriptingBridge`). Avatarskript och propskript har alltså tillgång till samma bindningar.

Om en funktion saknas i länkaren kan modulen ändå läsas in. Innan modulen instansieras fyller `WasmVM` varje olöst import med en stubb som nollställer resultatet. Ett propskript som anropar en funktion som bara finns i världar får därför `0`, `false`, en nollställd struktur eller en tom sträng utan att något undantag kastas. Om funktionen ska returnera ett objekt får modulen handtaget `0`. Eftersom bara `-1` betyder null tolkar modulen det som ett objekt, men det är inte objektet du bad om. Om samma kod kan köras i en prop, kontrollera innehållstypen innan du förlitar dig på ett anrop som bara fungerar i världar.

## Typer som bara är tillgängliga i världar

Sju bindningsklasser har en tom `BindProp`-metod. Det gäller `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` och `AvatarBuilder`. De handskrivna metoderna `GraphicsBuffer.SetData` och `GetData` fungerar också bara i världar. Äldre byggen gjorde två av de här medlemmarna tillgängliga för props via kompatibilitetsbindningarna för Unity 2022. Det gällde överlagringen av `Graphics.DrawMeshInstanced` med tolv argument (den som slutar med `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`) och `RenderParams.lightProbeProxyVolume`. Det aktuella spelbygget hoppar över den bindningsklassen, så båda medlemmarna saknar bindning och alla `Graphics`-anrop i props går till stubbar.

## Medlemmar som bara är tillgängliga i världar

Även i de gemensamma bindningsklasserna finns medlemmar som saknas i prop-länkaren. De gäller skapande av objekt, globalt tillstånd och direkt rendering.

| Grupp | Medlemmar |
| --- | --- |
| Skapande av objekt | `Object.Instantiate` (alla fyra överlagringar) och `GameObject.AddComponent` (handskriven, `BindWorldOnly`) |
| Skapande av objekt | Konstruktorer för `GameObject`, `Material`, `Mesh`, `Texture2D` (alla överlagringar), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams`. `new PhysicMaterial(...)` var tidigare bunden för props via kompatibilitetsbindningarna. I det aktuella spelbygget saknar den bindning för alla innehållstyper. |
| Skapande av objekt | Fabriksmetoderna `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` och `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Globalt tillstånd | Alla sättmetoder i `RenderSettings` (dimma, omgivningsljus, skybox, sol, reflektioner) |
| Globalt tillstånd | `Shader.SetGlobal*` |
| Globalt tillstånd | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Globalt tillstånd | `Time.timeScale`, `Random.InitState` |
| Globalt tillstånd | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Globalt tillstånd | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Globalt tillstånd | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Globalt tillstånd | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Direkt rendering | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` samt metoderna kring `AddCommandBuffer` och `RemoveCommandBuffer` |
| Direkt rendering | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Direkt rendering | `Texture2D.ReadPixels` |

Du kan fortfarande läsa de här egenskaperna (till exempel `RenderSettings.fogColor` eller `Time.timeScale`) från alla innehållstyper. För att skriva till dem måste skriptet köras i en värld.

## Åtkomstkontroller

Varje genererad funktion slår upp sina handtag och anropar `CheckAccess` innan den använder Unity-API:t, som i exemplet nedan.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Länkaren har redan avgjort vad skriptet kan anropa, så åtkomstkontrollen behöver inget argument för innehållstyp. Den kontrollerar två saker.

| Kontroll | Värden |
| --- | --- |
| Åtkomstomfång för varje handtag som anropet använder | `Self` (i ditt eget innehåll), `ExternalContent` (allt annat i scenen, inklusive CVR:s egna objekt) eller `None` (prefabresurser, som alltid är otillgängliga) |
| Ägarkontext för skriptet som körs | `Self` eller `Other` för props, `Any` för världar |

De genererade bindningsklasserna använder de här maskerna.

| Typ av medlem | Åtkomstmask | Effekt |
| --- | --- | --- |
| Läsmetoder och skrivskyddade metoder | `Self` eller `ExternalContent` | Du kan läsa allt i scenen utom prefabresurser, även spelare och spelets egna objekt. |
| Sättmetoder och metoder som ändrar något | `Self` | Du kan bara ändra objekt i ditt eget innehåll. Åtkomstomfånget kontrolleras också för objekt som skickas som argument. |
| Statiska medlemmar | `Self` eller `Self` / `ExternalContent` | Målets åtkomstomfång skickas som `Any`, så kontrollen av åtkomstomfånget går alltid igenom. Bara ägarkontrollen spelar roll. |

Varje genererad bindningsklass skickar `Any` som ägarmask. I det aktuella spelbygget känner `CVRScriptContext` bara igen `CVRSpawnable` (prop) och `CVRWorld` (värld). Avatarens rot får därför ägarkontexten `None`, som även nekas av ägarmasken `Any`. Därför nekas alla Unity-anrop som kör `CheckAccess` från avatarskript. Se [Behörigheter](../permissions.md).

En misslyckad kontroll kastar `WasmAccessDeniedException` i WASM-modulen med ett meddelande som `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Varje bindning kastar också `InvalidOperationException` om den anropas från en annan tråd än huvudtråden.

### Objekt som returneras av stråltest och överlappningstest

`Physics.Raycast`, `OverlapSphere` och övriga fysikfrågor kan returnera colliders som tillhör spelare, avatarer, andra props eller spelet självt. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` ger varje objekt som finns i scenen åtkomstomfånget `Self` (i ditt innehåll) eller `ExternalContent` (allt annat, även objekt med taggen `ABI_INTERNAL_OBJECT`). I det aktuella spelbygget går därför åtkomstkontrollen igenom när du läser en sådan colliders `transform`, `gameObject`, `parent` eller `position`. Spelets uppräkningstyp deklarerar också `GameInternal`, men inget objekt får det värdet.

Ett anrop kastar undantag i tre fall. Det gäller när handtaget har åtkomstomfånget `None` (en prefabresurs), när objektet har förstörts sedan du fick handtaget (`WasmInvalidHandleException` för ett inaktuellt handtag) eller när du anropar en sättmetod på objektet (kräver `Self`). Kontrollera `WasmUtils.GetScopeContext(obj)` innan du går igenom det träffade objektets hierarki för att undvika de här fallen. Se [Guiden till propskript](../prop-scripting.md#raycasting-from-a-prop).

## Skyddsklasser

Vissa bindningar går genom en skyddsklass innan Unity anropas. Skyddsklasserna är `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` och `WasmScripting.WasmInputGate`. CCK har motsvarande kopior i sin egen namnrymd `WasmScripting` (Assembly-CSharp.dll).

| Skyddsklass | Regler |
| --- | --- |
| `WasmTextureGuards` | Texturkonstruktorer och `RenderTexture.GetTemporary` avvisar mått över 16 384 och texturer som upptar mer än 1 GiB. Om du försöker skapa en oinitialiserad textur (`createUninitialized: true`) kastas ett undantag. Tillfälliga texturer som skriptet inte har frigjort frigörs när världen läses ur minnet. |
| `WasmShaderGuards` | `Shader.SetGlobal*` godtar bara ID:n från `Shader.PropertyToID` för namn som börjar med `_CCK`, `_AudioTexture` eller `_Udon`. Globala värden som har ändrats återställs när världen läses ur minnet. |
| `WasmGlobalStateGuards` | Gravitationens storlek får vara högst 1 000 och måste vara ändlig. Skuggavståndet begränsas till 0 till 10 000 och skuggkaskadernas delningsvärden till 0 till 1. Index för lager och områden måste ligga mellan 0 och 31. Systemet håller reda på NavMesh-data, länkar och agentinställningar som skript lägger till. `RemoveSettings` tar bara bort inställningar som den här världen skapade. |
| `WasmEngineGuards` | Skrivningar till `Light.cullingMask` tar bort lager 13 till 15 (mask `57344`). `AudioClip.Create` kräver 1 till 8 kanaler, 1 000 till 192 000 Hz och högst 48 000 000 sampel totalt. `AudioSource.PlayClipAtPoint` och `GameObject.AddComponent<AudioSource>` skickar ljudet till världens ljudmixergrupp. `Destroy` tar också bort objektet från listan över objekt som ska städas bort. |
| `WasmInputGate` | Läsningar via `Input` returnerar `0`, `false` eller en tom sträng när CVR blockerar insignaler, till exempel när en meny har fokus. |

När världen läses ur minnet återställer `WasmGlobalStateGuards.RestoreAll` det globala tillståndet. Den sätter `Time.timeScale = 1`, återställer gravitationen till `(0, -9.81, 0)` och återställer alla kollisionsmasker för 2D-lager, skuggavståndet och skuggkaskaderna. Den städar också upp shader-, textur- och NavMesh-tillståndet enligt reglerna ovan.

## Kompatibilitetsimporter

Äldre spelbyggen registrerade `Legacy2022Links.Register` i slutet av både `RegisterWorld` och `RegisterProp`. Länkarna tillät då att bindningar med samma namn skuggade tidigare bindningar. Klassen definierade cirka 130 importnamn från de äldre bindningarna för Unity 2022 så att moduler som byggts mot dem fortfarande kunde länkas. Det gällde namnen som matchar `PhysicMaterial_*` (i Unity 6 heter typen `PhysicsMaterial`), `OffMeshLink_*`, `NavMeshLinkInstance_*`, äldre medlemmar i `Physics2D` och `Rigidbody2D` samt flera medlemmar i `TMP_Text`. Klassen fanns bara i spelet.

Bygget public-scripting som dokumenteras här har slutat registrera den klassen. public-nightly registrerar den fortfarande. CCK:s WASM-modul importerar fortfarande de äldre namnen, så spelet fyller dem med tomma stubbar. Skriptet går att kompilera och läsa in, men anropet får ingen effekt och returnerar ett standardvärde. [API:er som saknas](not-exposed.md#unity-2022-names-the-game-no-longer-binds) listar namnen och vad du kan använda i stället.

## Relaterat

[Bindningsöversikten](bindings-surface.mdx) listar alla bundna typer och markerar vilka som bara fungerar i världar. [API:er som saknas](not-exposed.md) beskriver vad som saknar bindning. [Behörigheter](../permissions.md) går igenom reglerna för ägare och åtkomstomfång, och [CVR:s värdfunktioner](cvr-bindings.md) dokumenterar importmodulen `CVR`.
