---
title: Saklaw ng mga Binding ng UnityEngine
description: Paano ginagawa at pinapangalanan ng laro ang mga binding ng Unity at TMPro, alin ang para lang sa world, at paano nililimitahan ang mga ito ng pagsusuri ng access at mga guard.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

Kapag gumamit ang script mo ng type ng Unity, dumadaan ang tawag sa isang binder na awtomatikong ginawa. Ang bawat type na may binding ay may isang class na `<Type>Links` na may mga method na `BindWorld` at `BindProp`, na nakarehistro sa dalawang magkahiwalay na linker. May humigit-kumulang 6,970 Unity function na magagamit ng mga world script, at 6,640 naman ng mga avatar at prop script. Para lang sa world ang paggawa ng object, pagbabago ng global na state, GPU compute at direktang pag-render. Sinusuri ang saklaw sa bawat tawag, at ang mga tawag na mas delikado ay dumadaan din sa mga guard class na naglilimita ng value sa range o tumatanggi rito.

Nasa [Saklaw ng mga Binding](bindings-surface.mdx) ang buong listahan ng mga type na may binding. Dito mo makikita kung paano gumagana ang mga binding na iyon.

## Nasaan ang mga binder

| Nasaan | Namespace (lahat nasa `Assembly-CSharp.dll`) | Nilalaman |
| --- | --- | --- |
| CCK at laro | `WasmScripting.Bindings.<Namespace>` (halimbawa, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Isang binder na awtomatikong ginawa para sa bawat type |
| CCK at laro | `WasmScripting.Bindings.Manual` | Mga binder na mano-manong isinulat, `DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks` |
| CCK at laro | `WasmScripting` | Mga guard class |
| Sa public-nightly lang ng laro | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Mga import para sa compatibility sa Unity 2022, na hindi nirerehistro ng public-scripting na build |

Tinatawag ng `WasmScripting.Bindings.RegisterBindings` ang bawat binder, at nakalagay sa header nito na awtomatiko itong ginawa. May sariling kopya ang CCK para makapagpatakbo ng mga script sa test mode ng editor. Ang kopya naman ng laro ang tumatakbo sa client.

## Mga import module at pangalan

Nasa mga WASM import module ang mga binding ng Unity. Ang pangalan ng bawat module ay galing sa .NET namespace nito.

| Import module | Mga function (world linker) |
| --- | --- |
| `UnityEngine` | Humigit-kumulang 5,110 |
| `TMPro` | 620 |
| `UnityEngine.UI` | 558 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 203 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

Bilang ito ng mga function na awtomatikong ginawa sa build ng laro. May ilan pang idinaragdag ang mga binder na mano-manong isinulat (`Debug_fn_Log_1`, `Object_fn_Instantiate_1`, ...).

Sumusunod sa `<Type>_<kind>_<Member>_<overload>` ang mga pangalan ng function.

| Uri | Halimbawa | Kahulugan |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Getter ng property |
| `set` | `Transform_set_position_1` | Setter ng property |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Method na may numero ng overload sa dulo |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Constructor |

May underscore sa bahagi ng type kapag nested ang type (`ParticleSystem_MainModule_get_duration_1`). Hindi mo kailangang isulat ang mga pangalang ito. Bina-wrap na sila ng guest runtime na dina-download ng CCK (module 0.0.86) sa karaniwang Unity API.

## Dalawang linker

Binubuo ng `BindingManager` ang mga linker nang isang beses kada session.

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

Sa `BindProp`, `RegisterBindings.RegisterProp` at ang mga shared na binder na mano-manong isinulat lang ang tinatawag. Kumokonekta ang world content sa `WasmManager.WorldLinker`, at parehong kumokonekta sa `WasmManager.PropLinker` ang mga avatar at prop (`WasmScriptingBridge`). Iisang saklaw ng API ang nakikita ng avatar at prop script.

Puwede pa ring mag-load kahit may function na wala sa linker. Bago gumawa ng instance, pinapalitan ng `WasmVM` ang bawat import na hindi mahanap ng stub na nagbabalik ng zero. Kaya kapag tumawag ang prop script ng function na para lang sa world, makakakuha ito ng `0`, `false`, struct na puno ng zero o bakanteng string, at walang exception. Kung object ang dapat ibalik, handle na `0` ang resulta. Bina-wrap ito ng module bilang object na hindi null dahil `-1` lang ang ibig sabihin ay null. Iba ang object na iyon sa hiningi mo. Kung posibleng tumakbo sa prop ang shared code, tingnan muna ang uri ng content bago umasa sa tawag na para lang sa world.

## Mga type na para lang sa world

Walang laman ang `BindProp` ng pitong binder na ito. Kabilang dito ang `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` at `AvatarBuilder`. Para lang din sa world ang mga method na mano-manong isinulat na `GraphicsBuffer.SetData` / `GetData`. Naibalik sa mga prop ang dalawang binding sa mga lumang build sa pamamagitan ng binder para sa compatibility sa Unity 2022. Ito ang overload ng `Graphics.DrawMeshInstanced` na may labindalawang argument (ang nagtatapos sa `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`) at ang `RenderParams.lightProbeProxyVolume`. Hindi na nirerehistro ng kasalukuyang build ng laro ang binder na iyon, kaya pareho nang walang binding ang dalawa at stub na lang ang bawat tawag sa `Graphics` mula sa prop.

## Mga miyembrong para lang sa world

Kahit sa mga shared na binder, may mga miyembrong wala sa prop linker. Saklaw nila ang paggawa ng object, global na state at direktang pag-render.

| Grupo | Mga miyembro |
| --- | --- |
| Paggawa ng object | `Object.Instantiate` (lahat ng apat na overload) at `GameObject.AddComponent` (mano-manong isinulat, `BindWorldOnly`) |
| Paggawa ng object | Mga constructor na `GameObject`, `Material`, `Mesh`, `Texture2D` (lahat ng overload), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams`. Dati, may binding ang `new PhysicMaterial(...)` para sa mga prop sa pamamagitan ng binder para sa compatibility. Wala na itong binding saanman sa kasalukuyang build ng laro. |
| Paggawa ng object | Mga factory method na `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` / `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Global na state | Bawat setter ng `RenderSettings` (fog, ambient, skybox, sun, reflections) |
| Global na state | `Shader.SetGlobal*` |
| Global na state | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Global na state | `Time.timeScale`, `Random.InitState` |
| Global na state | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Global na state | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Global na state | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Global na state | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Direktang pag-render | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` at ang pangkat ng `AddCommandBuffer` / `RemoveCommandBuffer` |
| Direktang pag-render | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Direktang pag-render | `Texture2D.ReadPixels` |

Mababasa pa rin ang mga property na ito (halimbawa, `RenderSettings.fogColor` o `Time.timeScale`) mula sa anumang uri ng content. Para lang sa world ang pagsulat sa mga ito.

## Pagsusuri ng access

Hinahanap muna ng bawat function na awtomatikong ginawa ang mga object na tinutukoy ng mga handle nito, saka tinatawag ang `CheckAccess` bago ito gumamit ng Unity API, gaya rito.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Wala nang argument para sa uri ng content dahil ang linker na ang nagpapasya kung ano ang matatawag ng script. Dalawang bagay ang tinitingnan sa pagsusuri.

| Sinusuri | Mga value |
| --- | --- |
| Saklaw ng bawat handle na ginagamit ng tawag | `Self` (nasa sarili mong content), `ExternalContent` (iba pang nasa scene, kasama ang mga object ng CVR), o `None` (mga prefab asset na laging walang access) |
| May-ari ng tumatakbong script | `Self` o `Other` para sa mga prop, `Any` para sa mga world |

Ito ang mga mask na ginagamit ng mga binder na awtomatikong ginawa.

| Uri ng miyembro | Mask ng saklaw | Epekto |
| --- | --- | --- |
| Mga getter at read-only na method | `Self` o `ExternalContent` | Mababasa mo ang anumang nasa scene maliban sa mga prefab asset, kasama ang mga manlalaro at ang sariling mga object ng laro. |
| Mga setter at method na nagbabago ng state | `Self` | Mga object lang sa loob ng sarili mong content ang puwede mong baguhin. Sinusuri rin ang mga argument na object. |
| Mga static na miyembro | `Self` o `Self` / `ExternalContent` | Ipinapasa bilang `Any` ang saklaw ng target, kaya laging pumapasa ang pagsusuri ng saklaw at ang may-ari na lang ang sinusuri. |

Ipinapasa ng bawat binder na awtomatikong ginawa ang `Any` bilang mask ng may-ari. Sa build na ito ng laro, dalawa lang ang kinikilala ng `CVRScriptContext`, ang `CVRSpawnable` (prop) at `CVRWorld` (world), kaya `None` ang nakukuhang context ng may-ari para sa root ng avatar. Hindi ito pumapasa kahit `Any` ang mask ng may-ari. Kaya tinatanggihan ang bawat tawag mula sa avatar script papunta sa Unity na dumadaan sa `CheckAccess`. Tingnan ang [Mga Pahintulot](../permissions.md).

Kapag bumagsak sa pagsusuri, nagti-throw ng `WasmAccessDeniedException` sa loob ng guest na may mensaheng gaya ng `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Nagti-throw din ng `InvalidOperationException` ang bawat binding kung tinawag ito mula sa ibang thread kaysa sa main thread.

### Mga object na ibinabalik ng raycast at overlap

Puwedeng magbalik ang `Physics.Raycast`, `OverlapSphere` at iba pang query ng mga collider na pag-aari ng mga manlalaro, avatar, ibang prop o ng laro mismo. Binibigyan ng `WasmScripting.WasmAccessManager.GetWrappedObjectScope` ang bawat object na umiiral pa sa scene ng saklaw na `Self` (nasa content mo) o `ExternalContent` (lahat ng iba pa, kasama ang mga object na may tag na `ABI_INTERNAL_OBJECT`). Kaya sa kasalukuyang build ng laro, pumapasa sa pagsusuri ang pagbasa ng `transform`, `gameObject`, `parent` o `position` ng ganitong collider. Nasa enum din ng laro ang `GameInternal`, pero walang nag-a-assign nito.

Nagti-throw ng exception ang tawag sa tatlong sitwasyon. Una, kapag `None` ang saklaw ng handle (prefab asset). Pangalawa, kapag na-destroy ang object matapos mong makuha ang handle (`WasmInvalidHandleException`, lipas na ang handle). Pangatlo, kapag tumawag ka ng setter sa object (kailangan ng saklaw na `Self`). Mabilis na pag-iingat sa tatlong ito ang pagtawag sa `WasmUtils.GetScopeContext(obj)` bago ka sumunod sa hierarchy ng tinamaan ng raycast. Tingnan ang [Gabay sa Pag-script ng Prop](../prop-scripting.md#raycasting-from-a-prop).

## Mga guard

May mga binding na dumadaan muna sa mga guard class bago tumawag sa Unity. Ito ang `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` at `WasmScripting.WasmInputGate`. May katumbas na mga kopya ang CCK sa sarili nitong namespace na `WasmScripting` (Assembly-CSharp.dll).

| Guard | Mga limitasyong ipinapatupad |
| --- | --- |
| `WasmTextureGuards` | Tinatanggihan ng mga texture constructor at ng `RenderTexture.GetTemporary` ang anumang dimension na lampas sa 16384 at anumang texture na mas malaki sa 1 GiB. Nagti-throw ng exception kapag gumawa ng texture nang walang initialization (`createUninitialized: true`). Nire-release sa pag-unload ng world ang mga pansamantalang texture na hindi ni-release ng script. |
| `WasmShaderGuards` | Tumatanggap lang ang `Shader.SetGlobal*` ng ID mula sa `Shader.PropertyToID`, at dapat magsimula ang pangalan sa `_CCK`, `_AudioTexture` o `_Udon`. Nire-reset ang mga global na sinulatan kapag na-unload ang world. |
| `WasmGlobalStateGuards` | Dapat finite at hanggang 1000 lang ang magnitude ng gravity. Nililimitahan ang shadow distance sa range na 0..10000 at ang cascade splits sa 0..1. Dapat nasa 0..31 ang mga index ng layer at area. Sinusubaybayan ang data, link at agent setting ng NavMesh na idinaragdag ng mga script. Ang mga setting lang na ginawa ng world na ito ang binubura ng `RemoveSettings`. |
| `WasmEngineGuards` | Kapag nagsulat ka sa `Light.cullingMask`, inaalis ang mga layer 13 hanggang 15 (mask na `57344`). Kailangan ng `AudioClip.Create` ng 1 hanggang 8 channel, 1000 hanggang 192000 Hz, at hanggang 48,000,000 sample sa kabuuan. Dinadaan ng `AudioSource.PlayClipAtPoint` at `GameObject.AddComponent<AudioSource>` ang output sa audio mixer group ng world. Inaalis din ng `Destroy` ang object sa listahan ng mga lilinisin ng content. |
| `WasmInputGate` | Nagbabalik ang pagbasa sa `Input` ng `0`, `false` o bakanteng string habang hinaharang ng CVR ang input, halimbawa habang nasa menu ang focus. |

Kapag na-unload ang world, nire-reset ng `WasmGlobalStateGuards.RestoreAll` ang global na state. Ibinabalik ang `Time.timeScale = 1`, ang gravity sa `(0, -9.81, 0)`, lahat ng 2D layer collision mask, at ang shadow distance at cascades. Kasama rin dito ang paglilinis ng shader, texture at NavMesh na binanggit sa itaas.

## Mga import para sa compatibility

Sa mga lumang build ng laro, nirerehistro ang `Legacy2022Links.Register` sa dulo ng parehong `RegisterWorld` at `RegisterProp`, at puwedeng tabunan ang mga dati nang binding sa linker. Nagdaragdag ito ng humigit-kumulang 130 pangalan ng import mula sa lumang Unity 2022 binder para makakonekta pa rin ang mga module na ginawa para sa dating saklaw ng API. Kabilang dito ang mga pangalang `PhysicMaterial_*` (`PhysicsMaterial` na ang tawag ng Unity 6 sa type), `OffMeshLink_*`, `NavMeshLinkInstance_*`, mga lumang miyembro ng `Physics2D` at `Rigidbody2D`, at ilang miyembro ng `TMP_Text`. Sa laro lang nagkaroon ng binder na ito at wala ito sa CCK.

Hindi na ito nirerehistro ng public-scripting na build na sinusubaybayan ng site na ito (nirerehistro pa rin ito ng public-nightly). Ini-import pa rin ng WASM module ng CCK ang mga pangalang iyon, kaya pinupunan sila ng laro ng mga stub na walang ginagawa. Nako-compile at naglo-load ang script na gumagamit nito, pero default na value lang ang ibinabalik ng tawag. Nasa [Mga API na Hindi Available](not-exposed.md#unity-2022-names-the-game-no-longer-binds) ang listahan ng mga pangalan at mga kapalit nito.

## Kaugnay na mga pahina

Nasa [Saklaw ng mga Binding](bindings-surface.mdx) ang bawat type na may binding, na may marka kung para lang ito sa world. Nasa [Mga API na Hindi Available](not-exposed.md) ang mga walang binding. Nasa [Mga Pahintulot](../permissions.md) ang buong tuntunin sa saklaw at may-ari, at nasa [Mga Host Function ng CVR](cvr-bindings.md) ang dokumentasyon ng import module na `CVR`.
