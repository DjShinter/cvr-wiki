---
title: Saklaw ng UnityEngine
description: "Unity API sa WASM script sa ChilloutVR: mga member para lang sa world, safety limit sa texture, shader, physics at audio, at mga pangalan sa Unity 2022."
tags: [wasm, api, unity]
sourceHash: "0dd4bb909fad"
---

Ginagamit ng script ang karaniwang Unity API: `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables` at `UnityEngine.EventSystems`. Karamihan dito ay gumagana gaya sa Unity. Inilalarawan sa pahinang ito ang mga pagkakaiba: kung kaninong mga object ang puwedeng baguhin, kung ano ang para lamang sa world script, ang mga limitasyon ng laro sa ilang tawag at ang mga lumang pangalan sa Unity na kailangang gamitin. Nakalista sa [Saklaw ng mga Binding](bindings-surface.mdx) ang bawat naka-bind na member, at may sariling pahina ang bawat type sa [Reperensiya ng mga type](/wasm/api/types/).

## Pagbasa at pagbabago ng mga object [#reading-and-changing-objects]

Tinatanggap ng mga member para sa pagbasa (mga getter at method na nagbabalik lamang ng value) ang sariling content at ibang content sa scene. Para sa mga member na may binabago (mga setter at method gaya ng `SetActive`, `AddForce` o `Play`), kailangang sariling content ang target. Sinusuri rin sa parehong paraan ang ipinapasang object, kaya sa `renderer.sharedMaterial = material`, kailangang parehong nasa sariling content ang renderer at material. Walang target ang mga static na member gaya ng `Physics.Raycast`, `Time.time` o `Camera.main` at gumagana ang mga ito sa lahat ng world at prop script. Nakasaad sa [Reperensiya ng API](index.md#your-own-content) kung ano ang itinuturing na sariling content.

Itinuturing na sariling content ang mga asset na nire-reference ng script mula sa mga field nito (mga material, mesh, texture at audio clip). Ang asset na binasa mula sa ibang object ay kabilang sa content ng object na iyon. Halimbawa, ibang content ang material na binasa mula sa renderer ng ibang prop, kaya mababasa ang mga property nito pero hindi mababago o mai-assign sa sariling mga renderer.

Nagti-throw ng exception ang tinanggihang tawag na may mensaheng gaya ng `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Sa mga avatar script, nagti-throw ng exception ang bawat member na may pagsusuri ng access sa kasalukuyang build ng laro, pati ang mga pagbasa. Ang `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` at `Object.GetHashCode` lamang ang gumagana roon.

### Mga object na ibinabalik ng mga raycast at overlap [#objects-returned-by-raycasts-and-overlaps]

Puwedeng magbalik ang `Physics.Raycast`, `OverlapSphere` at iba pang query ng mga collider ng manlalaro, avatar, ibang prop at ng laro mismo. Mababasa ang `transform`, `gameObject`, `parent` o `position` ng ganitong collider kahit kanino pa ito kabilang. Nagti-throw ng exception ang tawag dito kapag sinubukang baguhin ito (ibang content ito) at kapag na-destroy na ang object mula noong ginawa ang query. Suriin ang `WasmUtils.GetScopeContext(hit.collider)` bago baguhin ang anumang tinamaan. May detalyadong halimbawa ng raycast sa [Gabay sa pag-script para sa mga prop](../prop-scripting.md).

## Mga type na para lamang sa world [#world-only-types]

Sa world script lamang gumagana ang bawat member ng mga type na ito. Nako-compile ang mga ito sa prop at avatar pero walang epekto.

| Uri | Gamit |
| --- | --- |
| `Input` | Pagbasa ng keyboard, mouse at button (tingnan ang [Input](#input)) |
| `ComputeBuffer`, `ComputeShader`, `GraphicsBuffer` | Mga GPU buffer at compute dispatch, kabilang ang `GraphicsBuffer.SetData` at `GetData` |
| `AvatarBuilder` | `BuildHumanAvatar` at `BuildGenericAvatar` |
| `Graphics` | Direktang pag-draw at `Blit`. May isang overload na magagamit din sa prop: ang `DrawMeshInstanced` na may labindalawang argument at nagtatapos sa `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`. Sa prop, kailangang sariling content o `null` ang mesh, material, property block, camera at probe volume |
| `RenderParams` | Lahat ng constructor at property maliban sa `lightProbeProxyVolume`, na magagamit sa prop |

## Mga member na para lamang sa world [#world-only-members]

Sa world script lamang gumagana ang mga member na ito ng mga type na magagamit din sa ibang content. Gumagawa ang mga ito ng mga object, nagbabago ng state na pinagsasaluhan ng buong instance o direktang nagre-render. Nako-compile ang mga ito sa prop at avatar pero walang epekto.

| Kategorya | Mga member |
| --- | --- |
| Paggawa ng object | `Object.Instantiate` (lahat ng overload) at `GameObject.AddComponent` |
| Paggawa ng object | Mga constructor ng `GameObject`, `Material`, `Mesh`, `Texture2D` (lahat ng overload maliban sa `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams` |
| Paggawa ng object | `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` at `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Shared na state | Lahat ng setter ng `RenderSettings` (fog, ambient light, skybox, araw, mga repleksiyon) |
| Shared na state | `Shader.SetGlobal*` |
| Shared na state | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Shared na state | `Time.timeScale`, `Random.InitState` |
| Shared na state | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Shared na state | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation` at ang setter ng `avoidancePredictionTime` |
| Shared na state | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Shared na state | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Direktang pag-render | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom`, at `AddCommandBuffer`, `AddCommandBufferAsync`, `RemoveCommandBuffer`, `RemoveCommandBuffers`, `GetCommandBuffers` |
| Direktang pag-render | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Direktang pag-render | `Texture2D.ReadPixels` |
| Mga setting ng audio | Mga setter ng `AudioSource.priority` at `AudioSource.spatialize` |

Mababasa pa rin sa prop ang mga property na iyon, halimbawa ang `RenderSettings.fogColor`, `Time.timeScale` o `AudioSource.priority`. Ang pagsusulat lamang ng value ang para sa world. Dalawang member na gumagamit ng lumang pangalan sa Unity 2022 ang gumagana sa prop kahit para lamang sa world ang kanilang kategorya: ang `new PhysicMaterial(...)` at ang constructor ng `Texture2D` na may walong argument. Gumagana rin sa prop ang mga constructor ng value gaya ng `new MaterialPropertyBlock()`, `new Gradient()` o `new Keyframe(...)`.

Walang epekto ang `AudioSource.SetSpatializerFloat` sa anumang uri ng content at nagbabalik ito ng `false` (tingnan ang [Mga API na Hindi Available](not-exposed.md#in-the-module-but-not-callable)).

## Mga limitasyon at tuntunin sa kaligtasan [#limits-and-safety-rules]

Sinusuri o nililimitahan ng laro sa range ang ilang tawag. Kung labas sa limitasyon ang mga value, nagti-throw ng exception ang tawag na may nakasaad na mensahe (nire-record ito ng laro sa log bilang `InvalidOperationException`), o nililimitahan ang value sa range nang walang mensahe.

| Bahagi | Tuntunin | Kapag lumampas sa limitasyon |
| --- | --- | --- |
| Laki ng texture | Lapad, taas at lalim mula 1 hanggang 16384, hanggang 1 GiB bawat texture o render texture (kasama ang mip chain) | Nagti-throw ng exception na `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...`, o para sa render texture, `RenderTexture size is too large: ...` |
| Mga texture na hindi na-initialize | Tinatanggihan ang `createUninitialized: true` | Nagti-throw ng exception na `Uninitialized texture creation is not allowed ...` |
| Mga global na property ng shader | ID lamang ang tinatanggap ng `Shader.SetGlobal*` mula sa `Shader.PropertyToID` para sa pangalang nagsisimula sa `_CCK`, `_AudioTexture` o `_Udon`. Ang mga overload na gumagamit ng ID lamang ang umiiral | Nagti-throw ng exception na `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Gravity | Kailangang finite ang `Physics.gravity` at `Physics2D.gravity` at hanggang 1000 ang magnitude | Nagti-throw ng exception na `Physics.gravity magnitude is capped at 1000.` o `Physics.gravity must be a finite number.` (`Physics2D.gravity magnitude is capped at 1000.` at `Physics2D.gravity must be a finite number.` para sa `Physics2D.gravity`) |
| Mga shadow | Nililimitahan ang `QualitySettings.shadowDistance` sa range na 0 hanggang 10000, at ang mga cascade split sa 0 hanggang 1 | Nililimitahan sa range |
| Mga layer at area | Mga layer ng `Physics2D.SetLayerCollisionMask` at mga area ng `NavMesh.SetAreaCost` mula 0 hanggang 31 | Nagti-throw ng exception na `Layer index must be 0..31.` o `Area index must be 0..31.` |
| NavMesh | Nililimitahan ang `NavMesh.avoidancePredictionTime` sa 0 hanggang 60. Ang mga setting lamang ng agent na ginawa ng sariling world ang inaalis ng `NavMesh.RemoveSettings` | Nililimitahan sa range, o nagti-throw ng exception na `Only agent settings created by this world's scripts can be removed.` |
| Mga light | Inaalis sa `Light.cullingMask` ang mga layer na 13, 14 at 15, na nakalaan sa laro | Kine-clear ang mga bit na iyon |
| Mga audio clip | Kailangan ng `AudioClip.Create` ng 1 hanggang 8 channel, 1000 hanggang 192000 Hz at hanggang 48,000,000 sample sa lahat ng channel | Nagti-throw ng exception na `AudioClip.Create: invalid length/channels/frequency.` o `... clip is too large to be created at runtime.` |

Pino-play ng `AudioSource.PlayClipAtPoint` ang clip bilang ganap na 3D audio, na may volume na limitado sa 0 hanggang 1, sa output para sa sound effects ng world. Sine-set up ito ng laro gaya ng sarili nitong world audio o prop audio (priority at spatialization), depende sa uri ng script na nag-play nito. Sa output din para sa sound effects ng world napupunta ang `AudioSource` na idinagdag ng world script gamit ang `AddComponent`.

Kinokontrol ng world script na ito ang isang global na property ng shader na mababasa ng anumang material sa world bilang `_CCKPulse`.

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

## Mga nire-reset kapag na-unload ang world [#what-resets-when-the-world-unloads]

Kapag umalis ang manlalaro sa world, ibinabalik ng laro ang shared na state upang walang madala sa susunod na world. Bumabalik sa 1 ang `Time.timeScale`, sa `(0, -9.81, 0)` ang gravity sa 3D at 2D, sa lahat ng layer ang bawat 2D layer collision mask, at sa 50 ang shadow distance na may apat na cascade at mga default na split. Kine-clear ang mga global na property ng shader na isinulat ng mga script, nire-release ang mga pansamantalang render texture na hindi na-release, at inaalis ang mga data, link at setting ng agent ng NavMesh na idinagdag ng mga script. Nire-reset din ang mga setting ng paggalaw ng lokal na manlalaro, tingnan ang [LocalPlayer.CharacterController](character-controller.md). Walang awtomatikong nare-reset sa loob ng world, kaya kailangang ibalik sa code ang mga setting kapag natapos ang bahaging kontrolado ng script.

## Input [#input]

Sa world script lamang gumagana ang `UnityEngine.Input` (`GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` at iba pa). Sa kasalukuyang build ng laro, walang humaharang sa mga pagbasang ito, kaya natatanggap din ng script ang key na pinipindot ng manlalaro habang gumagamit ng menu. Kung mahalaga ito, huwag pansinin sa code ang mga key habang hindi ginagamit ang sariling UI. Walang kapaki-pakinabang na impormasyon tungkol sa VR controller ang `Input`, at wala ito sa prop at avatar, kaya karaniwang mas angkop ang [CVR Input](cvr-input.md).

## Mga pangalan sa Unity 2022 [#unity-2022-names]

Mula sa Unity 2022 ginawa ang WASM module ng CCK, samantalang Unity 6 ang ginagamit ng laro, kung saan pinalitan ang pangalan ng ilang member. Kailangang gamitin sa script ang mga pangalan sa Unity 2022, at ipinapasa ng laro ang mga tawag sa mga member ng Unity 6. Gumagana ang mga ito sa world at prop ayon sa karaniwang mga tuntunin sa sariling content, at nagti-throw ng exception sa avatar gaya ng bawat member na may pagsusuri ng access.

| Pangalang isinusulat | Kinokontrol sa laro |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag`, at ang mga katumbas sa `Rigidbody2D`, `AreaEffector2D` at `PointEffector2D` | `linearDamping`, `angularDamping` |
| `PhysicMaterial`, mga constructor nito at bawat property | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (read-only) | `Physics2D.bounceThreshold` |

Gumagana rin ang mga sumusunod sa anyo ng Unity 2022: `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` at `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` at `GetPhysicsShapePointCount`, `Physics.BakeMesh`, mga getter ng `Physics` at `Physics2D` na `autoSyncTransforms`, mga cast ng `Physics2D` na `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, `RaycastNonAlloc` at `GetRayIntersectionNonAlloc`, `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` at `valid`, `NavMeshLink.costModifier` (isang `int` sa script), ang constructor ng `GlobalKeyword`, `Create`, `name` at `ToString` at ang mga keyword method ng `CommandBuffer` na tumatanggap nito, mga member ng `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` at `TMP_CharacterInfo` gaya ng `TMP_Text.enableWordWrapping` at `enableKerning`, at ang mga overload na `TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` at `BaseMeshEffect.ModifyMesh(Mesh)`.

| Sitwasyon | Resulta |
| --- | --- |
| Paggamit ng pangalan sa Unity 6 gaya ng `linearVelocity`, `linearDamping`, `textWrappingMode` o `PhysicsMaterial` | Nabibigo ang pag-build dahil walang ganoong member ang module |
| `Object.GetInstanceID`, mga getter ng `TMP_Asset` na `hashCode`, `instanceID` at `materialHashCode`, `TMP_FontAsset.version` o `TMP_SpriteAsset.version` sa ibang content | Nagti-throw ng exception dahil kailangan ng mga pagbasang ito ang sariling content. Ihambing ang mga object gamit ang `==` o gamitin ang `GetHashCode()` |
| `TMP_TextInfo.Clear` o `ClearLineInfo` | Tumatakbo pero walang kine-clear |

## Mga kaugnay na pahina [#related]

Nakalista sa [Saklaw ng mga Binding](bindings-surface.mdx) ang bawat naka-bind na type at member, inilalarawan sa [Mga API na Hindi Available](not-exposed.md) ang mga kulang, at nasa [CVR API](cvr-bindings.md) ang dokumentasyon ng mga type ng ChilloutVR.
