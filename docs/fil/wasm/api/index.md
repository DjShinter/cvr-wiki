---
title: Reperensiya ng API
description: Mga puwedeng tawagin ng CVR WASM script, ang mga pangalan ng import nito, at ang mga binding na available sa mga world, prop at avatar script.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a2f8c283798a"
---

Puwedeng tumawag ang C# script mo sa mga type ng Unity at sa ilang type ng CVR (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, ...). Nagiging WASM import ang bawat tawag kapag nag-compile ka. Hinahanap ng laro ang import sa world linker para sa mga world script at sa prop linker para sa mga prop at avatar script. Nasa world linker ang lahat ng nasa prop linker, pati ang paggawa ng object, global na state ng rendering at physics, compute, `Input`, at ang mga API na World, WorldSettings, WorldPermissions at FileStorage.

Saklaw ng seksiyong ito ang CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86) na ginagamit sa public-scripting na build ng laro noong 2026-11-28 (build 27001621).

## Mga page sa seksiyong ito

| Page | Saklaw |
| --- | --- |
| [Saklaw ng mga Binding](bindings-surface.mdx) | Lahat ng type ng Unity na may binding ayon sa namespace, kasama kung saan available ang bawat isa sa world at prop |
| [Mga Host Function ng CVR](cvr-bindings.md) | Lahat ng import sa module na `CVR`, nakaayos ayon sa API, kasama ang mga pagsusuri ng access |
| [LocalPlayer.CharacterController](character-controller.md) | Galaw, gravity, pagtalon at teleport ng lokal na manlalaro |
| [Saklaw ng UnityEngine](unity-surface.md) | Gabay sa mga type ng Unity na karaniwan mong gagamitin |
| [Mga API na Hindi Available](not-exposed.md) | Mga API na wala sa sandbox at ang mga puwede mong gamitin bilang kapalit |
| [Mga Available na Attribute](available-attributes.md) | Mga attribute na kinikilala ng WASM toolchain |
| [BufferReader at BufferWriter](buffer-reader-writer.md) | Mga helper para i-pack ang binary data sa mga mensahe sa network at file blob |
| [CVR Input](cvr-input.md) | Pagbasa at pag-override sa input ng lokal na manlalaro gamit ang `CVR.CVRInput` |
| [Mga Camera ng CVR](cvr-camera.md) | Mga stub ng `CVR.CVRCamera` at ang status ng mga ito sa build na ito |
| [Mga Setting ng World](world-settings.md) | Lokal na visibility ng mga prop at manlalaro sa `CVR.WorldSettings` |

## Paano nakakarating sa laro ang isang tawag

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Kapag nag-compile ka, ginagamit ang mga shim sa CCK WASM module. Ginagawa nilang WASM import ang bawat miyembro ng Unity o CVR, gaya ng import sa module na `UnityEngine` na may pangalang `Transform_set_position_1`. Sa laro, sinasagot ng host delegate sa world o prop linker ang import. Pinapatakbo muna nito ang `WasmAccessManager.CheckAccess` para suriin ang may-ari, saklaw at saklaw ng target bago tumawag sa Unity o CVR.

Kasama ang mga shim ng guest sa CCK WASM module na dina-download ng CCK sa build time. Sa host, may mga class na `WasmScripting.Bindings.<Namespace>.<Type>Links` na binubuo para sa bawat type (halimbawa, `WasmScripting.Bindings.UnityEngine.TransformLinks`) sa `Assembly-CSharp.dll`. Parehong may kopya ang CCK at ang laro. May ilang binding ng Unity na manu-manong isinulat sa `WasmScripting.Bindings.Manual`. Nasa mga binder class gaya ng `WasmScripting.PlayerBindings` ang mga API ng CVR.

## Pagpapangalan sa mga import

Nasa WASM module ang bawat import. Galing ang pangalan ng module sa C# namespace ng type na may binding, gaya ng `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro`, at `CVR` para sa mga API ng CVR. Iisa ang sinusunod na pattern ng mga pangalan ng import.

| Pattern | Halimbawa | Kahulugan |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Method. Numero ng overload ang `<n>` |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Getter ng property |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Setter ng property |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Constructor |

Gumagamit ng underscore ang mga nested type (`ParticleSystem_MainModule`). Ang mga shim ang nagsusulat ng mga pangalang ito para sa iyo, kaya makikita mo lang ang mga ito kapag nagbabasa ka ng build log, trap message o [data ng mga binding](bindings-surface.mdx).

## Mga pagkakaiba ng world linker at prop linker

Sa startup, gumagawa ang `WasmManager` ng dalawang `Linker` object na gumagamit ng iisang `Engine`. Pinupunan ng `BindingManager.BindWorld` ang world linker at ng `BindingManager.BindProp` ang prop linker. Kapag nag-load ang content, gumagawa ang `WasmScriptingBridge` ng instance ng module ng world gamit ang `WasmManager.WorldLinker`, at ng bawat module ng avatar o prop gamit ang `WasmManager.PropLinker`.

| Grupo ng mga binding | Mga world script | Mga prop script | Mga avatar script |
| --- | --- | --- | --- |
| Mga awtomatikong binuong binding ng Unity (karamihan ng mga type) | Oo | Oo, kung pumasa sa pagsusuri ng access | Nagti-throw ng exception (tingnan ang paliwanag sa ibaba) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, mga constructor ng `RenderParams`, at lahat ng tawag sa `Graphics` | Oo | Hindi (stub) | Hindi (stub) |
| Mga miyembro ng shared type na para lang sa world (mga constructor ng object, global setter at direktang pag-render) | Oo | Hindi (stub) | Hindi (stub) |
| `Object.Instantiate`, `GameObject.AddComponent` (manu-mano) | Oo | Hindi (stub) | Hindi (stub) |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (manu-mano, walang pagsusuri ng access) | Oo | Oo | Oo |
| `Object.Destroy`, `GameObject.GetComponent*` (manu-mano) | Oo | Oo, kung pumasa sa pagsusuri ng access | Nagti-throw ng exception |
| `CVR`: Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils | Oo | Oo | Oo (tingnan ang paliwanag sa ibaba) |
| `CVR`: World, WorldSettings, WorldPermissions, FileStorage | Oo (ang bawat miyembro ng `World` ay nagti-throw ng `NotImplementedException`) | Hindi (stub) | Hindi (stub) |

Ang mga miyembro ng shared type na para lang sa world ay mga miyembro ng Unity na gumagawa ng object o nagbabago ng global na state. Halimbawa rito ang `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()`, `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, lahat ng setter ng `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, mga setter ng shadow sa `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` at mga method ng command buffer. Nakalista ang mga ito ayon sa type sa [Saklaw ng mga Binding](bindings-surface.mdx).

Naglo-load pa rin ang module ng prop o avatar na nag-i-import ng function na para lang sa world. Bago gumawa ng instance, pinapalitan ng `WasmVM.FillNonLinkedWithEmptyStubs` ng stub ang bawat import na walang katumbas sa linker. Walang ginagawa ang tawag at nagbabalik ito ng `0`, `false`, struct na puro zero, o walang lamang string, nang walang exception. Kapag object ang dapat ibalik, handle na `0` ang makukuha mo. Ibinabalot ito ng module bilang object na hindi null (`-1` lang ang null), kaya papasa ang null check kahit wala kang nakuhang katumbas ng object na hiniling mo.

Sa build na ito ng laro, kinikilala lang ng `CVRScriptContext` ang mga root na `CVRSpawnable` (Prop) at `CVRWorld` (World). Kaya `None` ang context ng object at ng may-ari kapag avatar ang root. Kailangang mag-overlap ang mask ng may-ari at ang context ng may-ari ng script para pumasa sa `CheckAccess`. Walang ka-overlap ang `None`. Dahil dito, nagti-throw ng `WasmAccessDeniedException` sa avatar script ang bawat binding na may pagsusuri ng access, pati ang mga pagsusuring tumatanggap ng kahit anong target. Kasama rito ang lahat ng miyembro ng Unity maliban sa `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` at `Object.ToString`, pati ang bawat mutator ng CVR. Gumagana pa rin ang mga miyembrong walang pagsusuri ng access. Kabilang dito ang mga getter ng `Player`, `Avatar`, `AvatarPoint`, `Prop` at `Portal`, mga getter ng `LocalPlayer.CharacterController`, `Networking.SendMessage` at iba pang tawag sa `Networking`, at `WasmUtils.GetOwnerContext`. Mga 137 miyembrong may binding ang gumagana sa avatar. Minarkahan ang bawat isa sa [Reperensiya ng mga Type](types/). Tumatakbo sa loob mismo ng module ang code na walang tawag sa host, gaya ng arithmetic gamit ang `Vector3`, `Quaternion` at `Mathf`, kaya gumagana ito sa lahat ng uri ng content.

## Mga pagsusuri ng access

Tatlong argument ang tinatanggap ng `CheckAccess`. Ito ang kinakailangang mask ng may-ari, ang kinakailangang mask ng saklaw, at ang saklaw ng target na object. Ang pagpili ng linker sa itaas ang sumasaklaw sa context ng object kaya wala itong sariling axis dito.

| Axis | Mga value | Saan galing ang value |
| --- | --- | --- |
| May-ari | `Self`, `Other`, `Any` | Sa prop, `Self` sa client ng nag-spawn at `Other` sa iba. Sa world, `Any`. Sa avatar, `None` |
| Saklaw | `Self`, `ExternalContent`, `GameInternal`, `Any` | Ayon sa handle. `Self` sa sarili mong content, `ExternalContent` sa ibang content, at `None` sa prefab asset |

Karaniwang kailangan ng Unity getter ang saklaw na `Self | ExternalContent` at ng setter ang `Self`. Kaya puwede kang magbasa mula sa ibang content at sa sarili mo, pero sarili mong content lang ang puwede mong baguhin. Karaniwang walang target na object ang mga static na miyembro at ang mga miyembro ng value type. Context lang ng may-ari ang sinusuri, kaya pumapasa ang mga ito sa lahat ng world at prop script at nagti-throw pa rin ng exception sa avatar. Makikita mo ang mga ito sa mga page ng type na may label na "any target". Tingnan ang [Mga Pahintulot](../permissions.md).

## Pagbasa sa mga table

| Column | Kahulugan |
| --- | --- |
| Import | Pangalan sa module na `CVR` na walang prefix ng module. |
| May-ari / Saklaw | Mga mask na ipinapasa sa `CheckAccess`. Kapag `none`, walang anumang tawag sa `CheckAccess` ang binding. |

Sa mga signature, type ng WASM ang gamit. Ang `i32` ay 32-bit na value na ginagamit din para sa mga pointer sa guest memory at mga haba. Ang `i64` ay 64-bit na value para sa mga handle ng object. Ang `f32` / `f64` ay mga float.

## Mga handle at memory

Ipinapasa sa guest ang mga object ng host bilang mga 64-bit na handle. Nasa mababang 32 bit ng handle ang index ng slot, at nasa mataas na 32 bit ang bersiyon. Nasa `WasmAccessManager` ang table na nagmamapa sa mga handle.

Identifier ang handle at iba ang gamit nito sa pointer. Iwasang mag-arithmetic sa handle o i-save ito para gamitin sa ibang pagkakataon. Nagbabago ang bersiyon kapag nabakante ang slot. Kung gagamitin mo ang lumang handle, magti-throw ito ng `WasmInvalidHandleException` ("Handle ... is stale"). Ang `-1` ang null handle.

Para sa mga resultang iba-iba ang haba, gaya ng string at array, tinatawag ng host ang guest export na `scripting_alloc(size)`. Nagsusulat ito sa ibinalik na buffer at nagpapasa pabalik ng pointer at haba. Ipinapasa sa guest ang mga exception ng host sa pamamagitan ng `scripting_raise_exception`, kaya puwede mong gamitin ang `try`/`catch` sa C#.

## Source

| Type | Mga kaugnay na miyembro |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Aling linker ang gamit ng bawat uri ng content. |
| `CVRScriptContext` | Pagtukoy sa context ng object at ng may-ari. |
| `WasmAccessManager` | Mga handle, pagtukoy sa saklaw, `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` at `RegisterProp`. |

## Mga kaugnay na page

Tingnan ang [Arkitektura](../architecture.md), [Mga Pahintulot](../permissions.md) at [Mga Limitasyon](../limits.md).
