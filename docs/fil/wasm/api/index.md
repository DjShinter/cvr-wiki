---
title: Reperensiya ng API
description: Saklaw ng mga tawag mula sa CVR WASM script, mga pangalan ng import, at mga pagkakaiba sa binding ng mga script sa world, prop at avatar.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "6a68d70e660f"
---

Maaaring tumawag ang C# script sa mga type ng Unity at sa ilang type ng CVR (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, ...). Nagiging WASM import ang bawat tawag kapag kino-compile ang script, at hinahanap ng laro ang katumbas na binding sa world linker para sa world script o sa prop linker para sa prop at avatar script. Bukod sa lahat ng binding ng prop linker, nasa world linker din ang mga binding para sa paggawa ng object, global na state ng rendering at physics, compute, `Input`, at mga API na World, WorldSettings, WorldPermissions at FileStorage.

Saklaw ng reperensiyang ito ang CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86) sa public-scripting build ng laro na may petsang 2026-12-08 (build 27217775), ang stable release na 2026.4.0 na may suporta sa scripting.

## Mga pahina ng reperensiya [#pages-in-this-section]

| Pahina | Saklaw |
| --- | --- |
| [Saklaw ng mga Binding](bindings-surface.mdx) | Lahat ng type ng Unity na may binding, nakaayos ayon sa namespace at may pagtukoy kung magagamit sa world at sa prop |
| [Mga Host Function ng CVR](cvr-bindings.md) | Lahat ng import sa module na `CVR` at ang kaukulang pagsusuri ng access, nakaayos ayon sa API |
| [LocalPlayer.CharacterController](character-controller.md) | Paggalaw, gravity, pagtalon at pag-teleport ng lokal na manlalaro |
| [Saklaw ng mga Binding ng UnityEngine](unity-surface.md) | Praktikal na gabay sa mga karaniwang gamiting type ng Unity |
| [Mga API na Hindi Available](not-exposed.md) | Mga API na hindi magagamit sa sandbox at mga posibleng kapalit |
| [Mga Attribute na Magagamit sa WASM](available-attributes.md) | Mga attribute na kinikilala ng WASM toolchain |
| [BufferReader at BufferWriter](buffer-reader-writer.md) | Mga helper para mag-pack ng data sa binary na format para sa mga mensahe sa network at mga blob ng file |
| [CVR Input](cvr-input.md) | Pagbasa at pag-override ng input ng lokal na manlalaro gamit ang `CVR.CVRInput` |
| [Mga Camera ng CVR](cvr-camera.md) | Mga stub ng `CVR.CVRCamera` at kung gumagana ang mga ito sa kasalukuyang build |
| [Mga Setting ng World](world-settings.md) | Pamamahala sa lokal na visibility ng mga prop at manlalaro gamit ang `CVR.WorldSettings` |

## Daloy ng tawag mula sa script hanggang sa laro [#how-a-call-reaches-the-game]

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Sa pag-compile ng script, ginagamit ang mga shim sa CCK WASM module upang gawing WASM import ang bawat tinatawag na member ng Unity o CVR. Halimbawa, nasa module na `UnityEngine` ang import na `Transform_set_position_1`. Sa laro, pinoproseso ng host delegate sa world o prop linker ang import at pinapatakbo nito ang `WasmAccessManager.CheckAccess` upang suriin ang mask ng may-ari, ang mask ng saklaw at ang saklaw ng target bago gawin ang mismong tawag sa Unity o CVR.

Kasama ang mga shim para sa guest sa CCK WASM module na dina-download ng CCK sa oras ng pag-build. Sa panig ng host, bumubuo ng mga class na `WasmScripting.Bindings.<Namespace>.<Type>Links` para sa bawat type, gaya ng `WasmScripting.Bindings.UnityEngine.TransformLinks`. Nasa `Assembly-CSharp.dll` ang mga class na ito, at parehong may kopya ang CCK at ang laro. Isinulat nang mano-mano ang ilang binding ng Unity sa `WasmScripting.Bindings.Manual`, habang nasa mga binder class gaya ng `WasmScripting.PlayerBindings` ang mga API ng CVR.

## Mga pangalan ng import [#import-naming]

Nasa WASM module ang bawat import, at kapangalan ng module ang C# namespace ng type na may binding. Kabilang sa mga pangalan ng module ang `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation` at `TMPro`. Para naman sa mga API ng CVR, `CVR` ang pangalan ng module. Iisa ang batayang format ng mga pangalan ng import, na makikita sa talahanayan.

| Format | Halimbawa | Kahulugan |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Method na may bilang na `<n>` para sa overload |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Getter ng property |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Setter ng property |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Constructor |

Sa pangalan ng nested type, underscore ang naghihiwalay sa mga bahagi, gaya ng `ParticleSystem_MainModule`. Ang mga shim na ang nagsusulat ng mga pangalang ito, kaya makikita lamang ang mga ito sa build log, sa mensahe ng trap o sa [data ng mga binding](bindings-surface.mdx).

## Mga pagkakaiba ng world linker at prop linker [#world-linker-versus-prop-linker]

Sa pagsisimula, gumagawa ang `WasmManager` ng dalawang `Linker` object sa iisang `Engine`. Inirerehistro ng `BindingManager.BindWorld` ang mga binding para sa world linker, at ng `BindingManager.BindProp` ang para sa prop linker. Kapag nag-load ang content, ginagamit ng `WasmScriptingBridge` ang `WasmManager.WorldLinker` para gumawa ng instance ng module ng world at ang `WasmManager.PropLinker` para sa bawat module ng avatar o prop.

| Pangkat ng mga binding | Mga script sa world | Mga script sa prop | Mga script sa avatar |
| --- | --- | --- | --- |
| Awtomatikong binuong mga binding ng Unity (karamihan sa mga type) | Oo | Oo, kung papasa sa pagsusuri ng access | Naglalabas ng exception (tingnan ang paliwanag sa ibaba) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, mga constructor ng `RenderParams` at lahat ng tawag sa `Graphics` maliban sa overload ng `DrawMeshInstanced` na may labindalawang argument | Oo | Stub lamang | Stub lamang |
| Mga member ng shared na type na para lamang sa world (mga constructor ng object, mga setter ng global na state at direktang pag-render) | Oo | Stub lamang | Stub lamang |
| `Object.Instantiate`, `GameObject.AddComponent` (mga binding na isinulat nang mano-mano) | Oo | Stub lamang | Stub lamang |
| Mga import para sa compatibility sa Unity 2022 (`Rigidbody.velocity`, `drag`, `PhysicMaterial`, `Object.GetInstanceID` at iba pa, tingnan ang [Mga import para sa compatibility](unity-surface.md#compatibility-imports)) | Oo | Oo, kung papasa sa pagsusuri ng access | Naglalabas ng exception |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (mga binding na isinulat nang mano-mano at walang pagsusuri ng access) | Oo | Oo | Oo |
| `Object.Destroy`, `GameObject.GetComponent*` (mga binding na isinulat nang mano-mano) | Oo | Oo, kung papasa sa pagsusuri ng access | Naglalabas ng exception |
| Mga API ng `CVR` (Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils) | Oo | Oo | Oo (tingnan ang paliwanag sa ibaba) |
| Mga API ng `CVR` (World, WorldSettings, WorldPermissions, FileStorage) | Oo (bawat member ng `World` ay naglalabas ng `NotImplementedException`) | Stub lamang | Stub lamang |

Sa mga shared na type, para lamang sa world ang mga member ng Unity na gumagawa ng object o nagbabago ng global na state. Kabilang dito ang `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()` (lahat ng overload maliban sa isa), `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, lahat ng setter ng `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, mga setter para sa shadow sa `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` at mga method ng command buffer. Nakaayos ayon sa type ang listahan ng mga ito sa [Saklaw ng mga Binding](bindings-surface.mdx).

Naglo-load pa rin ang module ng prop o avatar kahit nag-i-import ito ng function na para lamang sa world. Bago gumawa ng instance ng module, nagbibigay ang `WasmVM.FillNonLinkedWithEmptyStubs` ng stub na walang ginagawa para sa bawat import na walang katumbas sa linker. Kaya `0`, `false`, struct na puro zero o string na walang laman ang ibinabalik ng tawag at walang inilalabas na exception. Kung object ang dapat ibalik, handle na `0` ang resulta at binabalot ito ng module bilang object. Dahil `-1` lamang ang kumakatawan sa null, papasa pa rin ang resulta sa null check kahit hindi naibalik ang hiniling na object.

Sa build na ito ng laro, dalawang uri lamang ng root ang kinikilala ng `CVRScriptContext`, ang `CVRSpawnable` (Prop) at ang `CVRWorld` (World). Kaya `None` ang context ng object at ng may-ari kapag avatar ang root. Para pumasa sa `CheckAccess`, kailangang may magkatugmang flag sa mask ng may-ari at sa context ng may-ari ng script, at walang flag na tumutugma sa `None`. Dahil dito, naglalabas ng `WasmAccessDeniedException` sa avatar script ang bawat binding na nagsusuri ng access, kahit pinapayagan ng pagsusuri ang anumang target. Saklaw nito ang bawat mutator ng CVR at lahat ng member ng Unity maliban sa `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` at `Object.ToString`. Gumagana pa rin ang mga member na walang pagsusuri ng access, kabilang ang mga getter ng `Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` at `LocalPlayer.CharacterController`, pati ang `Networking.SendMessage`, iba pang tawag sa `Networking` at `WasmUtils.GetOwnerContext`. Humigit-kumulang 137 member na may binding ang gumagana sa avatar, at may marka ang bawat isa sa [Reperensiya ng mga Type](types/). Sa loob mismo ng module tumatakbo ang code na walang tawag sa host, gaya ng mga kalkulasyon gamit ang `Vector3`, `Quaternion` at `Mathf`, kaya gumagana ang ganitong code sa lahat ng uri ng content.

## Mga pagsusuri ng access [#access-checks]

Tumatanggap ang `CheckAccess` ng tatlong argument, ang kinakailangang mask ng may-ari, ang kinakailangang mask ng saklaw at ang saklaw ng target na object. Saklaw na ng pagpili ng linker ang context ng object, kaya hindi na ito hiwalay na sinusuri rito.

| Batayan ng pagsusuri | Mga value | Pinagmumulan ng value |
| --- | --- | --- |
| May-ari | `Self`, `Other`, `Any` | Para sa prop, `Self` sa client ng nag-spawn nito at `Other` sa ibang client. Para sa world, `Any`, at para sa avatar, `None`. |
| Saklaw | `Self`, `ExternalContent`, `GameInternal`, `Any` | Batay sa handle, `Self` para sa object na nasa content kung saan tumatakbo ang script, `ExternalContent` para sa object na nasa ibang content at `None` para sa prefab asset. |

Karaniwang `Self | ExternalContent` ang hinihinging saklaw ng mga getter ng Unity at `Self` naman ang sa mga setter. Kaya mababasa ng script ang data sa content kung saan ito tumatakbo at sa ibang content, ngunit sa una lamang ito maaaring gumawa ng pagbabago. Karaniwang walang target na object ang mga static na member at ang mga member ng value type, kaya context lamang ng may-ari ang sinusuri. Pumapasa ang mga tawag na ito sa lahat ng world at prop script at naglalabas pa rin ng exception sa mga avatar script. May label na "any target" ang mga member na ito sa mga pahina ng bawat type. Tingnan ang [Mga Pahintulot at Pagkontrol ng Access](../permissions.md).

## Gabay sa mga talahanayan [#reading-the-tables]

| Kolum | Kahulugan |
| --- | --- |
| Import | Pangalan ng import sa module na `CVR`, walang kasamang prefix ng module. |
| May-ari / Saklaw | Mga mask na ipinapasa sa `CheckAccess`. Kapag `none` ang nakalagay, hindi kailanman tinatawag ng binding ang `CheckAccess`. |

Mga type ng WASM ang nasa mga signature. Ang `i32` ay 32-bit na value na ginagamit din para sa mga pointer sa guest memory at sa haba ng data. Ang `i64` naman ay 64-bit na value para sa mga handle ng object, habang mga float ang `f32` / `f64`.

## Mga handle at memory [#handles-and-memory]

64-bit na handle ang ipinapasa sa guest para sa bawat object ng host. Nasa mababang 32 bit ng handle ang index ng slot at nasa mataas na 32 bit ang bersiyon. Nasa `WasmAccessManager` ang talahanayang nagtutugma sa mga handle at sa mga object.

Identifier ang handle at hindi ito pointer, kaya huwag itong gamitin sa kalkulasyon o i-save para magamit sa ibang pagkakataon. Nagbabago ang bersiyon kapag nabakante ang slot, kaya ang paggamit sa lumang handle ay naglalabas ng `WasmInvalidHandleException` ("Handle ... is stale"). Kinakatawan ng `-1` ang null handle.

Kung nag-iiba ang haba ng resulta, gaya ng sa string at array, tinatawag ng host ang guest export na `scripting_alloc(size)`, isinusulat ang resulta sa ibinalik na buffer at ipinapasa pabalik ang pointer at haba. Inilalabas sa guest ang mga exception mula sa host sa pamamagitan ng `scripting_raise_exception`, kaya maaaring saluhin ang mga ito gamit ang `try`/`catch` sa C#.

## Pinagmulan [#source]

| Uri | Mga kaugnay na member |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Pagpili ng linker para sa bawat uri ng content. |
| `CVRScriptContext` | Pagtukoy sa mga context ng object at may-ari. |
| `WasmAccessManager` | Pamamahala sa mga handle, pagtukoy sa saklaw at `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` at `RegisterProp`. |
| `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Mga import para sa compatibility sa Unity 2022 na nakarehistro sa parehong linker. |

## Mga kaugnay na pahina [#related]

Para sa karagdagang detalye, sumangguni sa [Arkitektura ng WASM](../architecture.md), [Mga Pahintulot at Pagkontrol ng Access](../permissions.md) at [Mga Limitasyon](../limits.md).
