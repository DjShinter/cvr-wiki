---
title: Saklaw ng mga Binding ng UnityEngine
description: Pagbuo at pagpapangalan ng mga binding ng Unity at TMPro, mga binding na para lamang sa world, at mga limitasyong ipinapatupad ng pagsusuri ng access at ng mga guard.
tags: [wasm, api, unity]
sourceHash: "5b05b72aa3d9"
---

Dumadaan sa awtomatikong binuong binder ang bawat tawag ng script sa isang type ng Unity. May tig-isang class na `<Type>Links` ang bawat type na may binding, at ginagamit ang mga method nitong `BindWorld` at `BindProp` upang magrehistro ng mga binding sa dalawang magkahiwalay na linker. Humigit-kumulang 7,100 Unity function ang magagamit ng mga script sa world, at 6,770 naman sa avatar at prop. Sa world lamang magagamit ang mga function para sa paggawa ng object, pagbabago ng global na state, GPU compute at direktang pag-render. Sinusuri ang saklaw sa bawat tawag. Ang mga tawag na mas mapanganib ay dumadaan din sa mga guard class, na nag-aayos ng mga value ayon sa limitasyon o tumatanggi sa mga ito.

Nasa [Saklaw ng mga Binding](bindings-surface.mdx) ang buong listahan ng mga type na may binding. Dito inilalarawan kung paano gumagana ang mga binding na iyon.

## Lokasyon ng mga binder [#where-the-binders-live]

| Lokasyon | Namespace (lahat ay nasa `Assembly-CSharp.dll`) | Nilalaman |
| --- | --- | --- |
| CCK at laro | `WasmScripting.Bindings.<Namespace>` (halimbawa, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Tig-isang awtomatikong binuong binder para sa bawat type |
| CCK at laro | `WasmScripting.Bindings.Manual` | Mga binder na isinulat nang mano-mano (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`) |
| CCK at laro | `WasmScripting` | Mga guard class |
| Sa laro lamang | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Mga import para sa compatibility sa Unity 2022 na nakarehistro sa parehong linker |

Tinatawag ng `WasmScripting.Bindings.RegisterBindings` ang bawat binder, at nakasaad sa header nito na awtomatiko itong binuo. May sariling kopya ang CCK upang makapagpatakbo ng mga script sa test mode ng editor, at kopya ng laro ang ginagamit ng client.

## Mga import module at pangalan ng function [#import-modules-and-names]

Tinutukoy ang mga binding ng Unity sa mga WASM import module na kapangalan ng kani-kanilang .NET namespace.

| Import module | Bilang ng mga function (world linker) |
| --- | --- |
| `UnityEngine` | Humigit-kumulang 5,200 |
| `TMPro` | 639 |
| `UnityEngine.UI` | 559 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 224 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

Saklaw ng mga bilang na ito ang mga function na awtomatikong binuo sa build ng laro, kabilang ang [mga import para sa compatibility](#compatibility-imports). May ilan pang idinaragdag ang mga binder na isinulat nang mano-mano (`Debug_fn_Log_1`, `Object_fn_Instantiate_1`, ...).

Nakaayos ang mga pangalan ng function ayon sa pattern na `<Type>_<kind>_<Member>_<overload>`.

| Uri | Halimbawa | Kahulugan |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Getter ng property |
| `set` | `Transform_set_position_1` | Setter ng property |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Method na may hulaping tumutukoy sa numero ng overload |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Constructor |

Kapag nakapaloob sa isa pang type ang isang type, may underscore sa bahagi ng pangalan na tumutukoy sa type (`ParticleSystem_MainModule_get_duration_1`). Hindi na kailangang isulat ang mga pangalang ito sa script dahil inilalantad na ng guest runtime na dina-download ng CCK (module 0.0.86) ang mga function sa karaniwang Unity API.

## Mga linker para sa world at prop [#two-linkers]

Isang beses lang sa bawat session binubuo ng `BindingManager` ang mga linker.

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

Sa `BindProp`, limitado ang mga tawag sa `RegisterBindings.RegisterProp` at sa mga binder na isinulat nang mano-mano at ginagamit ng dalawang linker. Sa `WasmManager.WorldLinker` nagli-link ang content ng world, samantalang sa `WasmManager.PropLinker` parehong nagli-link ang avatar at prop (`WasmScriptingBridge`). Walang hiwalay na saklaw ng API para sa avatar, kaya pareho ang magagamit na mga function ng mga script sa avatar at prop.

Nakakapag-load ang module kahit may function na wala sa linker. Bago gumawa ng instance, nilalagyan ng `WasmVM` ng stub na nagbabalik ng mga zero ang bawat import na walang katugmang binding. Kaya kung tumawag ang script sa prop ng function na para lamang sa world, `0`, `false`, struct na puro zero o walang lamang string ang ibinabalik, at walang exception. Kung object ang inaasahang resulta, handle na `0` ang ibinabalik. Dahil tanging `-1` ang tumutukoy sa null, bina-wrap ng module ang handle bilang object na hindi null, bagaman iba ito sa hiniling na object. Kung maaari ring tumakbo sa prop ang code na ginagamit sa iba't ibang uri ng content, suriin muna ang uri ng content bago umasa sa tawag na para lamang sa world.

## Mga type na para lamang sa world [#world-only-types]

Walang laman ang `BindProp` sa pitong binder, para sa mga type na `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` at `AvatarBuilder`. Para lamang din sa world ang mga binding na isinulat nang mano-mano para sa `GraphicsBuffer.SetData` / `GetData`. Iisang set ng mga function ang inirerehistro ng binder para sa compatibility sa dalawang linker, kaya magagamit muli sa prop ang dalawang member ng mga type na ito. Ang mga ito ay ang overload ng `Graphics.DrawMeshInstanced` na may labindalawang argument (ang nagtatapos sa `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`) at ang `RenderParams.lightProbeProxyVolume`. Kapag tinawag sa prop ang overload na iyon ng `DrawMeshInstanced`, kailangang nasa mismong content na nagpapatakbo ng script ang mesh, material, property block, camera at probe volume, o null ang mga value ng mga ito. Sa prop, sa stub napupunta ang lahat ng iba pang tawag sa `Graphics` at ang bawat constructor ng `RenderParams`.

## Mga member na para lamang sa world [#world-only-members]

May mga member na hindi isinasama sa prop linker kahit magagamit sa dalawang linker ang binder ng mga ito. Kabilang dito ang mga member para sa paggawa ng object, pagbabago ng global na state at direktang pag-render.

| Kategorya | Mga member |
| --- | --- |
| Paggawa ng object | `Object.Instantiate` (lahat ng apat na overload) at `GameObject.AddComponent` (binding na isinulat nang mano-mano, `BindWorldOnly`) |
| Paggawa ng object | Mga constructor para sa `GameObject`, `Material`, `Mesh`, `Texture2D` (lahat ng overload maliban sa `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams`. Idinaragdag ng binder para sa compatibility ang `new PhysicMaterial(...)` at ang constructor ng `Texture2D` na may walong argument sa parehong linker, kaya magagamit ang dalawa sa prop. |
| Paggawa ng object | Mga factory method, kabilang ang `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` / `ReleaseTemporary`, `Texture2D.PackTextures` at `Collider2D.CreateMesh` |
| Global na state | Lahat ng setter ng `RenderSettings` (fog, ambient lighting, skybox, araw at mga repleksiyon) |
| Global na state | `Shader.SetGlobal*` |
| Global na state | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Global na state | `Time.timeScale`, `Random.InitState` |
| Global na state | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Global na state | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Global na state | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Global na state | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Direktang pag-render | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` at mga kaugnay na method ng `AddCommandBuffer` / `RemoveCommandBuffer` |
| Direktang pag-render | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Direktang pag-render | `Texture2D.ReadPixels` |

Mababasa pa rin sa anumang uri ng content ang mga property na ito (halimbawa, `RenderSettings.fogColor` o `Time.timeScale`), bagaman sa world lamang puwedeng magsulat sa mga ito.

## Pagsusuri ng access [#access-checks]

Bago gumamit ng Unity API, hinahanap muna ng bawat awtomatikong binuong function ang mga object na kaugnay ng mga handle nito at saka tinatawag ang `CheckAccess`. Ganito ang pagsusuri bago magtakda ng posisyon.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Wala nang argument para sa uri ng content dahil sa linker pa lamang natutukoy na kung aling function ang matatawag ng script. Dalawang bagay ang inihahambing sa pagsusuri.

| Bahaging sinusuri | Mga posibleng value |
| --- | --- |
| Saklaw ng bawat handle na ginagamit sa tawag | `Self` (nasa mismong content na nagpapatakbo ng script), `ExternalContent` (anumang iba pa sa scene, kabilang ang mga object ng CVR), o `None` (mga prefab asset na hindi kailanman maa-access) |
| May-ari ng script na tumatakbo | `Self` o `Other` sa prop, `Any` sa world |

Narito ang mga mask na ginagamit ng mga awtomatikong binuong binder.

| Uri ng member | Mask ng saklaw | Epekto |
| --- | --- | --- |
| Mga getter at read-only na method | `Self` o `ExternalContent` | Mababasa ang anumang nasa scene, kabilang ang mga manlalaro at mga object ng laro mismo. Hindi kasama ang mga prefab asset. |
| Mga setter at method na nagbabago ng state | `Self` | Mga object lamang sa loob ng content na nagpapatakbo ng script ang maaaring baguhin. Saklaw din ng pagsusuri ang mga object na ipinapasa bilang argument. |
| Mga static na member | `Self` o `Self` / `ExternalContent` | Dahil ipinapasa bilang `Any` ang saklaw ng target, laging pumapasa ang pagsusuri ng saklaw at ang pagsusuri na lamang sa may-ari ang may bisa. |

Ipinapasa ng bawat awtomatikong binuong binder ang `Any` bilang mask ng may-ari. Sa build na ito ng laro, kinikilala lamang ng `CVRScriptContext` ang `CVRSpawnable` (prop) at `CVRWorld` (world), kaya `None` ang context ng may-ari para sa root ng avatar. Kahit `Any` ang mask ng may-ari, bumabagsak sa pagsusuri ang naturang context, kaya tinatanggihan ang bawat tawag sa Unity mula sa script ng avatar kapag dumaraan ito sa `CheckAccess`. Nasa [Mga Pahintulot](../permissions.md) ang mga detalye.

Kapag hindi pumasa ang tawag sa pagsusuri, naglalabas ang binding ng `WasmAccessDeniedException` sa guest, na may mensaheng gaya ng `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Naglalabas din ang bawat binding ng `InvalidOperationException` kapag tinawag mula sa thread na iba sa main thread.

### Mga object na ibinabalik ng mga raycast at overlap [#objects-returned-by-raycasts-and-overlaps]

Maaaring magbalik ang `Physics.Raycast`, `OverlapSphere` at iba pang query ng mga collider ng manlalaro, avatar, ibang prop o ng laro mismo. Itinatakda ng `WasmScripting.WasmAccessManager.GetWrappedObjectScope` ang saklaw ng bawat object na umiiral pa sa scene bilang `Self` (nasa mismong content na nagpapatakbo ng script) o `ExternalContent` (anumang iba pa, kabilang ang mga object na may tag na `ABI_INTERNAL_OBJECT`). Dahil dito, sa kasalukuyang build ng laro ay pumapasa sa pagsusuri ang pagbasa sa `transform`, `gameObject`, `parent` o `position` ng ganitong collider. Nakadeklara rin sa enum ng laro ang `GameInternal`, bagaman hindi ito itinatalaga sa anumang object.

Naglalabas ng exception ang tawag kung `None` ang saklaw ng handle (prefab asset), kung na-destroy ang object matapos makuha ang handle (`WasmInvalidHandleException` dahil lipas na ang handle), o kung tumawag ng setter sa object (kailangan ang saklaw na `Self`). Bilang mabilis na pag-iingat sa tatlong sitwasyong ito, suriin ang saklaw gamit ang `WasmUtils.GetScopeContext(obj)` bago sundan ang hierarchy ng object na tinamaan ng query. Nasa [Gabay sa Pag-script ng Prop](../prop-scripting.md#raycasting-from-a-prop) ang mga detalye.

## Mga guard [#guards]

Idinadaan ang ilang tawag sa mga guard class bago makarating sa Unity. Kabilang dito ang `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` at `WasmScripting.WasmInputGate`, na may mga katumbas na kopya sa sariling namespace na `WasmScripting` ng CCK (Assembly-CSharp.dll).

| Guard | Mga tuntuning ipinapatupad |
| --- | --- |
| `WasmTextureGuards` | Tinatanggihan ng mga constructor ng texture at ng `RenderTexture.GetTemporary` ang anumang sukat na lampas sa 16384 o texture na mas malaki sa 1 GiB. Kapag gumawa ng texture nang walang initialization (`createUninitialized: true`), naglalabas ng exception. Sa pag-unload ng world, nire-release ang mga pansamantalang texture na hindi pa nire-release ng script. |
| `WasmShaderGuards` | Tumatanggap lamang ang `Shader.SetGlobal*` ng ID na galing sa `Shader.PropertyToID` para sa pangalang nagsisimula sa `_CCK`, `_AudioTexture` o `_Udon`. Nire-reset sa pag-unload ng world ang mga global na value na binago. |
| `WasmGlobalStateGuards` | Kailangang finite at hindi lalampas sa 1000 ang magnitude ng gravity. Nililimitahan sa 0..10000 ang shadow distance at sa 0..1 ang mga cascade split, habang kailangang nasa 0..31 ang mga index ng layer at area. Sinusubaybayan ang data, mga link at mga setting ng agent na idinaragdag ng mga script sa NavMesh, kaya ang mga setting lamang na ginawa ng world na ito ang inaalis ng `RemoveSettings`. |
| `WasmEngineGuards` | Kapag may isinulat sa `Light.cullingMask`, inaalis sa value ang mga layer 13 hanggang 15 (mask na `57344`). Kailangan ng `AudioClip.Create` ng 1 hanggang 8 channel, 1000 hanggang 192000 Hz at hanggang 48,000,000 sample sa kabuuan. Idinadaan ng `AudioSource.PlayClipAtPoint` at `GameObject.AddComponent<AudioSource>` ang output sa audio mixer group ng world. Inaalis din ng `Destroy` ang object sa listahan ng mga object na lilinisin para sa content. |
| `WasmInputGate` | Kapag hinaharang ng CVR ang input, halimbawa kung nasa menu ang focus, ang pagbasa sa `Input` ay nagbabalik ng `0`, `false` o walang lamang string. |

Sa pag-unload ng world, nire-reset ng `WasmGlobalStateGuards.RestoreAll` ang global na state. Itinatakda nitong muli ang `Time.timeScale = 1`, ibinabalik ang gravity sa `(0, -9.81, 0)` at nire-reset ang lahat ng 2D layer collision mask, ang shadow distance at ang mga cascade. Isinasagawa rin nito ang paglilinis ng shader, texture at NavMesh na inilarawan sa itaas.

## Mga import para sa compatibility [#compatibility-imports]

Binuo ang CCK WASM module para sa Unity 2022, samantalang sa Unity 6 tumatakbo ang laro. Sa Unity 6, nagbago ang pangalan o signature ng ilan sa mga member na iyon. Bilang huling hakbang, parehong tinatawag ng `RegisterBindings.RegisterWorld` at `RegisterBindings.RegisterProp` ang `WasmScripting.Bindings.Legacy2022.Legacy2022Links.Register`. Sa pagpaparehistrong ito, maaaring palitan ng bagong binding ang nakarehistro nang binding na may parehong pangalan. Iisang set ng 134 na function ang nairerehistro sa world linker at prop linker. Sa laro lamang kasama ang binder na ito. Pareho itong inirerehistro ng mga build na public-scripting at public-nightly.

Karamihan sa mga function na ito ay nagbibigay ng binding para sa mga import na walang depinisyon sa alinmang binder ng Unity 6. Ipinapasa ng mga ito ang tawag sa member na nagbago ng pangalan.

| Pangalan sa CCK module | Member na tinatawag ng laro |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag` (nasa `Rigidbody2D`, `AreaEffector2D` at `PointEffector2D` din) | `linearDamping`, `angularDamping` |
| `PhysicMaterial` (mga constructor at lahat ng property) | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (para sa pagbasa lamang) | `Physics2D.bounceThreshold` |

Tinatawag ng iba pang function ang member na may parehong pangalan. Kabilang dito ang `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` at `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` at `GetPhysicsShapePointCount`, `Physics.BakeMesh`, at ang mga getter na `autoSyncTransforms` ng `Physics` at `Physics2D`. Kasama rin ang mga cast ng `Physics2D` na `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc` at `LinecastNonAlloc`, pati ang apat na overload ng `RaycastNonAlloc` at dalawang overload ng `GetRayIntersectionNonAlloc`. Saklaw din nito ang `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` at `valid`, mga member ng `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` at `TMP_CharacterInfo`, at ilang overload (`TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, ang constructor ng `Texture2D` na may walong argument, at `BaseMeshEffect.ModifyMesh(Mesh)`). May binding ang `TMP_TextInfo.Clear` at `ClearLineInfo`, pero pagsusuri lamang ng access ang ginagawa ng mga ito at wala silang binubura.

Pinapalitan ng siyam na function ang mga binding na nakarehistro na mula sa mga awtomatikong binuong binder dahil ibang signature ang ginagamit ng module sa pagtawag sa mga ito. Kabilang dito ang `NavMeshLink.costModifier` (buong bilang sa module, float sa Unity 6), ang mga overload ng `EnableKeyword`, `DisableKeyword` at `SetKeyword` ng `CommandBuffer` na tumatanggap ng `GlobalKeyword`, pati ang constructor ng `GlobalKeyword` at ang mga member nitong `Create`, `name` at `ToString`. Handle ang `GlobalKeyword` sa module, kaya handle din ang tinatanggap ng mga bersiyon para sa compatibility.

Ginagamit ng bawat function para sa compatibility ang `Any` bilang mask ng may-ari at ang mga karaniwang mask ng saklaw. Tumatanggap ang karamihan sa mga getter ng target na nasa `Self` o `ExternalContent`. Kailangan naman ng mga setter at method na nagbabago ng state ang `Self`. Kailangan din ang `Self` sa ilang pagbasa na mas mahigpit ang pagsusuri, kabilang ang `Object.GetInstanceID`, ang mga getter na `hashCode`, `instanceID` at `materialHashCode` ng `TMP_Asset`, at ang `TMP_FontAsset.version` at `TMP_SpriteAsset.version`. Kaya naglalabas ng exception ang `GetInstanceID` kapag tinawag sa object ng ibang manlalaro o ng ibang prop. Sa avatar, naglalabas ng exception ang lahat ng function na ito, gaya ng ibang tawag na dumaraan sa pagsusuri ng access.

## Mga kaugnay na pahina [#related]

Nakalista sa [Saklaw ng mga Binding](bindings-surface.mdx) ang lahat ng type na may binding, na may marka sa mga para lamang sa world. Tinatalakay sa [Mga API na Hindi Available](not-exposed.md) ang mga walang binding. Nasa [Mga Pahintulot](../permissions.md) ang buong tuntunin sa saklaw at may-ari, at nasa [Mga Host Function ng CVR](cvr-bindings.md) ang reperensiya para sa import module na `CVR`.
