---
title: 노출되지 않은 API
description: CCK 4.0.3-Preview.2-WASM에서 CVR WASM 스크립트가 사용할 수 없는 API를 정리하고, 호출을 시도하면 어떤 결과가 나오는지와 대체 방법을 설명합니다.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

WASM 스크립트에서 사용할 수 있는 것은 바인더가 있는 Unity 타입과 `CVR` 호스트 함수, 일부 WASI 스텁뿐입니다. 그 밖의 API를 쓰면 게스트 런타임용으로 컴파일하는 단계에서 오류가 나거나, 결과를 0으로 초기화하는 빈 스텁에 연결됩니다. 이 문서는 자주 마주치는 제약과 그에 맞는 대체 방법을 정리합니다.

## 바인딩이 없는 API의 동작 [#how-a-missing-api-behaves]

호출할 수 있는 API는 허용 목록을 따르므로, 해당 콘텐츠에 쓰이는 링커에 임포트가 정의되어 있어야 호출이 동작합니다. 임포트 정의는 `WasmScripting.Bindings.*`에 자동 생성된 Unity 바인더([바인딩 목록](bindings-surface.mdx)), `CVR` 호스트 함수([CVR 호스트 함수](cvr-bindings.md)), `WasmStubs`의 WASI 및 런타임 스텁에서 가져옵니다.

모듈에 필요한 임포트가 링커에 없으면 `WasmVM.FillNonLinkedWithEmptyStubs`가 모듈을 인스턴스화하기 전에 그 자리를 빈 스텁으로 채웁니다. 스텁은 결과를 0으로 초기화하므로 예외가 발생하지 않으며, 반환 타입에 따라 `0`, `false`, 모든 값이 0인 구조체 또는 빈 문자열을 반환합니다. 오브젝트를 반환하는 호출에서는 핸들 `0`이 돌아옵니다. 모듈은 `-1`만 null로 해석해 이 핸들을 null이 아닌 오브젝트로 감싸므로, null 검사로는 스텁이 반환한 값인지 알아낼 수 없습니다. 프롭 링커에는 월드 전용 함수가 없으므로 아바타나 프롭 스크립트에서 이런 함수를 호출해도 같은 결과가 나옵니다. 콘텐츠에 따라 어느 링커를 쓰는지는 [UnityEngine 바인딩 목록의 링커 구분](unity-surface.md#two-linkers)에 나와 있습니다.

## UnityEngine.Application [#unityengineapplication]

이 타입에는 바인딩이 없습니다.

| 멤버 | 제약 및 대체 방법 |
| --- | --- |
| `Application.platform`, `version`, `productName` | 이 멤버는 사용할 수 없으므로 컴파일 시 `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP`, `_WORLD` 기호에 따라 분기합니다. |
| `Application.Quit`, `OpenURL` | CVR이 프로세스를 관리하므로 이 멤버는 사용할 수 없습니다. |
| `Application.persistentDataPath`, `streamingAssetsPath` | 이 경로는 사용할 수 없으므로 [파일 저장소](../file-storage.md)를 사용합니다. |

## UnityEngine.Input (아바타와 프롭) [#unityengineinput-avatars-and-props]

`Input`은 월드에만 바인딩되므로 월드 스크립트에서는 `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString`과 그 밖의 관련 멤버를 호출할 수 있습니다. 메뉴에 포커스가 있을 때처럼 CVR이 입력을 차단하는 동안에는 각 멤버가 반환 타입에 따라 `0`, `false` 또는 빈 문자열을 반환합니다.

아바타와 프롭 스크립트에는 `Input` 바인딩이 없으므로 [CVR 입력](cvr-input.md) API를 쓰거나 UnityEvent에 영구 리스너가 등록된 상호작용 컴포넌트를 사용합니다. 이 이벤트를 연결하는 방법은 [Unity 이벤트 재연결](../unity-events-rewiring.md)에 나와 있습니다. `Input`으로는 VR 컨트롤러의 버튼 상태를 제대로 읽기 어려워 월드에서도 CVR 입력 API가 더 적합합니다.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle [#unityenginescreen-playerprefs-resources-assetbundle]

이 타입들은 모두 바인딩에서 제외됩니다.

| 타입 | 참고 |
| --- | --- |
| `Screen` | CVR이 게임 창을 제어합니다. |
| `PlayerPrefs` | 월드에서는 [파일 저장소](../file-storage.md)를 사용합니다. 아바타와 프롭에는 데이터를 영구 저장할 수단이 없습니다. |
| `Resources.Load`, `AssetBundle` | 콘텐츠를 업로드할 때 포함한 에셋만 로드할 수 있으므로, 에셋은 직렬화된 필드를 통해 참조합니다. |

## UnityEngine.SceneManagement [#unityenginescenemanagement]

이 네임스페이스에는 이전 빌드에서 제공하던 `Scene` 구조체를 포함해 어떤 바인딩도 없으며, 월드 씬은 CVR이 직접 로드합니다.

## 오디오 믹서와 AudioListener [#audio-mixers-and-audiolistener]

`AudioMixer`, `AudioMixerSnapshot`, `AudioListener`는 바인딩에서 빠졌습니다. `AudioMixerGroup`은 `AudioSource.outputAudioMixerGroup`의 값으로만 다루며, 이 속성을 설정하려면 오디오 소스와 믹서 그룹이 둘 다 스크립트가 속한 콘텐츠 안에 있어야 합니다. 런타임에 추가한 `AudioSource`의 소리와 `AudioSource.PlayClipAtPoint`로 재생한 소리는 자동으로 월드 믹서 그룹에 연결됩니다.

## 코루틴과 yield 명령 [#coroutines-and-yield-instructions]

`Coroutine`과 `MonoBehaviour.StartCoroutine`, `WaitFor*` 타입에는 바인더가 없으므로 실행 시점을 제어할 때는 `Update`에서 자체 타이머를 관리하거나 간단한 상태 머신을 만들어 직접 갱신합니다.

## UnityEngine.Rendering에서 제한되는 타입 [#most-of-unityenginerendering]

바인딩이 있는 렌더링 타입은 `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup`, `SphericalHarmonicsL2`의 9개뿐입니다. 이전 빌드에서 제공하던 `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters`와 `UnityEngine.Experimental.Rendering`의 레이 트레이싱 타입 등은 바인딩에서 빠졌으며, 카메라에 커맨드 버퍼를 연결하는 기능은 월드에서만 사용할 수 있습니다.

## 월드 전용 API [#world-only-apis]

아래 API는 월드 링커에만 정의되어 있으므로 아바타나 프롭에서 호출하면 빈 스텁에 연결됩니다.

| 그룹 | API |
| --- | --- |
| 오브젝트 생성 | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, 텍스처 및 렌더 텍스처 생성자, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| 전역 상태 설정 | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, `QualitySettings`의 그림자 설정, NavMesh 데이터와 링크 |
| GPU 및 직접 렌더링 | `Graphics.Blit`과 `Graphics.DrawMeshInstanced`의 모든 오버로드, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` 생성자, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| 입력과 아바타 | `Input`, `AvatarBuilder` |
| CVR 월드 API | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

전체 목록은 UnityEngine 바인딩 목록의 [월드 전용 멤버](unity-surface.md#world-only-members)에 나와 있습니다.

## 모듈에 선언되었으나 동작하지 않는 API [#in-the-module-but-not-callable]

CCK WASM 모듈과 게임 빌드의 정의가 서로 달라, 일부 API는 호출 코드가 컴파일되더라도 어느 콘텐츠에서도 동작하지 않습니다.

| API | 현재 게임 빌드에서의 동작 |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` 등) | 모듈에는 선언되어 있지만 두 링커 어디에도 `CVRClone_*` 임포트가 없어 월드, 프롭, 아바타 모두에서 스텁이 호출됩니다. `Create`가 반환하는 복제본의 핸들은 `0`이며, 실제로 복제되는 오브젝트는 없습니다. |
| `UnityEngine.PhysicsMaterial`과 `PhysicMaterial` | 게임은 `PhysicsMaterial`을 바인딩하지만 모듈에는 Unity 2022에서 쓰던 `PhysicMaterial`만 있어 `PhysicsMaterial`을 참조하는 코드는 컴파일되지 않습니다. 현재 게임 빌드에는 `PhysicMaterial` 바인딩이 더 이상 없으므로 `PhysicMaterial` 호출은 모두 스텁에 연결됩니다. 스크립트로 물리 머티리얼을 생성하거나 변경할 수 없으므로 에디터에서 콜라이더에 설정합니다. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | 두 메서드 모두 바인딩은 되어 있지만 호출할 때마다 `NotImplementedException`이 발생하므로 `LocalPlayer.CharacterController.SetPosition`과 `SetRotation`을 사용합니다. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | 월드에서는 바인딩되지만 호출하면 항상 `NotImplementedException`이 발생하고, 프롭과 아바타에서는 스텁에 연결됩니다. |

## 현재 게임 빌드에서 빠진 Unity 2022 바인딩 [#unity-2022-names-the-game-no-longer-binds]

CCK WASM 모듈은 이전 게임 빌드의 Unity 2022 바인딩을 기준으로 생성되었기 때문에 당시 이름을 계속 제공합니다. 그러나 현재 게임 빌드에서는 해당 바인딩을 제거해 두 링커 모두에서 호스트 함수 125개가 빠졌습니다. 이 함수를 사용하는 스크립트도 여전히 컴파일되고 로드되지만, 월드, 프롭, 아바타 어디서든 호출하면 빈 스텁이 실행됩니다. 이때 실제 동작이나 오류 없이 반환 타입에 따라 `0`, `false`, 모든 성분이 0인 벡터 또는 핸들이 `0`인 오브젝트가 반환됩니다. 일부 멤버의 이름을 대체한 Unity 6의 이름(`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`)도 바인딩되어 있지 않습니다. [타입 레퍼런스](/wasm/api/types/)는 해당 멤버의 페이지에 호출해도 동작하지 않는다고 표시하며, [검증기](../validator.mdx)는 이런 호출을 감지해 알려 줍니다.

| 제거된 멤버 | 대체 방법 |
| --- | --- |
| `Rigidbody.velocity` | 속도를 읽을 때는 `rb.GetPointVelocity(rb.worldCenterOfMass)`를, 바꿀 때는 `rb.AddForce(target - current, ForceMode.VelocityChange)`를 사용합니다. `angularVelocity`는 그대로 사용할 수 있습니다. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | 감쇠와 질량은 Inspector에서 설정합니다. 질량은 여전히 바인딩되어 있는 `mass`로도 설정할 수 있습니다. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | `AddForce`와 `bodyType`을 사용하고 감쇠는 Inspector에서 설정합니다. |
| `ArticulationBody.velocity` | 바인딩된 대체 멤버 없음 |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | 오브젝트를 직접 비교하는 방법 외에 `GetHashCode()`를 호출하거나 `RaycastHit.collider`를 읽을 수 있습니다. |
| `PhysicMaterial` (모든 멤버) | 물리 머티리얼은 에디터에서 콜라이더에 지정합니다. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | 바인딩된 대체 멤버 없음 |
| `Physics2D`의 `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, 일부 `RaycastNonAlloc` 및 `GetRayIntersectionNonAlloc` 오버로드 | `Physics2D.Raycast`나 `Physics2D.BoxCast`와 같이 메모리를 할당하는 캐스트를 사용합니다. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `AreaEffector2D`와 `PointEffector2D`의 `drag` 및 `angularDrag` | 바인딩된 대체 멤버 없음 |
| `Light.shape`, `Light.cookieSize` | 두 속성의 값은 Inspector에서 설정합니다. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | 바인딩된 대체 멤버 없음 |
| `OffMeshLink` (모든 멤버), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | `NavMeshLink`를 사용합니다. 이 타입은 `Unity.AI.Navigation`에 속합니다. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | 줄 바꿈과 커닝은 Inspector에서 설정합니다. `SetText(string)`과 `text`는 그대로 사용할 수 있습니다. |
| `TMP_Asset`의 `hashCode`, `instanceID`, `materialHashCode`, `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, `TMP_CharacterInfo`의 `spriteAsset`과 `spriteIndex`, `TMP_TextInfo.Clear`, `ClearLineInfo` | 바인딩된 대체 멤버 없음 |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced`의 `LightProbeProxyVolume` 오버로드, `BaseMeshEffect.ModifyMesh(Mesh)` | 같은 멤버에서 제공하는 다른 오버로드를 사용합니다. |

## 사용 범위가 제한된 API [#things-that-exist-but-are-restricted]

아래 API에는 바인딩이 있지만, 실제로 허용되는 동작은 범위 검사에서 결정됩니다.

`GameObject.Find`는 모든 콘텐츠 유형에 바인딩되며 다른 콘텐츠에 속한 오브젝트도 찾을 수 있습니다. 다만 이렇게 찾은 외부 오브젝트에는 `ExternalContent` 범위가 적용되어 값을 읽을 수만 있습니다. `Object.Destroy`와 `DestroyImmediate`로 제거할 수 있는 대상은 스크립트가 속한 콘텐츠 안의 오브젝트뿐입니다.

프리팹 에셋에는 `None` 범위가 적용되므로 해당 핸들을 대상으로 호출하면 읽기까지 모두 거부됩니다. 프리팹을 사용하려면 월드 전용인 `Instantiate`로 인스턴스를 만들어야 합니다.

## ScriptableObject [#scriptableobject]

`ScriptableObject`는 다른 타입이 참조하는 기반 타입일 뿐 바인더가 없어 지원되지 않으며, `ScriptableObject`를 담는 필드도 모듈에 전달되지 않습니다. 공유 데이터는 `[WasmSerialized]`를 붙인 클래스에 담아 `WasmBehaviour`에서 사용하거나 설정용 비헤이비어의 일반 필드에 둡니다. 모듈에 값을 전달하는 방식은 [직렬화](../serialization.md)에 나와 있습니다.

## System.IO [#systemio]

게스트에 파일 시스템을 제공하지 않으므로 WASI 임포트는 `WasmStubs`의 스텁으로 연결됩니다. 각 스텁의 동작은 다음과 같습니다.

| 임포트 | 동작 |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get` 등 | 반환값은 `8` (`EBADF`)입니다. |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | `0`을 반환하지만 데이터를 생성하지 않습니다. |
| `environ_get`, `environ_sizes_get` | 반환값은 `0`이며 출력은 비어 있습니다. |
| `clock_time_get` | 실제 클록의 시간 값을 가져옵니다. |
| `random_get`, `mono_wasm_browser_entropy` | `System.Random`에서 가져온 값으로 버퍼를 채웁니다. |
| `sched_yield`, `poll_oneoff` | 반환값은 `0`입니다. |

월드에서 데이터를 영구 저장할 때는 [파일 저장소](../file-storage.md)를 사용합니다. `random_get`이 제공하는 난수는 `System.Random`에서 가져오므로 암호학적 용도로는 안전하지 않습니다.

## System.Net과 소켓 [#systemnet-and-sockets]

스크립트에서 TCP, UDP, HTTP를 직접 사용할 수 없으므로 같은 인스턴스의 다른 플레이어와 데이터를 주고받을 때는 [네트워킹](../networking.md)을 사용합니다. `HttpApiAllowed`와 `HttpAllowedDomains`는 월드 권한으로 정의되어 있지만, 현재 빌드에는 이 권한에 대응하는 HTTP 호스트 함수가 없습니다. 두 권한은 [월드 권한](../world-permissions.md)에 정리되어 있습니다.

## 프로세스, P/Invoke, Reflection.Emit [#processes-pinvoke-and-reflectionemit]

| API | 상태 |
| --- | --- |
| `System.Diagnostics.Process` | 하위 프로세스 실행 불가 |
| `[DllImport]` | 모듈은 CVR 링커에 정의된 함수만 임포트할 수 있으며, 이외의 함수는 빈 스텁에 연결됩니다. |
| `System.Reflection.Emit` | NativeAOT 빌드 도구 모음과 호환되지 않습니다. 생성된 프로젝트에는 기본적으로 `IlcDisableReflection`이 설정됩니다. `CCKWasmProjectDescriptor`에서 리플렉션을 활성화하면 이 설정이 적용되지 않으며 모듈 크기가 크게 늘어납니다. |

## 스레드와 비동기 실행 [#threads-and-async]

Wasmtime 설정에서 WASM 스레드를 활성화하지 않으므로 `System.Threading.Thread`로 실제 스레드를 시작할 수 없습니다. `Task`와 `async`를 사용한 코드는 컴파일되지만, 작업을 시작한 이벤트 호출이 진행되는 동안 VM의 단일 스레드에서 모든 작업을 실행합니다. Unity와 CVR 바인딩을 메인 스레드 이외의 스레드에서 호출하면 항상 `InvalidOperationException`이 발생합니다.

## 전달되지 않는 이벤트 [#disallowed-events]

`OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized`, `OnConnectedToServer`는 호스트가 전달하지 않는 이벤트입니다. 호스트의 이벤트 전달 방식은 [이벤트](../events.md)에 나와 있습니다.

## 요약 [#summary]

| 작업 | 사용 방법 |
| --- | --- |
| 파일 읽기 및 쓰기 | [파일 저장소](../file-storage.md) (월드 전용, 권한 필요) |
| 다른 플레이어에게 데이터 전송 | [네트워킹](../networking.md) |
| 키보드 또는 마우스 입력 읽기 | `Input`은 월드에서, [CVR 입력](cvr-input.md)은 모든 콘텐츠에서 사용 가능 |
| 런타임 오브젝트 생성 | 월드에서 `Instantiate` 사용 (아바타와 프롭에서는 생성 불가) |
| 사용자 ID 조회 | `Player.GetUserId()` 호출 (`AccessUserIdentity` 월드 권한 필요) |
| 런타임 에셋 로드 | 빌드 시 에셋 참조 설정 |
| 다른 스레드에서 작업 실행 | 지원하지 않음 |

## 관련 문서 [#related]

[바인딩 목록](bindings-surface.mdx)에는 제공되는 바인딩 전체가 정리되어 있습니다. 월드 전용 멤버와 접근 제한은 [UnityEngine 바인딩 목록](unity-surface.md)에, 바인딩이 있는 호출에서도 예외가 발생하는 조건은 [권한](../permissions.md)에 나와 있습니다.
