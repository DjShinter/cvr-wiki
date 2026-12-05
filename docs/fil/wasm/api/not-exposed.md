---
title: Mga API na Hindi Available
description: Mga API na hindi magagamit ng CVR WASM script sa CCK 4.0.3-Preview.2-WASM, ang mangyayari kapag tinawag mo ang mga ito, at ang mga puwedeng ipalit.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

Hanggang sa mga type ng Unity na may binder, mga host function ng `CVR`, at ilang WASI stub lang ang kayang tawagin ng WASM script. Kapag gumamit ka ng nasa labas nito, puwedeng bumagsak ang compile sa guest runtime o mapunta ang tawag sa walang lamang stub na nagbabalik ng puro zero. Nasa ibaba ang mga limitasyong malamang mong makita at ang mga puwede mong ipalit.

## Ano ang nangyayari kapag walang API

Allowlist ang sinusunod ng linker. Gumagana lang ang tawag kapag may definition ng import sa linker na gamit ng content mo. Galing ang mga definition sa mga awtomatikong binuong binder ng Unity sa `WasmScripting.Bindings.*` (tingnan ang [Saklaw ng mga Binding](bindings-surface.mdx)), sa mga host function ng `CVR` (tingnan ang [Mga Host Function ng CVR](cvr-bindings.md)), at sa mga stub ng WASI at runtime sa `WasmStubs`.

Bago gumawa ng instance ng module, pinapalitan ng walang lamang stub ang bawat import na kailangan ng module pero wala sa linker (`WasmVM.FillNonLinkedWithEmptyStubs`). Nire-reset ng stub ang resulta, kaya `0`, `false`, struct na puro zero, o walang lamang string ang ibinabalik, nang walang exception. Kapag object ang resulta, handle na `0` ang ibinabalik. Ibinabalot ito ng module bilang object na hindi null dahil `-1` lang ang null, kaya papasa pa rin sa null check. Ganito rin kapag tumawag ang avatar o prop script ng function na para lang sa world dahil walang ganoong definition sa prop linker. Tingnan ang [Dalawang linker sa page na Saklaw ng UnityEngine](unity-surface.md#two-linkers).

## UnityEngine.Application

Walang binding.

| Miyembro | Puwedeng gawin |
| --- | --- |
| `Application.platform`, `version`, `productName` | Hindi available. Pumili ng code sa compile time gamit ang mga define na `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` at `_WORLD`. |
| `Application.Quit`, `OpenURL` | Hindi available. Kontrolado ng CVR ang proseso. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Hindi available. Gamitin ang [Storage ng File](../file-storage.md). |

## UnityEngine.Input (mga avatar at prop)

Para lang sa world ang binding ng `Input`. Puwedeng tawagin ng mga world script ang `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` at ang mga kaugnay na miyembro. Kapag bina-block ng CVR ang input, halimbawa kapag nasa menu ang focus, `0`, `false` o walang lamang string ang ibinabalik ng bawat isa.

Walang binding ng `Input` sa mga avatar at prop script. Gamitin ang input API ng CVR (tingnan ang [CVR Input](cvr-input.md)) o mga component para sa interaksiyon na may persistent na UnityEvents (tingnan ang [Pag-rewire ng mga Unity Event](../unity-events-rewiring.md)). Mas maaasahan din ang input API ng CVR sa world kapag kailangan mong basahin ang mga button ng VR controller dahil limitado ang nakukuha ng `Input` mula sa mga ito.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle

Walang binding ang mga ito.

| Type | Mga detalye |
| --- | --- |
| `Screen` | Kontrolado ng CVR ang window. |
| `PlayerPrefs` | Gamitin ang [Storage ng File](../file-storage.md) sa world. Walang storage na nagpapanatili ng data sa pagitan ng mga session ang avatar at prop. |
| `Resources.Load`, `AssetBundle` | Makakapag-load lang ang content ng mga asset na kasama sa upload nito. I-reference ang mga asset sa pamamagitan ng mga naka-serialize na field. |

## UnityEngine.SceneManagement

Walang binding dito, pati sa `Scene` struct na available sa mga naunang build. CVR mismo ang naglo-load ng mga scene ng world.

## Mga audio mixer at AudioListener

Wala nang binding ang `AudioMixer`, `AudioMixerSnapshot` at `AudioListener`. Makikita lang ang `AudioMixerGroup` bilang value ng `AudioSource.outputAudioMixerGroup`. Para maitakda mo ang value, kailangang nasa sarili mong content ang audio source at ang mixer group. Awtomatikong dumadaan sa mixer group ng world ang isang `AudioSource` na idinagdag sa runtime o pinatugtog gamit ang `AudioSource.PlayClipAtPoint`.

## Mga coroutine at yield instruction

Walang binder ang `Coroutine`, `MonoBehaviour.StartCoroutine` at mga type na `WaitFor*`. Para sa code na kailangang tumakbo sa takdang oras, gamitin ang `Update` na may sarili mong mga timer o isang maliit na state machine na ikaw ang nagti-tick.

## Karamihan sa UnityEngine.Rendering

Siyam lang na type sa Rendering ang may binding. Ito ang `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` at `SphericalHarmonicsL2`. Wala na ang `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters`, ang mga ray tracing type mula sa `UnityEngine.Experimental.Rendering` at iba pang nasa mga naunang build. Sa world ka lang puwedeng magkabit ng command buffer sa camera.

## Mga API na para lang sa world

Nasa world linker lang ang mga API na ito, kaya walang lamang stub ang mapupuntahan ng mga tawag mula sa avatar o prop.

| Grupo | Mga API |
| --- | --- |
| Paggawa ng object | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, mga constructor ng texture at render texture, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Mga setter ng global na state | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, mga setting ng shadow sa `QualitySettings`, data at mga link ng NavMesh |
| GPU at direktang pag-render | `Graphics.Blit` at bawat overload ng `Graphics.DrawMeshInstanced`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, mga constructor ng `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Input at mga avatar | `Input`, `AvatarBuilder` |
| Mga world API ng CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Nasa [Mga miyembro na para lang sa world](unity-surface.md#world-only-members) ng page na Saklaw ng UnityEngine ang kumpletong listahan.

## Nasa module pero hindi magagamit

May ilang pangalan na nagko-compile pero walang mapaggagamitan dahil magkaiba ang suporta sa mga ito ng CCK WASM module at ng build ng laro.

| API | Ano ang nangyayari sa kasalukuyang build ng laro |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` at iba pa) | May declaration sa module pero walang kahit anong import na `CVRClone_*` sa dalawang linker. Stub ang bawat tawag dito sa world, prop at avatar. Nagbabalik ang `Create` ng clone na may handle na `0` kahit walang nakopyang object. |
| `UnityEngine.PhysicsMaterial` at `PhysicMaterial` | May binding sa laro ang `PhysicsMaterial`. Pangalan lang mula sa Unity 2022 na `PhysicMaterial` ang nasa module, kaya hindi magko-compile ang code na gumagamit ng `PhysicsMaterial`. Wala nang binding ang `PhysicMaterial` sa kasalukuyang build ng laro kaya stub ang bawat tawag sa `PhysicMaterial`. Sa editor, itakda mo ang physics material sa collider dahil walang paraan ang script para gumawa o magbago nito. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | May binding pero laging nagti-throw ng `NotImplementedException`. Gamitin ang `LocalPlayer.CharacterController.SetPosition` at `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | May binding para sa world pero laging nagti-throw ng `NotImplementedException`. Stub ang mga ito sa prop at avatar. |

## Mga pangalan sa Unity 2022 na wala nang binding sa laro

Binuo ang CCK WASM module gamit ang lumang set ng mga binding ng laro para sa Unity 2022, kaya nasa module pa rin ang mga pangalan mula roon. Tinanggal ang set na iyon sa kasalukuyang build ng laro kaya 125 sa mga host function na ito ang wala na sa dalawang linker. Nagko-compile at naglo-load pa rin ang script na gumagamit ng isa sa mga ito. Walang lamang stub ang tawag sa world, prop at avatar. Wala itong ginagawa, at nagbabalik ito ng `0`, `false`, vector na puro zero, o object na may handle na `0`, nang walang error. Wala ring binding ang mga pangalan sa Unity 6 na pumalit sa ilan sa mga ito (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`). Minarkahan sa page ng bawat miyembro sa [Reperensiya ng mga Type](/wasm/api/types/) na wala itong ginagawa. Fina-flag din ito ng [validator](../validator.mdx).

| Tinanggal | Puwedeng ipalit |
| --- | --- |
| `Rigidbody.velocity` | Basahin gamit ang `rb.GetPointVelocity(rb.worldCenterOfMass)`. Baguhin gamit ang `rb.AddForce(target - current, ForceMode.VelocityChange)`. Gumagana pa rin ang `angularVelocity`. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | Itakda ang damping at mass sa Inspector, o gamitin ang `mass` na may binding pa rin. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | Gamitin ang `AddForce` at `bodyType`. Itakda ang damping sa Inspector. |
| `ArticulationBody.velocity` | Walang kapalit na may binding. |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | Direktang ikumpara ang mga object, gamitin ang `GetHashCode()`, o basahin ang `RaycastHit.collider`. |
| `PhysicMaterial` (bawat miyembro) | Itakda ang material sa collider sa editor. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | Walang kapalit na may binding. |
| `Physics2D` `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, at ilang overload ng `RaycastNonAlloc` at `GetRayIntersectionNonAlloc` | Mga cast na nag-a-allocate ng memory, gaya ng `Physics2D.Raycast` at `Physics2D.BoxCast`. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, at mga field ng `AreaEffector2D` at `PointEffector2D` na `drag` at `angularDrag` | Walang kapalit na may binding. |
| `Light.shape`, `Light.cookieSize` | Itakda ang mga ito sa Inspector. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | Walang kapalit na may binding. |
| `OffMeshLink` (bawat miyembro), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | `NavMeshLink` mula sa `Unity.AI.Navigation`. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | Itakda ang wrapping at kerning sa Inspector. Gumagana pa rin ang `SetText(string)` at `text`. |
| `TMP_Asset` `hashCode`, `instanceID`, `materialHashCode`, `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, `TMP_CharacterInfo` `spriteAsset` at `spriteIndex`, `TMP_TextInfo.Clear`, `ClearLineInfo` | Walang kapalit na may binding. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced` na may `LightProbeProxyVolume`, `BaseMeshEffect.ModifyMesh(Mesh)` | Ang iba pang overload ng parehong miyembro. |

## Mga binding na limitado ang access

May binding ang mga ito pero nililimitahan ng pagsusuri ng saklaw ang puwede mong gawin.

May binding ang `GameObject.Find` para sa bawat uri ng content at puwede itong magbalik ng object mula sa ibang content. May saklaw na `ExternalContent` ang mga object na iyon, kaya puwede mong basahin ang mga ito pero hindi mo mababago. Kailangang nasa sarili mong content ang target ng `Object.Destroy` at `DestroyImmediate`.

`None` ang saklaw ng mga prefab asset. Hinaharang ang bawat tawag na gumagamit ng handle sa prefab asset, kasama ang pagbasa. Sa pamamagitan lang ng `Instantiate` mo magagamit ang prefab asset, at para lang ito sa world.

## ScriptableObject

Walang suporta rito. Lumalabas lang ang `ScriptableObject` bilang isang base type na nire-reference. Wala itong binder, at hindi isinasama sa module ang field na may hawak na `ScriptableObject`. Ilagay ang data na pinagsasaluhan sa mga class na may `[WasmSerialized]` sa isang `WasmBehaviour` o sa mga ordinaryong field ng behaviour na pang-config. Tingnan ang [Serialization](../serialization.md).

## System.IO

Walang filesystem. Mga stub sa `WasmStubs` ang mga WASI import at ganito ang ginagawa ng mga ito.

| Import | Ginagawa |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | Nagbabalik ng `8` (`EBADF`) |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Nagbabalik ng `0` pero walang inilalabas na data |
| `environ_get`, `environ_sizes_get` | Nagbabalik ng `0` na walang laman ang output |
| `clock_time_get` | Nagbabasa sa aktuwal na clock |
| `random_get`, `mono_wasm_browser_entropy` | Pinupunan ang buffer mula sa `System.Random` |
| `sched_yield`, `poll_oneoff` | Nagbabalik ng `0` |

Para mapanatili ang data ng world sa pagitan ng mga session, gamitin ang [Storage ng File](../file-storage.md). Kumukuha ang `random_get` mula sa `System.Random`, kaya hindi ligtas gamitin ang entropy nito sa cryptography.

## System.Net at mga socket

Walang direktang access sa TCP, UDP o HTTP. Gamitin ang [Networking](../networking.md) para makipag-ugnayan sa ibang manlalaro sa instance. May mga pahintulot sa world na `HttpApiAllowed` at `HttpAllowedDomains`, pero walang katumbas na HTTP host function sa build na ito. Tingnan ang [Mga Pahintulot sa World](../world-permissions.md).

## Mga proseso, P/Invoke at Reflection.Emit

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | Walang suporta sa subprocess. |
| `[DllImport]` | Mga function lang na dine-define ng linker ng CVR ang puwedeng i-import ng module. Mapupunta sa walang lamang stub ang iba. |
| `System.Reflection.Emit` | Hindi compatible sa NativeAOT toolchain. Itinatakda rin ng nabuong project ang `IlcDisableReflection` maliban kung i-enable mo ang reflection sa `CCKWasmProjectDescriptor`. Lumalaki nang husto ang module kapag naka-enable ang reflection. |

## Mga thread at async

Naka-disable ang WASM threads sa config ng Wasmtime, kaya hindi makapagsisimula ng aktuwal na thread ang `System.Threading.Thread`. Nagko-compile ang `Task` at `async`, pero tumatakbo ang lahat sa iisang thread ng VM habang isinasagawa ang tawag sa event na nagsimula nito. Nagti-throw din ng `InvalidOperationException` ang bawat binding ng Unity at CVR kapag tinawag ito mula sa labas ng main thread.

## Mga event na hindi dini-dispatch

Hindi dini-dispatch ng host ang `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` o `OnConnectedToServer`. Tingnan ang [Mga Event](../events.md).

## Buod

| Gusto mong gawin | Gamitin |
| --- | --- |
| Magbasa o magsulat ng file | [Storage ng File](../file-storage.md) (sa world, kailangan ng pahintulot) |
| Magpadala ng data sa ibang manlalaro | [Networking](../networking.md) |
| Magbasa ng input mula sa keyboard o mouse | `Input` sa world, [CVR Input](cvr-input.md) sa lahat ng uri ng content |
| Mag-spawn ng object sa runtime | `Instantiate` sa world lang |
| Basahin ang identity ng user | `Player.GetUserId()` na may pahintulot sa world na `AccessUserIdentity` |
| Mag-load ng asset sa runtime | I-reference ang asset sa build time |
| Magpatakbo ng code sa ibang thread | Walang suporta |

## Mga kaugnay na page

Nakalista sa [Saklaw ng mga Binding](bindings-surface.mdx) ang lahat ng may binding. Nasa [Saklaw ng UnityEngine](unity-surface.md) ang mga miyembro na para lang sa world at ang mga pagsusuring naglilimita sa mga tawag. Ipinaliliwanag sa [Mga Pahintulot](../permissions.md) kung bakit puwede pa ring mag-throw ng exception ang tawag na may binding.
