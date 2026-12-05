---
title: 노출되지 않은 API
description: CCK 4.0.3-Preview.2-WASM에서 CVR WASM 스크립트가 사용할 수 없는 API와 호출 시 동작, 대체 방법을 설명합니다.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

WASM 스크립트에서 사용할 수 있는 것은 바인더가 있는 Unity 타입, `CVR` 호스트 함수, 일부 WASI 스텁으로 한정됩니다. 그 밖의 API를 쓰면 게스트 런타임을 대상으로 컴파일할 때 오류가 나거나, 반환값을 0으로 채우는 빈 스텁에 연결됩니다. 자주 마주치는 제약과 대체 방법을 아래에서 확인할 수 있습니다.

## 바인딩이 없는 API의 동작

사용할 수 있는 API는 허용 목록으로 관리됩니다. 콘텐츠가 사용하는 링커에 임포트가 정의되어 있어야 호출이 동작합니다. 링커에는 `WasmScripting.Bindings.*`에 생성된 Unity 바인더([바인딩 목록](bindings-surface.mdx)), `CVR` 호스트 함수([CVR 호스트 함수](cvr-bindings.md)), `WasmStubs`의 WASI 및 런타임 스텁이 정의됩니다.

모듈에 필요한 임포트가 링커에 없으면 인스턴스화하기 전에 `WasmVM.FillNonLinkedWithEmptyStubs`가 그 자리를 빈 스텁으로 채웁니다. 스텁은 반환값을 초기화하므로 예외 없이 `0`, `false`, 모든 값이 0인 구조체, 빈 문자열 중 하나를 돌려줍니다. 반환 타입이 오브젝트인 경우 핸들 `0`을 돌려줍니다. 모듈은 `-1`만 null로 처리하므로 이 핸들도 오브젝트로 감싸고, null 검사로는 이 경우를 알아낼 수 없습니다. 프롭 링커에는 월드 전용 함수가 정의되어 있지 않으므로 아바타나 프롭 스크립트에서 그런 함수를 호출할 때도 같은 일이 일어납니다. [UnityEngine 바인딩 목록의 두 링커](unity-surface.md#two-linkers)를 참고하세요.

## UnityEngine.Application

바인딩되어 있지 않습니다.

| 멤버 | 대체 방법 |
| --- | --- |
| `Application.platform`, `version`, `productName` | 사용할 수 없습니다. `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP`, `_WORLD` 컴파일 기호로 빌드 시 분기하세요. |
| `Application.Quit`, `OpenURL` | 사용할 수 없습니다. 프로세스는 CVR이 관리합니다. |
| `Application.persistentDataPath`, `streamingAssetsPath` | 사용할 수 없습니다. [파일 저장소](../file-storage.md)를 사용하세요. |

## UnityEngine.Input(아바타와 프롭)

`Input`은 월드 전용 바인딩입니다. 월드 스크립트에서는 `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString`과 관련 멤버를 호출할 수 있습니다. 메뉴에 포커스가 있을 때처럼 CVR이 입력을 차단하면 이 멤버들은 모두 `0`, `false`, 빈 문자열 중 하나를 반환합니다.

아바타와 프롭 스크립트에는 `Input` 바인딩이 없습니다. [CVR 입력](cvr-input.md) API를 쓰거나, UnityEvents에 영구 리스너가 등록된 상호작용 컴포넌트를 사용하세요. [Unity 이벤트 재연결](../unity-events-rewiring.md)을 참고하세요. `Input`으로는 VR 컨트롤러 버튼 상태를 제대로 읽기 어려우므로 월드에서도 CVR 입력 API를 쓰는 편이 좋습니다.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle

모두 바인딩되어 있지 않습니다.

| 타입 | 참고 |
| --- | --- |
| `Screen` | 창은 CVR이 관리합니다. |
| `PlayerPrefs` | 월드에서는 [파일 저장소](../file-storage.md)를 사용하세요. 아바타와 프롭에는 데이터를 영구 저장할 방법이 없습니다. |
| `Resources.Load`, `AssetBundle` | 콘텐츠는 업로드에 포함되지 않은 에셋을 로드할 수 없습니다. 직렬화된 필드로 에셋을 참조하세요. |

## UnityEngine.SceneManagement

이전 빌드에서 노출되었던 `Scene` 구조체를 포함해 바인딩되어 있지 않습니다. 월드 씬은 CVR이 직접 로드합니다.

## 오디오 믹서와 AudioListener

`AudioMixer`, `AudioMixerSnapshot`, `AudioListener`는 더 이상 바인딩되지 않습니다. `AudioMixerGroup`은 `AudioSource.outputAudioMixerGroup`의 값으로만 나타납니다. 이 속성을 설정하려면 오디오 소스와 믹서 그룹이 모두 자기 콘텐츠에 있어야 합니다. 런타임에 추가한 `AudioSource`나 `AudioSource.PlayClipAtPoint`로 재생한 오디오는 자동으로 월드 믹서 그룹으로 연결됩니다.

## 코루틴과 yield 명령

`Coroutine`, `MonoBehaviour.StartCoroutine`, `WaitFor*` 타입에는 바인더가 없습니다. 시간을 기준으로 실행할 작업은 `Update`에서 직접 타이머를 관리하거나, 작은 상태 머신을 만들어 직접 갱신하는 방식으로 처리하세요.

## UnityEngine.Rendering에서 제한되는 타입

바인딩된 렌더링 타입은 `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup`, `SphericalHarmonicsL2`까지 9개입니다. 이전 빌드에 있던 `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters`, `UnityEngine.Experimental.Rendering`의 레이 트레이싱 타입 등은 빠졌습니다. 카메라에 커맨드 버퍼를 연결하는 기능은 월드 전용입니다.

## 월드 전용 API

이 API는 월드 링커에만 있습니다. 아바타나 프롭에서 호출하면 빈 스텁이 실행됩니다.

| 그룹 | API |
| --- | --- |
| 오브젝트 생성 | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, 텍스처와 렌더 텍스처 생성자, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| 전역 상태 설정자 | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, `QualitySettings`의 그림자 설정, NavMesh 데이터와 링크 |
| GPU와 직접 렌더링 | `Graphics.Blit`과 모든 `Graphics.DrawMeshInstanced` 오버로드, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` 생성자, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| 입력과 아바타 | `Input`, `AvatarBuilder` |
| CVR 월드 API | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

전체 멤버 목록은 UnityEngine 바인딩 목록의 [월드 전용 멤버](unity-surface.md#world-only-members)에서 확인할 수 있습니다.

## 모듈에 있어도 호출할 수 없는 API

CCK WASM 모듈과 게임 빌드의 정의가 서로 달라, 컴파일되더라도 어떤 콘텐츠에서도 동작하지 않는 API가 있습니다.

| API | 현재 게임 빌드에서의 동작 |
| --- | --- |
| `CVR.CVRClone`(`Create`, `GetCloneRoot`, `SetPosition` 등) | 모듈에 선언되어 있지만 두 링커 모두 `CVRClone_*` 임포트를 정의하지 않습니다. 월드, 프롭, 아바타에서 모두 스텁이 호출됩니다. `Create`는 핸들 `0`인 복제본을 반환하며 실제 복제는 일어나지 않습니다. |
| `UnityEngine.PhysicsMaterial`과 `PhysicMaterial` | 게임은 `PhysicsMaterial`을 바인딩하지만 모듈에는 Unity 2022의 이름인 `PhysicMaterial`만 있습니다. 따라서 `PhysicsMaterial`을 쓰는 코드는 컴파일되지 않습니다. 현재 게임 빌드는 `PhysicMaterial`을 더 이상 바인딩하지 않으므로 `PhysicMaterial` 호출은 모두 스텁으로 연결됩니다. 스크립트로 물리 머티리얼을 만들거나 바꿀 수 없으므로 에디터에서 콜라이더에 설정하세요. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | 바인딩은 있지만 항상 `NotImplementedException`이 발생합니다. `LocalPlayer.CharacterController.SetPosition`과 `SetRotation`을 사용하세요. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | 월드에 바인딩되어 있지만 항상 `NotImplementedException`이 발생합니다. 프롭과 아바타에서는 스텁입니다. |

## 게임에서 더 이상 바인딩하지 않는 Unity 2022 이름

CCK WASM 모듈은 이전 게임의 Unity 2022 바인딩을 기준으로 생성되어 지금도 당시 이름을 제공합니다. 현재 게임 빌드에서는 그 바인딩이 빠져 호스트 함수 125개가 두 링커 모두에서 사라졌습니다. 이 함수를 사용하는 스크립트는 여전히 컴파일되고 로드됩니다. 월드, 프롭, 아바타 어디서든 빈 스텁이 호출되어 오류나 실제 동작 없이 `0`, `false`, 모든 성분이 0인 벡터, 핸들 `0`인 오브젝트 중 하나를 반환합니다. 일부 이름을 대체한 Unity 6의 이름(`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`)에도 바인딩이 없습니다. [타입 레퍼런스](/wasm/api/types/)의 각 멤버 페이지에는 호출해도 동작하지 않는다고 표시되며, [검증기](../validator.mdx)에서도 해당 호출을 알려 줍니다.

| 제거된 멤버 | 대체 방법 |
| --- | --- |
| `Rigidbody.velocity` | `rb.GetPointVelocity(rb.worldCenterOfMass)`로 읽고 `rb.AddForce(target - current, ForceMode.VelocityChange)`로 바꾸세요. `angularVelocity`는 계속 사용할 수 있습니다. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | Inspector에서 감쇠와 질량을 설정하세요. 질량은 계속 바인딩되는 `mass`로 설정해도 됩니다. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | `AddForce`와 `bodyType`을 사용하세요. 감쇠는 Inspector에서 설정하세요. |
| `ArticulationBody.velocity` | 바인딩된 대체 멤버가 없습니다. |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | 오브젝트를 직접 비교하거나 `GetHashCode()`를 사용하거나 `RaycastHit.collider`를 읽으세요. |
| `PhysicMaterial`(모든 멤버) | 에디터에서 콜라이더에 물리 머티리얼을 설정하세요. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | 바인딩된 대체 멤버가 없습니다. |
| `Physics2D`의 `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, 일부 `RaycastNonAlloc` 및 `GetRayIntersectionNonAlloc` 오버로드 | `Physics2D.Raycast`나 `Physics2D.BoxCast`처럼 메모리를 할당하는 캐스트를 사용하세요. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `AreaEffector2D`와 `PointEffector2D`의 `drag` 및 `angularDrag` | 바인딩된 대체 멤버가 없습니다. |
| `Light.shape`, `Light.cookieSize` | Inspector에서 설정하세요. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | 바인딩된 대체 멤버가 없습니다. |
| `OffMeshLink`(모든 멤버), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | `NavMeshLink`를 사용하세요. 이 타입은 `Unity.AI.Navigation`에 있습니다. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | 줄 바꿈과 커닝은 Inspector에서 설정하세요. `SetText(string)`과 `text`는 계속 사용할 수 있습니다. |
| `TMP_Asset`의 `hashCode`, `instanceID`, `materialHashCode`, `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, `TMP_CharacterInfo`의 `spriteAsset`과 `spriteIndex`, `TMP_TextInfo.Clear`, `ClearLineInfo` | 바인딩된 대체 멤버가 없습니다. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced`의 `LightProbeProxyVolume` 오버로드, `BaseMeshEffect.ModifyMesh(Mesh)` | 같은 멤버의 다른 오버로드를 사용하세요. |

## 사용 범위가 제한된 API

이 API들은 바인딩되어 있으며, 허용되는 동작은 범위 검사로 결정됩니다.

`GameObject.Find`는 모든 콘텐츠 유형에 바인딩되어 있으며 다른 콘텐츠의 오브젝트도 찾을 수 있습니다. 다른 콘텐츠에서 찾은 오브젝트의 범위는 `ExternalContent`이므로 읽기만 가능합니다. `Object.Destroy`와 `DestroyImmediate`의 대상은 자기 콘텐츠 안에 있어야 합니다.

프리팹 에셋의 범위는 `None`입니다. 프리팹 에셋의 핸들을 대상으로 하는 호출은 읽기를 포함해 모두 거부됩니다. 프리팹을 사용하려면 월드 전용인 `Instantiate`로 인스턴스를 만드세요.

## ScriptableObject

지원하지 않습니다. `ScriptableObject`는 참조되는 기반 타입으로만 등장하며 바인더가 없습니다. `ScriptableObject`를 담는 필드의 값도 모듈로 전달되지 않습니다. 공유 데이터는 `[WasmSerialized]`를 붙인 클래스(`WasmBehaviour`에서 사용)나 설정용 비헤이비어의 일반 필드에 두세요. [직렬화](../serialization.md)를 참고하세요.

## System.IO

파일 시스템은 제공되지 않습니다. WASI 임포트는 `WasmStubs`의 스텁으로 연결되며 다음과 같이 동작합니다.

| 임포트 | 동작 |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get` 등 | `8`(`EBADF`)을 반환합니다. |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | `0`을 반환하며 생성되는 데이터는 없습니다. |
| `environ_get`, `environ_sizes_get` | `0`을 반환하고 출력은 비어 있습니다. |
| `clock_time_get` | 실제 클록에서 시간 값을 읽습니다. |
| `random_get`, `mono_wasm_browser_entropy` | `System.Random`으로 버퍼를 채웁니다. |
| `sched_yield`, `poll_oneoff` | `0`을 반환합니다. |

월드에서 데이터를 영구 저장하려면 [파일 저장소](../file-storage.md)를 사용하세요. `random_get`은 `System.Random`으로 난수를 생성하므로 암호학적 용도로는 안전하지 않습니다.

## System.Net과 소켓

TCP, UDP, HTTP에 직접 접근할 수 없습니다. 같은 인스턴스의 다른 플레이어와 데이터를 주고받으려면 [네트워킹](../networking.md)을 사용하세요. `HttpApiAllowed`와 `HttpAllowedDomains` 월드 권한은 정의되어 있지만 이 빌드에는 해당 권한을 사용하는 HTTP 호스트 함수가 없습니다. [월드 권한](../world-permissions.md)을 참고하세요.

## 프로세스, P/Invoke, Reflection.Emit

| API | 상태 |
| --- | --- |
| `System.Diagnostics.Process` | 하위 프로세스를 실행할 수 없습니다. |
| `[DllImport]` | 모듈은 CVR 링커에서 정의한 함수만 임포트할 수 있습니다. 나머지는 빈 스텁으로 연결됩니다. |
| `System.Reflection.Emit` | NativeAOT 툴체인과 호환되지 않습니다. 생성된 프로젝트에는 기본적으로 `IlcDisableReflection`도 설정됩니다. 리플렉션이 필요하면 `CCKWasmProjectDescriptor`에서 활성화하세요. 리플렉션을 활성화하면 모듈 크기가 크게 늘어납니다. |

## 스레드와 비동기 실행

Wasmtime 설정에서 WASM 스레드가 활성화되어 있지 않으며, `System.Threading.Thread`로 실제 스레드를 시작할 수 없습니다. `Task`와 `async`는 컴파일되지만 모든 작업은 이를 시작한 이벤트 호출 중에 VM의 단일 스레드에서 실행됩니다. Unity와 CVR 바인딩은 모두 메인 스레드 밖에서 호출하면 `InvalidOperationException`을 발생시킵니다.

## 전달되지 않는 이벤트

호스트는 `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized`, `OnConnectedToServer` 이벤트를 전달하지 않습니다. [이벤트](../events.md)를 참고하세요.

## 요약

| 하려는 작업 | 사용 방법 |
| --- | --- |
| 파일을 읽거나 쓰기 | [파일 저장소](../file-storage.md)(월드에서 권한 필요) |
| 다른 플레이어에게 데이터 보내기 | [네트워킹](../networking.md) |
| 키보드 또는 마우스 입력 읽기 | 월드에서는 `Input`을 쓸 수 있으며, [CVR 입력](cvr-input.md)은 모든 콘텐츠에서 사용 가능 |
| 런타임에 오브젝트 소환하기 | 월드에서 `Instantiate` 사용. 아바타와 프롭에서는 불가 |
| 사용자 ID 읽기 | `Player.GetUserId()` 호출(`AccessUserIdentity` 월드 권한 필요) |
| 런타임에 에셋 로드하기 | 빌드할 때 에셋 참조를 설정 |
| 다른 스레드에서 작업 실행하기 | 지원하지 않음 |

## 관련 문서

[바인딩 목록](bindings-surface.mdx)에서 바인딩된 항목을 모두 확인할 수 있습니다. [UnityEngine 바인딩 목록](unity-surface.md)은 월드 전용 멤버와 접근 제한을 다루며, [권한](../permissions.md)은 바인딩된 호출에서 예외가 발생하는 경우를 설명합니다.
