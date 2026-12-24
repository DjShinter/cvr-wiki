---
title: Mga API na Hindi Available
description: Mga API na hindi magagamit ng mga CVR WASM script sa CCK 4.0.3-Preview.2-WASM, ang resulta ng pagtawag sa mga ito, at ang mga posibleng kapalit.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "44e37b56b9ce"
---

Mga type lamang ng Unity na may binder, mga host function ng `CVR` at ilang WASI stub ang maaaring tawagin ng WASM script. Sa labas ng saklaw na ito, maaaring mabigong mag-compile ang script para sa guest runtime o mapunta ang tawag sa stub na walang ginagawa at nagbabalik ng mga resultang naka-zero. Nakalista rito ang mga limitasyong pinakamalamang na makaharap sa pag-script, pati ang mga posibleng kapalit.

## Resulta ng pagtawag sa API na walang binding [#how-a-missing-api-behaves]

Allowlist ang sinusunod ng linker, kaya gagana lamang ang tawag kung naka-define ang import sa linker na ginagamit ng content. Nagmumula ang mga definition ng import sa mga awtomatikong binuong binder ng Unity sa `WasmScripting.Bindings.*` (tingnan ang [Saklaw ng mga Binding](bindings-surface.mdx)), sa mga host function ng `CVR` (tingnan ang [Mga Host Function ng CVR](cvr-bindings.md)) at sa mga stub ng WASI at runtime sa `WasmStubs`.

Bago gumawa ng instance ng module, nilalagyan ng stub na walang ginagawa ang bawat import na kailangan ng module ngunit wala sa linker (`WasmVM.FillNonLinkedWithEmptyStubs`). Nire-reset ng stub ang resulta, kaya `0`, `false`, struct na puro zero o string na walang laman ang ibinabalik ng tawag at walang inilalabas na exception. Kung object ang dapat ibalik, handle na `0` ang resulta at binabalot ito ng module bilang object. Dahil `-1` lamang ang kumakatawan sa null, papasa pa rin ang resulta sa null check. Ganito rin ang nangyayari kapag tumawag ang avatar o prop script sa function na para lamang sa world, dahil walang katumbas na import sa prop linker. Tingnan ang seksiyong [Dalawang linker](unity-surface.md#two-linkers) sa pahinang Saklaw ng mga Binding ng UnityEngine.

## UnityEngine.Application [#unityengineapplication]

Walang binding para sa type na ito.

| Member | Katumbas na paraan |
| --- | --- |
| `Application.platform`, `version`, `productName` | Hindi magagamit ang mga ito. Sa pag-compile, gamitin ang mga define na `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` at `_WORLD` upang piliin kung aling bahagi ng code ang isasama. |
| `Application.Quit`, `OpenURL` | Hindi magagamit ang mga ito dahil CVR ang may kontrol sa proseso. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Hindi magagamit ang mga ito. Gamitin ang [Storage ng File](../file-storage.md) bilang kapalit. |

## UnityEngine.Input (mga avatar at prop) [#unityengineinput-avatars-and-props]

Sa mga world script lamang magagamit ang binding ng `Input`, kabilang ang `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` at mga kaugnay na member. Habang hinaharang ng CVR ang input, gaya ng kapag nasa menu ang focus, `0`, `false` o string na walang laman ang ibinabalik ng bawat isa.

Dahil walang binding ng `Input` para sa mga avatar at prop script, gamitin ang input API ng CVR (tingnan ang [CVR Input](cvr-input.md)) o mga component para sa interaksiyon na may persistent na UnityEvent (tingnan ang [Pag-redirect ng mga Event ng Unity](../unity-events-rewiring.md)). Kahit sa world, mas angkop ang input API ng CVR para basahin ang mga button ng VR controller, dahil limitado ang impormasyong nakukuha ng `Input` mula sa mga ito.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle [#unityenginescreen-playerprefs-resources-assetbundle]

Wala sa mga type na ito ang may binding.

| Uri | Mga detalye |
| --- | --- |
| `Screen` | Ang CVR mismo ang namamahala sa window. |
| `PlayerPrefs` | Para sa world, gamitin ang [Storage ng File](../file-storage.md). Walang storage ang mga avatar at prop para mapanatili ang data sa pagitan ng mga session. |
| `Resources.Load`, `AssetBundle` | Mga asset lamang na kasama sa na-upload na content ang maaaring i-load. Sa mga naka-serialize na field ilagay ang mga reference sa asset. |

## UnityEngine.SceneManagement [#unityenginescenemanagement]

Walang binding para sa namespace na ito, kasama ang struct na `Scene` na magagamit pa sa mga naunang build. Ang CVR mismo ang naglo-load ng mga scene ng world.

## Mga audio mixer at AudioListener [#audio-mixers-and-audiolistener]

Wala nang binding para sa `AudioMixer`, `AudioMixerSnapshot` at `AudioListener`. Makukuha lamang ang `AudioMixerGroup` bilang value ng `AudioSource.outputAudioMixerGroup`, at maitatakda lamang ang value kung ang audio source at mixer group ay nasa content din ng script. Awtomatikong idinadaan sa mixer group ng world ang `AudioSource` na idinagdag sa runtime o pinatugtog gamit ang `AudioSource.PlayClipAtPoint`.

## Mga coroutine at yield instruction [#coroutines-and-yield-instructions]

Dahil walang binder para sa `Coroutine`, `MonoBehaviour.StartCoroutine` at mga type na `WaitFor*`, patakbuhin mula sa `Update` ang code na kailangang gumana sa takdang oras gamit ang mga timer ng script, o gumamit ng maliit na state machine na ina-update mismo ng script sa bawat tick.

## Limitadong saklaw ng UnityEngine.Rendering [#most-of-unityenginerendering]

Siyam na type lamang sa Rendering ang may binding. Ang mga ito ay `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` at `SphericalHarmonicsL2`. Inalis na ang `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters`, mga type para sa ray tracing mula sa `UnityEngine.Experimental.Rendering` at iba pang kasama sa mga naunang build. Sa world lamang maaaring magkabit ng command buffer sa camera.

## Mga API na para lamang sa world [#world-only-apis]

Sa world linker lamang naka-define ang mga API na ito, kaya sa mga stub na walang ginagawa napupunta ang mga tawag mula sa avatar o prop.

| Pangkat | Mga API |
| --- | --- |
| Paggawa ng object | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, mga constructor ng render texture at lahat ng constructor ng texture maliban sa `Texture2D` na may walong argument, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Mga setter ng global na state | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, mga setting para sa shadow sa `QualitySettings`, pati data at mga link ng NavMesh |
| GPU at direktang pag-render | `Graphics.Blit` at lahat ng overload ng `Graphics.DrawMeshInstanced` maliban sa may labindalawang argument na nagtatapos sa `LightProbeProxyVolume`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, mga constructor ng `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Input at mga avatar | `Input`, `AvatarBuilder` |
| Mga API ng CVR para sa world | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Makikita ang kumpletong listahan sa seksiyong [Mga miyembrong para lang sa world](unity-surface.md#world-only-members) sa pahinang Saklaw ng mga Binding ng UnityEngine.

## Mga hindi gumaganang API na deklarado sa module [#in-the-module-but-not-callable]

Dahil magkaiba ang mga pangalang sinusuportahan ng CCK WASM module at ng build ng laro, may ilang API na hindi gumagana sa anumang uri ng content.

| API | Resulta ng tawag sa kasalukuyang build ng laro |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` at iba pa) | May deklarasyon sa module, ngunit walang import na `CVRClone_*` sa alinmang linker. Kaya sa stub napupunta ang bawat tawag mula sa world, prop o avatar. Nagbabalik ang `Create` ng clone na may handle na `0` kahit walang object na nako-clone. |
| `UnityEngine.PhysicsMaterial` | May binding sa laro ang `PhysicsMaterial`, ang pangalan sa Unity 6. Sa module, `PhysicMaterial` lamang ang kinikilalang pangalan dahil iyon ang gamit sa Unity 2022, kaya hindi magko-compile ang code na gumagamit ng `PhysicsMaterial`. Maaaring gamitin ang `PhysicMaterial` dahil ipinapasa ng mga import para sa compatibility ang mga tawag nito sa `PhysicsMaterial`. Sa world at prop, gumagana ang `new PhysicMaterial()` at ang mga property nito para sa friction at bounciness. Maaari ring italaga ang material sa collider na nasa mismong content na nagpapatakbo ng script (tingnan ang [Mga pangalan mula sa Unity 2022](#unity-2022-names)). |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | May mga binding na laging naglalabas ng `NotImplementedException`. Bilang kapalit, gamitin ang `LocalPlayer.CharacterController.SetPosition` at `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | May binding para sa world ang mga ito, ngunit bawat tawag ay naglalabas ng `NotImplementedException`. Sa prop at avatar, sa stub napupunta ang mga tawag. |

## Mga pangalan mula sa Unity 2022 [#unity-2022-names]

Binuo ang CCK WASM module para sa Unity 2022, kaya ginagamit pa nito ang mga dating pangalan (`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` at iba pa), samantalang Unity 6 ang ginagamit ng laro. Para gumana ang mga pangalang iyon, inirerehistro ng laro sa world linker at prop linker ang mga import para sa compatibility mula sa `WasmScripting.Bindings.Legacy2022.Legacy2022Links` sa `Assembly-CSharp.dll`. Kaya magagamit ang mga pangalang ito sa world at prop, at dumaraan pa rin ang mga tawag sa karaniwang pagsusuri ng access. Ang `velocity`, `drag` at `angularDrag` ay tumutugma sa `linearVelocity`, `linearDamping` at `angularDamping` ng Unity 6. Nasa seksiyong [Mga import para sa compatibility](unity-surface.md#compatibility-imports) ng pahinang Saklaw ng mga Binding ng UnityEngine ang kumpletong listahan at ang mga katumbas na member.

May ilang sitwasyong may ibang resulta o karagdagang limitasyon.

| Sitwasyon | Resulta |
| --- | --- |
| Paggamit ng pangalan mula sa Unity 6 gaya ng `Rigidbody.linearVelocity`, `Rigidbody.linearDamping`, `Rigidbody.angularDamping`, `TMP_Text.textWrappingMode` o `PhysicsMaterial` | Hindi magko-compile ang script dahil wala sa module ang member na iyon. Ang pangalan mula sa Unity 2022 ang magagamit. |
| `TMP_TextInfo.Clear` o `ClearLineInfo` | May binding ang mga ito, pero sinusuri lamang ng laro ang access at wala itong binubura. |
| `Object.GetInstanceID` sa object mula sa ibang content | Naglalabas ng `WasmAccessDeniedException` dahil kailangan ang saklaw na `Self`. Para sa object mula sa ibang content, maaaring direktang ihambing ang mga object o gamitin ang `GetHashCode()`. |
| Paggamit ng alinman sa mga pangalang ito sa script ng avatar | Naglalabas ng exception, gaya ng bawat member na dumaraan sa pagsusuri ng access (tingnan ang [Mga Pahintulot](../permissions.md)). |
| Paggamit ng mga member ng `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` o `PointEffector2D` sa prop | May binding ang mga tawag, pero sa world lamang pinananatili ng laro ang mga component na ito, kaya walang ganoong component sa prop na maaaring paggamitan ng mga tawag. |

## Mga binding na limitado ang access [#things-that-exist-but-are-restricted]

May binding ang mga API na ito, at ang resulta ng pagsusuri ng saklaw ang nagtatakda kung anong operasyon ang pinapayagan.

May binding ang `GameObject.Find` sa lahat ng uri ng content at maaari itong magbalik ng mga object mula sa ibang content. `ExternalContent` ang saklaw ng mga object na iyon, kaya pinapayagan lamang ang pagbasa sa mga ito. Para sa `Object.Destroy` at `DestroyImmediate`, kailangang nasa content kung saan tumatakbo ang script ang target na object.

Dahil `None` ang saklaw ng mga prefab asset, hinaharang ang lahat ng tawag na gumagamit ng handle ng isang prefab asset, pati ang mga tawag para sa pagbasa. Magagamit lamang ang prefab asset sa pamamagitan ng `Instantiate`, na para lamang sa world.

## ScriptableObject [#scriptableobject]

Walang suporta para sa `ScriptableObject`, na lumilitaw lamang bilang base type na tinutukoy ng reference. Wala itong binder at hindi isinasama sa module ang field na may hawak na `ScriptableObject`. Para sa data na pinagsasaluhan, gamitin ang mga class na may `[WasmSerialized]` sa isang `WasmBehaviour` o ang mga karaniwang field ng behaviour para sa configuration. Tingnan ang [Serialization](../serialization.md).

## System.IO [#systemio]

Walang filesystem na magagamit. Ang mga WASI import ay mga stub sa `WasmStubs` na gumagana ayon sa talahanayan.

| Import | Resulta ng tawag |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | `8` (`EBADF`) ang ibinabalik |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | `0` ang ibinabalik at walang nalilikhang data |
| `environ_get`, `environ_sizes_get` | `0` ang ibinabalik, na may output na walang laman |
| `clock_time_get` | Kinukuha ang oras mula sa aktuwal na clock |
| `random_get`, `mono_wasm_browser_entropy` | Pinupunan ang buffer ng data mula sa `System.Random` |
| `sched_yield`, `poll_oneoff` | `0` ang ibinabalik |

Gamitin ang [Storage ng File](../file-storage.md) para mapanatili ang data sa world sa pagitan ng mga session. Kumukuha ng data ang `random_get` sa `System.Random`, kaya hindi ligtas para sa cryptography ang entropy na ibinibigay nito.

## System.Net at mga socket [#systemnet-and-sockets]

Dahil walang direktang access sa TCP, UDP o HTTP, gamitin ang [Networking](../networking.md) upang makipag-ugnayan sa ibang manlalaro sa instance. Nasa world ang mga pahintulot na `HttpApiAllowed` at `HttpAllowedDomains`, ngunit walang kaukulang HTTP host function sa build na ito. Tingnan ang [Mga Pahintulot sa World](../world-permissions.md).

## Mga proseso, P/Invoke at Reflection.Emit [#processes-pinvoke-and-reflectionemit]

| API | Saklaw ng suporta |
| --- | --- |
| `System.Diagnostics.Process` | Hindi maaaring magpatakbo ng subprocess. |
| `[DllImport]` | Mga function lamang na naka-define sa linker ng CVR ang maaaring i-import ng module. Sa mga stub na walang ginagawa napupunta ang natitirang mga import. |
| `System.Reflection.Emit` | Hindi ito gumagana sa NativeAOT toolchain. Itinatakda rin ng awtomatikong binuong project ang `IlcDisableReflection` maliban kung naka-enable ang reflection sa `CCKWasmProjectDescriptor`. Kapag naka-enable ang reflection, lumalaki nang husto ang module. |

## Mga thread at async [#threads-and-async]

Dahil hindi naka-enable ang mga WASM thread sa configuration ng Wasmtime, hindi makapagsisimula ng aktuwal na thread ang `System.Threading.Thread`. Nako-compile ang code na gumagamit ng `Task` at `async`, ngunit tumatakbo ang lahat sa iisang thread ng VM habang pinoproseso pa ang tawag sa event na nagpasimula nito. Naglalabas din ng `InvalidOperationException` ang bawat binding ng Unity at CVR kapag tinawag mula sa ibang thread bukod sa main thread.

## Mga event na hindi dini-dispatch [#disallowed-events]

Hindi kailanman dini-dispatch ng host ang `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` o `OnConnectedToServer`. Tingnan ang [Mga Event](../events.md).

## Buod [#summary]

| Gawain | Paraan |
| --- | --- |
| Pagbasa o pagsulat ng file | [Storage ng File](../file-storage.md) sa world, kung may pahintulot |
| Pagpapadala ng data sa ibang manlalaro | [Networking](../networking.md) |
| Pagbasa ng input mula sa keyboard o mouse | `Input` para sa world at [CVR Input](cvr-input.md) para sa lahat ng uri ng content |
| Pag-spawn ng object sa runtime | `Instantiate` para sa world lamang. Hindi ito magagawa sa avatar o prop. |
| Pagbasa sa pagkakakilanlan ng user | `Player.GetUserId()` kung may pahintulot sa world na `AccessUserIdentity` |
| Pag-load ng asset sa runtime | Maglagay ng reference sa asset sa oras ng pag-build. |
| Pagpapatakbo ng code sa ibang thread | Hindi ito magagawa. |

## Mga kaugnay na pahina [#related]

Nasa [Saklaw ng mga Binding](bindings-surface.mdx) ang kumpletong talaan ng mga may binding. Tinalakay sa [Saklaw ng mga Binding ng UnityEngine](unity-surface.md) ang mga member na para lamang sa world at ang mga guard na naglilimita sa mga tawag. Ipinaliliwanag sa [Mga Pahintulot at Pagkontrol ng Access](../permissions.md) kung bakit maaari pa ring maglabas ng exception ang tawag kahit may binding.
