---
title: Tillgängliga delar av UnityEngine
description: "Unity-API:t i ChilloutVR:s WASM-skript: medlemmar bara i världar, säkerhetsgränser för texturer, shaders, fysik och ljud samt namnen i Unity 2022."
tags: [wasm, api, unity]
sourceHash: "0dd4bb909fad"
---

Skripten använder det vanliga Unity-API:t: `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables` och `UnityEngine.EventSystems`. Det mesta fungerar som i Unity. Här beskrivs skillnaderna i vilka objekt som får ändras, vilka anrop som bara fungerar i världsskript, vilka gränser spelet sätter för vissa anrop och vilka äldre Unity-namn som måste användas. [Bindningsöversikten](bindings-surface.mdx) listar alla medlemmar med bindningar, och varje typ har en sida i [Typreferensen](/wasm/api/types/).

## Läsning och ändring av objekt [#reading-and-changing-objects]

Medlemmar som läser (läsmetoder och metoder som bara returnerar ett värde) fungerar både på skriptets eget innehåll och på annat innehåll i scenen. Medlemmar som ändrar något (skrivmetoder och metoder som `SetActive`, `AddForce` eller `Play`) kräver att objekten tillhör skriptets eget innehåll. Objekt som skickas som argument kontrolleras på samma sätt, så vid `renderer.sharedMaterial = material` måste både renderaren och materialet tillhöra det egna innehållet. Statiska medlemmar som `Physics.Raycast`, `Time.time` eller `Camera.main` saknar målobjekt och fungerar i alla världs- och propskript. [API-referensen](index.md#your-own-content) beskriver vad som räknas som eget innehåll.

Resurser som skriptets fält refererar till (material, meshar, texturer och ljudklipp) räknas som eget innehåll. En resurs som läses från ett annat objekt räknas som innehåll av samma slag som det objektet. Ett material som hämtas från en annan props renderare räknas alltså som annat innehåll. Skriptet kan läsa materialets egenskaper men får varken ändra det eller tilldela det till egna renderare.

Ett avvisat anrop kastar ett undantag med ett meddelande som `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` I den aktuella spelbuilden kastar varje medlem med åtkomstkontroll ett undantag i avatarskript, även vid läsning. Bara `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` och `Object.GetHashCode` fungerar där.

### Objekt från stråltester och överlappningstester [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` och övriga fysiktester kan returnera colliders från spelare, avatarer, andra props och själva spelet. Skriptet kan läsa colliderns `transform`, `gameObject`, `parent` eller `position` oavsett vem den tillhör. Ett anrop kastar ett undantag vid försök att ändra collidern (eftersom den tillhör annat innehåll) eller om objektet har förstörts sedan testet utfördes. Kontrollera `WasmUtils.GetScopeContext(hit.collider)` före ändringar av ett träffat objekt. I [Guiden till propskript](../prop-scripting.md) finns ett fullständigt exempel på ett stråltest.

## Typer enbart för världsskript [#world-only-types]

Medlemmarna i dessa typer fungerar bara i världsskript. I prop- och avatarskript går de att kompilera men får ingen effekt.

| Typ | Funktion |
| --- | --- |
| `Input` | Läsning av tangentbord, mus och knappar (se [Insignaler](#input)) |
| `ComputeBuffer`, `ComputeShader`, `GraphicsBuffer` | GPU-buffertar och start av GPU-beräkningar, inklusive `GraphicsBuffer.SetData` och `GetData` |
| `AvatarBuilder` | `BuildHumanAvatar` och `BuildGenericAvatar` |
| `Graphics` | Direkt rendering och `Blit`. En överlagring är gemensam för innehållstyperna. Det är `DrawMeshInstanced` med tolv argument där de sista är `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`. I ett propskript måste meshen, materialet, egenskapsblocket, kameran och probvolymen tillhöra propens eget innehåll eller vara `null` |
| `RenderParams` | Alla konstruktorer och egenskaper utom `lightProbeProxyVolume`, som även fungerar i props |

## Medlemmar enbart för världsskript [#world-only-members]

Dessa medlemmar av gemensamma typer fungerar bara i världsskript. De skapar objekt, ändrar tillstånd som hela instansen delar eller renderar direkt. I prop- och avatarskript går de att kompilera men får ingen effekt.

| Grupp | Medlemmar |
| --- | --- |
| Skapande av objekt | `Object.Instantiate` (alla överlagringar) och `GameObject.AddComponent` |
| Skapande av objekt | Konstruktorer för `GameObject`, `Material`, `Mesh`, `Texture2D` (alla överlagringar utom `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams` |
| Skapande av objekt | `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` och `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Gemensamt tillstånd | Alla skrivmetoder i `RenderSettings` (dimma, omgivningsljus, skybox, sol, reflektioner) |
| Gemensamt tillstånd | `Shader.SetGlobal*` |
| Gemensamt tillstånd | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Gemensamt tillstånd | `Time.timeScale`, `Random.InitState` |
| Gemensamt tillstånd | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Gemensamt tillstånd | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation` och skrivmetoden för `avoidancePredictionTime` |
| Gemensamt tillstånd | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Gemensamt tillstånd | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Direkt rendering | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` samt `AddCommandBuffer`, `AddCommandBufferAsync`, `RemoveCommandBuffer`, `RemoveCommandBuffers`, `GetCommandBuffers` |
| Direkt rendering | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Direkt rendering | `Texture2D.ReadPixels` |
| Ljudinställningar | Skrivmetoderna för `AudioSource.priority` och `AudioSource.spatialize` |

Egenskaperna går fortfarande att läsa i propskript, till exempel `RenderSettings.fogColor`, `Time.timeScale` eller `AudioSource.priority`. Bara skrivning kräver ett världsskript. Två medlemmar med äldre namn från Unity 2022 fungerar i props trots att deras grupp är reserverad för världsskript: `new PhysicMaterial(...)` och konstruktorn för `Texture2D` med åtta argument. Konstruktorer för värden, som `new MaterialPropertyBlock()`, `new Gradient()` och `new Keyframe(...)`, fungerar också i props.

`AudioSource.SetSpatializerFloat` saknar effekt i alla innehållstyper och returnerar `false` (se [API:er som saknas](not-exposed.md#in-the-module-but-not-callable)).

## Gränser och säkerhetsregler [#limits-and-safety-rules]

Spelet kontrollerar eller begränsar värdena vid vissa anrop. Värden utanför gränserna får anropet att kasta ett undantag med det angivna meddelandet (spelet loggar det som ett `InvalidOperationException`), eller begränsas utan meddelande.

| Område | Regel | Följd vid värden utanför gränsen |
| --- | --- | --- |
| Texturstorlek | Bredd, höjd och djup från 1 till 16384, högst 1 GiB per textur eller renderingstextur (inklusive mipkedjan) | Kastar `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` eller för en renderingstextur `RenderTexture size is too large: ...` |
| Oinitierade texturer | `createUninitialized: true` avvisas | Kastar `Uninitialized texture creation is not allowed ...` |
| Globala shaderegenskaper | `Shader.SetGlobal*` tar bara emot ett ID från `Shader.PropertyToID` för ett namn som börjar med `_CCK`, `_AudioTexture` eller `_Udon`. Bara överlagringarna med ID finns | Kastar `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Gravitation | `Physics.gravity` och `Physics2D.gravity` måste vara ändliga med en magnitud på högst 1000 | Kastar `Physics.gravity magnitude is capped at 1000.` eller `Physics.gravity must be a finite number.` (`Physics2D.gravity magnitude is capped at 1000.` och `Physics2D.gravity must be a finite number.` för `Physics2D.gravity`) |
| Skuggor | `QualitySettings.shadowDistance` begränsas till 0 till 10000, skuggkaskadernas delningsvärden till 0 till 1 | Värdet begränsas |
| Lager och områden | Lager i `Physics2D.SetLayerCollisionMask` och områden i `NavMesh.SetAreaCost` från 0 till 31 | Kastar `Layer index must be 0..31.` eller `Area index must be 0..31.` |
| NavMesh | `NavMesh.avoidancePredictionTime` begränsas till 0 till 60. `NavMesh.RemoveSettings` tar bara bort agentinställningar som den aktuella världen har skapat | Värdet begränsas eller anropet kastar `Only agent settings created by this world's scripts can be removed.` |
| Ljuskällor | `Light.cullingMask` utesluter lager 13, 14 och 15, som spelet reserverar | Motsvarande bitar nollställs |
| Ljudklipp | `AudioClip.Create` kräver 1 till 8 kanaler, 1000 till 192000 Hz och högst 48 000 000 sampel sammanlagt över alla kanaler | Kastar `AudioClip.Create: invalid length/channels/frequency.` eller `... clip is too large to be created at runtime.` |

`AudioSource.PlayClipAtPoint` spelar upp klippet som helt tredimensionellt ljud via världens ljudutgång för ljudeffekter, med volymen begränsad till 0 till 1. Spelet ställer in prioritet och spatialisering på samma sätt som för världens eller propens övriga ljud, beroende på vilken typ av skript som spelade upp klippet. En `AudioSource` som ett världsskript lägger till med `AddComponent` kopplas också till världens ljudutgång för ljudeffekter.

Följande världsskript styr en global shaderegenskap som alla material i världen kan läsa som `_CCKPulse`:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GlobalPulse : WasmBehaviour
{
    int pulseId;

    void Start()
    {
        // Only ids from Shader.PropertyToID for names starting with _CCK, _AudioTexture or _Udon are accepted.
        pulseId = Shader.PropertyToID("_CCKPulse");
    }

    void Update()
    {
        Shader.SetGlobalFloat(pulseId, Mathf.Sin(Time.time) * 0.5f + 0.5f);
    }
}
```

## Återställning när världen tas ur minnet [#what-resets-when-the-world-unloads]

När spelaren lämnar världen återställer spelet det gemensamma tillståndet så att det inte påverkar nästa värld. `Time.timeScale` återgår till 1, gravitationen till `(0, -9.81, 0)` i både 3D och 2D och alla kollisionsmasker för 2D-lager till samtliga lager. Skuggavståndet återgår till 50 med fyra skuggkaskader och delningsvärdena som används som standard. Globala shaderegenskaper som skripten har skrivit rensas, tillfälliga renderingstexturer som ännu inte har frigjorts frigörs och NavMesh-data, länkar och agentinställningar som skripten har lagt till tas bort. Den lokala spelarens rörelseinställningar återställs också, se [LocalPlayer.CharacterController](character-controller.md). Så länge världen är inläst återställs ingenting automatiskt, så skriptet behöver återställa inställningarna när ett skriptstyrt moment är över.

## Insignaler [#input]

`UnityEngine.Input` (`GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` och övriga medlemmar) fungerar bara i världsskript. I den aktuella spelbuilden blockeras aldrig dessa insignaler, så en tangent som spelaren trycker på medan en meny används når även skriptet. Om det spelar roll behöver skriptet ignorera tangenttryckningar när det egna gränssnittet inte används. `Input` ger inga användbara insignaler från VR-handkontroller och finns över huvud taget inte i props eller avatarer, så [CVR:s insignaler](cvr-input.md) är oftast ett bättre val.

## Namn från Unity 2022 [#unity-2022-names]

CCK:s WASM-modul bygger på Unity 2022, medan spelet kör Unity 6, där flera medlemmar har bytt namn. Skriptet måste använda namnen från Unity 2022, som spelet kopplar till motsvarande medlemmar i Unity 6. De fungerar i världar och props enligt de vanliga reglerna för eget innehåll och kastar undantag i avatarer precis som alla medlemmar med åtkomstkontroll.

| Namn i skriptet | Motsvarande medlem i spelet |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag` och motsvarande på `Rigidbody2D`, `AreaEffector2D` och `PointEffector2D` | `linearDamping`, `angularDamping` |
| `PhysicMaterial`, dess konstruktorer och alla egenskaper | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (bara läsning) | `Physics2D.bounceThreshold` |

Även följande medlemmar fungerar med sina namn från 2022: `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` och `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` och `GetPhysicsShapePointCount`, `Physics.BakeMesh`, läsmetoderna på `Physics` och `Physics2D` för `autoSyncTransforms`, fysiktesterna i `Physics2D` med namnen `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, `RaycastNonAlloc` och `GetRayIntersectionNonAlloc`, `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` och `valid`, `NavMeshLink.costModifier` (ett `int` i skriptet), konstruktorn för `GlobalKeyword`, `Create`, `name` och `ToString` samt metoderna på `CommandBuffer` som tar emot ett sådant shadernyckelord, medlemmarna i `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` och `TMP_CharacterInfo`, som `TMP_Text.enableWordWrapping` och `enableKerning`, samt överlagringarna `TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` och `BaseMeshEffect.ModifyMesh(Mesh)`.

| Situation | Följd |
| --- | --- |
| Skriptet använder ett namn från Unity 6, som `linearVelocity`, `linearDamping`, `textWrappingMode` eller `PhysicsMaterial` | Bygget misslyckas eftersom modulen saknar motsvarande medlem |
| `Object.GetInstanceID`, läsmetoderna i `TMP_Asset` för `hashCode`, `instanceID` och `materialHashCode`, `TMP_FontAsset.version` eller `TMP_SpriteAsset.version` på annat innehåll | Kastar undantag eftersom dessa läsningar kräver eget innehåll. Jämför objekten med `==` eller använd `GetHashCode()` i stället |
| `TMP_TextInfo.Clear` eller `ClearLineInfo` | Körs utan att något rensas |

## Vidare läsning [#related]

[Bindningsöversikten](bindings-surface.mdx) listar alla typer och medlemmar med bindningar, [API:er som saknas](not-exposed.md) beskriver det som saknas och [CVR-API](cvr-bindings.md) dokumenterar ChilloutVR:s egna typer.
