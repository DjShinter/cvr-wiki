---
title: Mga API na Hindi Available
description: Mga hindi magagamit sa ChilloutVR WASM script sa CCK 4.0.3-Preview.2-WASM, ang resulta ng pagsubok na gamitin ang mga ito (error sa build, tawag na walang ginagawa o exception), at mga puwedeng gamitin bilang kapalit.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "90d3c14866fb"
---

Tanging mga type ng Unity na may binding, ang ChilloutVR API at karaniwang C# ang magagamit sa WASM script. Nasa pahinang ito ang mga karaniwang kulang sa API, ang resulta kapag sinubukang gamitin ang mga ito at ang mga puwedeng gamitin bilang kapalit.

## Resulta ng pagtawag sa API na hindi available [#how-a-missing-api-behaves]

Kino-compile ng Unity ang script gamit ang buong Unity API, kaya tinatanggap ng editor ang ilang bagay na wala sa laro. Depende sa kung ano ang kulang ang susunod na mangyayari.

| Sitwasyon | Resulta |
| --- | --- |
| Wala sa API ng build ang type o member (`Application`, `StartCoroutine`, `FindObjectOfType` at iba pa sa pahinang ito) | Nabibigo ang build dahil sa CS0103, CS0117, CS0246 o CS1061, kahit na-compile ng Unity ang script |
| Naroon ang member pero para lamang sa world, at nasa prop o avatar ang script | Nako-compile ito at walang ginagawa. Ibinabalik ang 0, `false`, struct na puno ng zero, `null` (pati para sa mga string at array mula sa mga member ng Unity), o object na hindi totoong object |
| Naroon ang member pero hindi ito sinusuportahan ng laro | Naglalabas ito ng exception o walang ginagawa sa lahat ng uri ng content, tingnan ang [Mga API sa module na hindi puwedeng tawagin](#in-the-module-but-not-callable) |

Ipinaliliwanag sa [Reperensiya ng API](index.md#when-a-call-does-not-work-where-you-are) ang bawat resulta at ang mga mensahe ng error.

## Application, Screen, PlayerPrefs at pag-load [#application-screen-playerprefs-and-loading]

Walang binding ang alinman sa mga ito, kaya nabibigo ang pag-build ng code na gumagamit sa mga ito.

| API | Kapalit |
| --- | --- |
| `Application.platform`, `version`, `productName` | Paghiwa-hiwalayin ang code ayon sa uri ng content sa oras ng pag-build gamit ang `#if CVR_SCRIPTING_CONTEXT_WORLD`, `_PROP` o `_AVATAR`, o tawagin ang `WasmUtils.GetObjectContext()` |
| `Application.Quit`, `OpenURL` | Hindi posible. Ang laro ang may kontrol sa process |
| `Application.persistentDataPath`, `streamingAssetsPath`, `PlayerPrefs` | [Storage ng file](../file-storage.md) sa mga world. Walang storage ang mga prop at avatar |
| `Screen`, `Cursor` | Hindi available. Pag-aari ng laro ang window |
| `Resources.Load`, `AssetBundle` | Maglagay ng mga reference sa asset sa mga field ng script. Hindi makapag-load ang content ng mga asset na hindi kasama sa pag-upload nito |
| `SceneManager`, `Scene` | Hindi available. Ang laro mismo ang naglo-load ng mga scene ng world |

## Paghahanap ng mga object [#finding-objects]

Gumagana ang `GameObject.Find(string)` sa mga world at prop at naghahanap sa mga aktibong object sa bawat naka-load na scene. Kaya maaari itong magbalik ng mga object mula sa ibang content, na puwedeng basahin pero hindi baguhin. Wala sa build ang `GameObject.FindWithTag`, `FindGameObjectsWithTag`, `Object.FindObjectOfType`, `FindObjectsOfType`, `FindFirstObjectByType`, `FindObjectsByType` at `DontDestroyOnLoad`. Maglagay ng mga reference sa mga kailangang object sa mga field, o maghanap sa ilalim ng sariling root gamit ang `Transform.Find` at `GetComponentsInChildren<T>()`.

## Input sa mga prop at avatar [#input-in-props-and-avatars]

Para lamang sa world ang `UnityEngine.Input`. Sa mga prop at avatar, nako-compile ang bawat pagbasa at nagbabalik ng `0`, `false`, o `null` para sa `Input.inputString`. Basahin ang mga kontrol ng manlalaro gamit ang [CVR Input](cvr-input.md), na gumagana sa lahat ng uri ng content, o gumamit ng mga component para sa interaksiyon na may UnityEvent (tingnan ang [Pag-redirect ng mga UnityEvent](../unity-events-rewiring.md)).

## Mga audio mixer at AudioListener [#audio-mixers-and-audiolistener]

Walang binding ang `AudioMixer`, `AudioMixerSnapshot` at `AudioListener`. Magagamit lamang ang `AudioMixerGroup` bilang value ng `AudioSource.outputAudioMixerGroup`, at para maitakda ito, kailangang parehong kabilang sa sariling content ang source at group. Sa output para sa mga sound effect ng world dinadala ang audio mula sa `AudioSource` na idinagdag ng world script sa runtime, pati ang ginagamit ng `AudioSource.PlayClipAtPoint`.

## Mga coroutine at Invoke [#coroutines-and-invoke]

Wala sa build ang `StartCoroutine`, `Invoke`, `InvokeRepeating`, `Coroutine` at mga type na `WaitFor*`. Gamitin ang `Update` na may sariling timer para sa mga gawaing may takdang oras, o magpatakbo roon ng maliit na state machine sa bawat tick.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Blinker : WasmBehaviour
{
    public GameObject lamp;
    public float interval = 0.5f;
    float next;

    void Update()
    {
        if (Time.time < next) return;   // a timer in Update instead of a coroutine or Invoke
        next = Time.time + interval;
        lamp.SetActive(!lamp.activeSelf);
    }
}
```

## Limitadong saklaw ng UnityEngine.Rendering [#most-of-unityenginerendering]

Siyam na type ng `UnityEngine.Rendering` ang may binding: `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` at `SphericalHarmonicsL2`. Walang binding ang `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` at mga type para sa ray tracing. Sa world lamang puwedeng ikabit ang command buffer sa camera.

## Mga API na para lamang sa world [#world-only-apis]

Naroon ang mga API na ito, pero sa mga world script lamang magagamit. Nako-compile ang mga ito sa mga avatar at prop pero walang ginagawa.

| Pangkat | Mga API |
| --- | --- |
| Paggawa ng object | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, mga constructor ng render texture, bawat constructor ng texture maliban sa isa na may walong argument para sa `Texture2D`, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Shared na state | Mga setter ng `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, mga setter para sa shadow sa `QualitySettings`, data at mga link ng NavMesh |
| GPU at direktang pag-render | `Graphics` (maliban sa isang overload ng `DrawMeshInstanced`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, mga constructor ng `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Mga setting ng audio source | Mga setter ng `AudioSource.priority` at `AudioSource.spatialize` (gumagana ang pagbasa sa mga ito sa prop) |
| Input at mga avatar | `Input`, `AvatarBuilder` |
| ChilloutVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Nasa [Mga member na para lamang sa world](unity-surface.md#world-only-members) ang buong talaan.

## Mga API sa module na hindi puwedeng tawagin [#in-the-module-but-not-callable]

Nasa isa lamang sa dalawang pinagdaraanan ng pag-compile ng script ang mga pangalang ito, o nasa pareho pero hindi gumagana sa laro.

| API | Resulta sa kasalukuyang build ng laro |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` at iba pa) | Naroon sa build pero wala sa Unity, kaya hindi nako-compile sa Unity ang script na gumagamit nito. Kahit sa build, walang ginagawa sa laro ang bawat tawag, at nagbabalik ang `Create` ng clone na hindi totoong object |
| `CVR.CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera` | Naroon sa Unity pero wala sa build, kaya nabibigo ang build. Tingnan ang [Mga camera ng CVR](cvr-camera.md) |
| `CVR.WasmVM` (`GetThisVM`, `SendMessage`, `SubscribeToMessage` at iba pa) | Naroon sa build pero wala sa Unity. Walang ginagawa ang bawat member at nagbabalik ng `null` o `0` |
| `CVR.CVRUtils.CrashVM()` | Naroon sa build pero wala sa Unity, kaya ilagay ang tawag sa loob ng `#if CVR_SCRIPTING_ENVIRONMENT`. Gumagana ito sa laro at pinatitigil ang bawat script ng sariling world o ng kopya ng prop o avatar na iyon sa client na ito hanggang sa muling mag-load ang content (tingnan ang [Mga limitasyon](../limits.md#what-a-call-that-runs-over-does)) |
| `catch (WasmAccessDeniedException)` | Naroon ang class sa Unity pero wala sa pangalang iyon sa build, kaya nabibigo ang build. Saluhin ang `Exception` |
| `UnityEngine.PhysicsMaterial` | Nabibigo ang build. Isulat ang pangalan mula sa Unity 2022 na `PhysicMaterial`, na gumagana sa mga world at prop (tingnan ang [Mga pangalan mula sa Unity 2022](#unity-2022-names)) |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Palaging naglalabas ng exception. Itinatala ng laro ang `NotImplementedException` sa log, pero exception na may mensaheng `The method or operation is not implemented.` ang natatanggap ng script (error sa access kung avatar), kaya saluhin ang `Exception`. Gamitin ang `LocalPlayer.CharacterController.SetPosition` at `SetRotation` |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Para lamang sa mga world script, at palaging naglalabas doon ng parehong error na hindi pa naipatupad ang member, kaya saluhin ang `Exception`. Sa prop o avatar, nagbabalik ang `GetCurrentWorld` ng object na hindi totoong object, at ang `Name` at `ContentId` ay naglalabas ng `ArgumentNullException` |
| `Networking.GetInstanceOwner()` | Nagbabalik ng player object na hindi totoong manlalaro, tingnan ang [Networking](../networking.md) |
| `AudioSource.SetSpatializerFloat` | Walang ginagawa sa anumang uri ng content at nagbabalik ng `false`. Gumagana pa rin ang pagbasa gamit ang `GetSpatializerFloat`. I-adjust ang 3D sound gamit ang `spatialBlend`, `spread`, `minDistance` at `maxDistance` |
| `GameObject.AddComponent<T>()` gamit ang isa sa mga sariling class na `WasmBehaviour` | Naglalabas ng exception sa mga world at prop. Gumagana ito sa Play Mode ng Unity, kaya sa test lamang sa laro makikita ang error. Ilagay ang behaviour sa object sa Unity at i-on ito gamit ang `enabled` kapag kailangan |
| `[DefaultExecutionOrder]`, `[WasmRuntimeInitializeOnLoadMethod]` | Tingnan ang [Mga Attribute na Magagamit sa WASM](available-attributes.md) |

## Mga pangalan mula sa Unity 2022 [#unity-2022-names]

Mula sa Unity 2022 ginawa ang CCK WASM module, kaya lumang mga pangalan ang available rito (`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` at iba pa) habang Unity 6 ang pinapatakbo ng laro. Itinutugma ng laro ang mga pangalang ito sa mga member ng Unity 6, kaya ang `velocity`, `drag` at `angularDrag` ang kumokontrol sa `linearVelocity`, `linearDamping` at `angularDamping`. Gumagana ang mga ito sa mga world at prop alinsunod sa mga karaniwang patakaran para sa sariling content. Nasa [Mga pangalan mula sa Unity 2022](unity-surface.md#unity-2022-names) sa pahinang Saklaw ng mga Binding ng UnityEngine ang buong talaan.

| Sitwasyon | Resulta |
| --- | --- |
| Paggamit ng pangalan mula sa Unity 6 gaya ng `Rigidbody.linearVelocity`, `linearDamping`, `angularDamping`, `TMP_Text.textWrappingMode` o `PhysicsMaterial` | Nabibigo ang build. Gamitin ang pangalan mula sa Unity 2022 |
| `TMP_TextInfo.Clear` o `ClearLineInfo` | Tumatakbo pero walang nililinis |
| `Object.GetInstanceID` sa object mula sa ibang content | Naglalabas ng exception dahil kailangang kabilang sa sariling content ang object. Paghambingin ang mga object gamit ang `==` o gamitin ang `GetHashCode()` |
| Alinman sa mga pangalang ito sa avatar script | Naglalabas ng exception, gaya ng bawat member na may pagsusuri ng access |
| `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` o `PointEffector2D` sa prop | Naroon ang mga member, pero sa mga world lamang pinapanatili ng laro ang mga component na ito, kaya walang ganoong component sa prop na puwedeng gamitin sa mga tawag |

## Mga binding na limitado ang access [#bound-but-restricted]

Gumagana ang mga ito nang may limitasyon. Sa `Object.Destroy` at `DestroyImmediate`, kailangang kabilang sa sariling content ang object. Puwedeng basahin ng mga tawag ang mga object mula sa ibang content, pero hindi puwedeng baguhin ang mga ito. Tinatanggihan sa bawat tawag ang prefab asset na wala sa anumang scene, pati sa pagbasa at sa `Instantiate`. Para mag-spawn ng mga kopya sa world, maglagay ng naka-disable na template object sa scene ng world at gumawa ng mga instance nito.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Spawner : WasmBehaviour
{
    public GameObject template;   // a disabled object in this world's scene, not a prefab asset

    [ExternallyVisible]
    public void SpawnOne()
    {
        GameObject copy = Instantiate(template, transform.position, transform.rotation);
        copy.SetActive(true);
    }
}
```

## ScriptableObject at Gizmos [#scriptableobject-and-gizmos]

Nako-compile ang `ScriptableObject`, pero wala itong member na may binding, kaya hindi mababasa ng script ang data sa isang ScriptableObject asset. Ilagay ang shared na mga setting sa mga class na `[Serializable]` at `partial` o sa behaviour para sa mga setting (tingnan ang [Serialization](../serialization.md#your-own-classes-and-structs)). Naroon ang `Gizmos` para ma-build ang code na may `OnDrawGizmos`, pero walang ginagawa ang bawat tawag sa `Gizmos` sa laro.

## Mga file, network at access sa system [#files-network-and-system-access]

Walang file system. Nako-compile ang `System.IO`, pero walang naisusulat sa disk. I-save ang data gamit ang [Storage ng file](../file-storage.md) sa mga world. Wala ring access sa network maliban sa [Networking](../networking.md) sa pagitan ng mga kopya ng script. Walang socket at walang HTTP. Naroon ang mga pahintulot sa world na `HttpApiAllowed` at `HttpAllowedDomains`, pero walang HTTP API para sa mga ito sa kasalukuyang build ng laro.

Mula sa aktuwal na mga orasan ang binabasa ng `DateTime.UtcNow` at `Stopwatch`. Ang mga random na value na hinihingi ng runtime sa system, gaya ng mula sa `Guid.NewGuid()`, `RandomNumberGenerator` at mga default na seed, ay mula sa generator na hindi cryptographically secure, kaya huwag itong gamitin para sa mga secret. Magsulat ng output gamit ang `Debug.Log`, na napupunta sa log ng laro.

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | Walang mga process |
| `[DllImport]` | Nako-compile, pero naglalabas ng `PlatformNotSupportedException` ang pagtawag sa method (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`). Walang native na code na matatawag |
| `System.Reflection.Emit` | Hindi sinusuportahan ng compiler na ginagamit ng CCK. Naka-off ang karaniwang reflection maliban kung i-enable ito sa `CCKWasmProjectDescriptor`, na nagpapalaki nang husto sa module |
| `System.Threading.Thread`, `Task`, `async` | Nako-compile, pero iisa ang thread ng script, kaya walang sabay-sabay na pagpapatakbo. Kailangang mula sa main thread ang bawat tawag sa Unity at CVR |

## Mga event na hindi kailanman tumatakbo [#events-that-never-run]

Hindi kailanman tinatawag ng laro ang `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` o `OnConnectedToServer` sa isang `WasmBehaviour`. Tingnan ang [Mga Event](../events.md) para sa mga tinatawag nito.

## Buod [#summary]

| Gawain | Gamitin |
| --- | --- |
| Pagbasa o pagsulat ng file | [Storage ng file](../file-storage.md) (world, kailangan ng pahintulot ng manlalaro) |
| Pagpapadala ng data sa ibang manlalaro | [Networking](../networking.md) |
| Pagbasa ng input mula sa keyboard, mouse o controller | [CVR Input](cvr-input.md) sa lahat ng uri ng content, `Input` sa mga world |
| Pag-spawn ng mga object sa runtime | `Instantiate` ng template sa scene sa mga world. Hindi ito magagawa sa mga prop at avatar |
| Paghihintay bago magsagawa ng aksiyon | Timer sa `Update` |
| Pagbasa sa identity ng manlalaro | `Player.GetUserId()` na may pahintulot sa world na `AccessUserIdentity` |
| Pag-load ng asset sa runtime | Maglagay ng reference sa asset sa isang field bago mag-build |
| Pagpapatakbo ng gawain sa ibang thread | Hindi posible |

## Mga kaugnay na pahina [#related]

Nasa [Saklaw ng mga Binding](bindings-surface.mdx) ang talaan ng lahat ng may binding. Tinatalakay sa [Saklaw ng mga Binding ng UnityEngine](unity-surface.md) ang mga member na para lamang sa world at mga limitasyon, at ipinaliliwanag sa [Mga Pahintulot at Pagkontrol sa Access](../permissions.md) kung bakit maaari pa ring maglabas ng exception ang tawag na may binding.
