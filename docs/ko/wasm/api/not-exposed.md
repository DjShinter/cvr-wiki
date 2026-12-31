---
title: 노출되지 않은 API
description: "ChilloutVR WASM에서 사용할 수 없는 API, 사용 시 결과(빌드 오류, 무동작, 예외) 및 대체 방법을 설명합니다."
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "480103ba3e89"
---

WASM 스크립트에서 사용할 수 있는 기능은 바인딩된 Unity 타입, ChilloutVR API, 일반 C#으로 한정됩니다. 그중 자주 마주치는 미지원 기능과 호출 시 나타나는 현상, 대체 방법을 정리합니다.

## 지원되지 않는 API의 동작 [#how-a-missing-api-behaves]

Unity는 전체 Unity API를 기준으로 스크립트를 컴파일하므로 게임에 없는 기능도 에디터에서는 사용할 수 있습니다. 이후 동작은 지원되지 않는 기능의 유형에 따라 달라집니다.

| 미지원 유형 | 실제 동작 |
| --- | --- |
| 빌드의 API에 타입이나 멤버가 없음(`Application`, `StartCoroutine`, `FindObjectOfType` 및 이 문서의 다른 항목) | Unity에서 컴파일되었더라도 CS0103, CS0117, CS0246 또는 CS1061 오류로 빌드가 실패합니다. |
| 멤버는 존재하지만 월드 전용이며 스크립트가 프롭이나 아바타에 있음 | 컴파일되지만 아무 동작도 하지 않습니다. 0, `false`, 모든 값이 0인 구조체, `null`(Unity 멤버의 문자열과 배열 포함) 또는 실제로 존재하지 않는 오브젝트를 반환합니다. |
| 멤버가 존재하지만 게임에서 지원하지 않음 | 모든 콘텐츠에서 예외가 발생하거나 아무 동작도 하지 않습니다. [모듈에 선언되었으나 동작하지 않는 API](#in-the-module-but-not-callable)를 참조합니다. |

각 결과와 오류 메시지는 [API 레퍼런스](index.md#when-a-call-does-not-work-where-you-are)에 정리되어 있습니다.

## Application, Screen, PlayerPrefs 및 로드 기능 [#application-screen-playerprefs-and-loading]

모두 바인딩되어 있지 않으므로 이를 참조하는 코드는 빌드에 실패합니다.

| API | 대체 방법 |
| --- | --- |
| `Application.platform`, `version`, `productName` | 빌드 시 `#if CVR_SCRIPTING_CONTEXT_WORLD`, `_PROP`, `_AVATAR`에 따라 분기하거나 `WasmUtils.GetObjectContext()`를 호출합니다. |
| `Application.Quit`, `OpenURL` | 게임에서 프로세스를 관리하므로 사용할 수 없습니다. |
| `Application.persistentDataPath`, `streamingAssetsPath`, `PlayerPrefs` | 월드에서는 [파일 저장소](../file-storage.md)를 사용합니다. 프롭과 아바타에는 저장 기능이 없습니다. |
| `Screen`, `Cursor` | 사용할 수 없습니다. 게임에서 창을 관리합니다. |
| `Resources.Load`, `AssetBundle` | 스크립트의 필드로 에셋을 참조합니다. 콘텐츠를 업로드할 때 포함하지 않은 에셋은 로드할 수 없습니다. |
| `SceneManager`, `Scene` | 사용할 수 없습니다. 게임이 월드 씬을 직접 로드합니다. |

## 오브젝트 검색 [#finding-objects]

`GameObject.Find(string)`은 월드와 프롭에서 동작하며 로드된 모든 씬의 활성 오브젝트를 검색합니다. 다른 콘텐츠의 오브젝트도 반환할 수 있으며 해당 오브젝트의 값은 읽을 수 있지만 변경할 수는 없습니다. `GameObject.FindWithTag`, `FindGameObjectsWithTag`, `Object.FindObjectOfType`, `FindObjectsOfType`, `FindFirstObjectByType`, `FindObjectsByType`, `DontDestroyOnLoad`는 빌드에 존재하지 않습니다. 필요한 오브젝트를 필드로 참조하거나 `Transform.Find`와 `GetComponentsInChildren<T>()`로 스크립트가 속한 콘텐츠의 루트 아래를 검색합니다.

## 프롭과 아바타의 입력 [#input-in-props-and-avatars]

`UnityEngine.Input`은 월드 전용입니다. 프롭과 아바타에서는 값을 읽는 호출이 모두 컴파일되지만 `0`, `false`를 반환하며 `Input.inputString`은 `null`을 반환합니다. 모든 콘텐츠 유형에서 동작하는 [CVR 입력](cvr-input.md)으로 플레이어의 조작 상태를 읽거나 UnityEvent가 있는 상호작용 컴포넌트를 사용합니다([Unity 이벤트 재연결](../unity-events-rewiring.md) 참조).

## 오디오 믹서와 AudioListener [#audio-mixers-and-audiolistener]

`AudioMixer`, `AudioMixerSnapshot`, `AudioListener`는 바인딩되어 있지 않습니다. `AudioMixerGroup`은 `AudioSource.outputAudioMixerGroup`의 값으로만 다룰 수 있으며, 이 속성을 설정하려면 오디오 소스와 믹서 그룹이 모두 스크립트가 속한 콘텐츠에 있어야 합니다. 월드 스크립트에서 런타임에 추가한 `AudioSource`와 `AudioSource.PlayClipAtPoint`에서 사용하는 오디오 소스의 소리는 월드 효과음 출력으로 전달됩니다.

## 코루틴과 Invoke [#coroutines-and-invoke]

`StartCoroutine`, `Invoke`, `InvokeRepeating`, `Coroutine`, `WaitFor*` 타입은 빌드에 존재하지 않습니다. 실행 시점을 제어해야 하는 작업은 `Update`에서 직접 타이머를 관리하거나 간단한 상태 머신을 갱신하는 방식으로 구현합니다.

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

## UnityEngine.Rendering에서 제한되는 타입 [#most-of-unityenginerendering]

`UnityEngine.Rendering`에서 바인딩된 타입은 `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup`, `SphericalHarmonicsL2`의 아홉 가지입니다. `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` 및 레이 트레이싱 타입은 바인딩되어 있지 않습니다. 카메라에 커맨드 버퍼를 연결하는 기능은 월드 전용입니다.

## 월드 전용 API [#world-only-apis]

다음 API는 존재하지만 월드 스크립트에서만 동작합니다. 아바타나 프롭에서 호출하면 컴파일되지만 아무 동작도 하지 않습니다.

| 구분 | API |
| --- | --- |
| 오브젝트 생성 | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, 렌더 텍스처 생성자, 인수 8개를 받는 `Texture2D` 생성자를 제외한 모든 텍스처 생성자, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| 공유 상태 | `RenderSettings`의 설정자, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, `QualitySettings`의 그림자 관련 설정자, NavMesh 데이터 및 링크 |
| GPU 및 직접 렌더링 | `Graphics`(`DrawMeshInstanced`의 오버로드 하나 제외), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` 생성자, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| 오디오 소스 설정 | `AudioSource.priority`와 `AudioSource.spatialize`의 설정자(프롭에서도 값 읽기는 가능) |
| 입력과 아바타 | `Input`, `AvatarBuilder` |
| ChilloutVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

전체 목록은 [월드 전용 멤버](unity-surface.md#world-only-members)에서 확인할 수 있습니다.

## 모듈에 선언되었으나 동작하지 않는 API [#in-the-module-but-not-callable]

다음 이름은 스크립트를 컴파일하는 두 환경 중 한쪽에만 존재하거나, 양쪽에 존재하지만 게임에서 동작하지 않습니다.

| API | 현재 게임 빌드에서의 동작 |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` 등) | 빌드에는 존재하지만 Unity에는 없으므로 이를 사용하는 스크립트는 Unity에서 컴파일되지 않습니다. 빌드에서도 게임에 구현된 기능이 없어 모든 호출이 아무 동작도 하지 않으며 `Create`는 실제로 존재하지 않는 복제본을 반환합니다. |
| `CVR.CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera` | Unity에는 존재하지만 빌드에는 없으므로 빌드에 실패합니다. [CVR 카메라](cvr-camera.md)를 참조합니다. |
| `CVR.WasmVM` (`GetThisVM`, `SendMessage`, `SubscribeToMessage` 등) | 빌드에는 존재하지만 Unity에는 없습니다. 모든 멤버는 `null` 또는 `0`을 반환하고 아무 동작도 하지 않습니다. |
| `CVR.CVRUtils.CrashVM()` | 빌드에는 존재하지만 Unity에는 없으므로 호출은 `#if CVR_SCRIPTING_ENVIRONMENT` 안에 작성합니다. 게임에서는 동작하며 현재 클라이언트에서 월드의 모든 스크립트 또는 해당 프롭이나 아바타의 인스턴스에 속한 모든 스크립트를 콘텐츠를 다시 로드할 때까지 중단합니다([제한](../limits.md#what-a-call-that-runs-over-does) 참조). |
| `catch (WasmAccessDeniedException)` | 클래스는 Unity에 존재하지만 빌드에는 해당 이름으로 존재하지 않으므로 빌드가 실패합니다. `Exception`을 처리합니다. |
| `UnityEngine.PhysicsMaterial` | 빌드가 실패합니다. 월드와 프롭에서 동작하는 Unity 2022의 이름인 `PhysicMaterial`을 사용합니다([Unity 2022 이름](#unity-2022-names) 참조). |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | 항상 예외가 발생합니다. 게임은 `NotImplementedException`을 로그에 기록하지만 스크립트에는 `The method or operation is not implemented.` 메시지를 포함한 예외가 전달됩니다(아바타에서는 접근 오류). 따라서 `Exception`을 처리합니다. `LocalPlayer.CharacterController.SetPosition`과 `SetRotation`을 사용합니다. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | 월드 스크립트 전용이며 월드에서도 항상 같은 미구현 오류가 발생하므로 `Exception`을 처리합니다. 프롭이나 아바타에서는 `GetCurrentWorld`가 실제로 존재하지 않는 오브젝트를 반환하며 `Name`과 `ContentId`는 `ArgumentNullException`을 발생시킵니다. |
| `Networking.GetInstanceOwner()` | 실제 플레이어에 대응하지 않는 플레이어 오브젝트를 반환합니다. [네트워킹](../networking.md)을 참조합니다. |
| `AudioSource.SetSpatializerFloat` | 모든 콘텐츠 유형에서 아무 동작도 하지 않고 `false`를 반환합니다. `GetSpatializerFloat`로 읽는 것은 가능합니다. 3D 사운드는 `spatialBlend`, `spread`, `minDistance`, `maxDistance`로 조절합니다. |
| 직접 작성한 `WasmBehaviour` 클래스를 사용하는 `GameObject.AddComponent<T>()` | 월드와 프롭에서 예외가 발생합니다. Unity의 Play Mode에서는 동작하므로 게임에서 테스트해야 문제를 확인할 수 있습니다. Unity에서 해당 비헤이비어를 오브젝트에 추가하고 필요할 때 `enabled`로 활성화합니다. |
| `[DefaultExecutionOrder]`, `[WasmRuntimeInitializeOnLoadMethod]` | [WASM 스크립트용 C# 특성](available-attributes.md) 참조 |

## Unity 2022 이름 [#unity-2022-names]

CCK WASM 모듈은 Unity 2022를 기준으로 만들어져 `Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` 등 이전 이름을 제공하며 게임은 Unity 6에서 실행됩니다. 게임은 이 이름들을 Unity 6의 멤버로 연결하므로 `velocity`, `drag`, `angularDrag`는 각각 `linearVelocity`, `linearDamping`, `angularDamping`에 값을 반영합니다. 월드와 프롭에서 일반적인 콘텐츠 소속 조건을 충족하면 동작합니다. 전체 목록은 UnityEngine 바인딩 목록의 [Unity 2022 이름](unity-surface.md#unity-2022-names)에 나와 있습니다.

| 상황 | 실제 동작 |
| --- | --- |
| `Rigidbody.linearVelocity`, `linearDamping`, `angularDamping`, `TMP_Text.textWrappingMode`, `PhysicsMaterial` 등 Unity 6 이름 사용 | 빌드가 실패합니다. Unity 2022 이름을 사용합니다. |
| `TMP_TextInfo.Clear` 또는 `ClearLineInfo` 호출 | 호출은 동작하지만 데이터는 지워지지 않습니다. |
| 다른 콘텐츠의 오브젝트에 `Object.GetInstanceID` 호출 | 스크립트가 속한 콘텐츠만 허용하므로 예외가 발생합니다. `==`로 오브젝트를 비교하거나 `GetHashCode()`를 사용합니다. |
| 아바타 스크립트에서 이 이름 사용 | 접근 검사를 거치는 모든 멤버와 마찬가지로 예외가 발생합니다. |
| 프롭에서 `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D`, `PointEffector2D` 사용 | 멤버는 존재하지만 게임이 이 컴포넌트를 월드에서만 유지하므로 프롭에는 호출할 대상이 없습니다. |

## 사용 범위가 제한된 API [#bound-but-restricted]

다음 API는 일정한 조건에서 동작합니다. `Object.Destroy`와 `DestroyImmediate`의 대상 오브젝트는 스크립트가 속한 콘텐츠에 있어야 합니다. 다른 콘텐츠의 오브젝트는 값을 읽는 호출만 가능하며 변경할 수 없습니다. 어느 씬에도 속하지 않은 프리팹 에셋은 읽기를 포함한 모든 호출에서 거부되며 `Instantiate`도 해당합니다. 월드에서 복제본을 소환하려면 월드 씬에 비활성화된 템플릿 오브젝트를 두고 이를 인스턴스화합니다.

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

## ScriptableObject와 Gizmos [#scriptableobject-and-gizmos]

`ScriptableObject`를 사용한 코드는 컴파일되지만 바인딩된 멤버가 없으므로 스크립트에서 ScriptableObject 에셋의 데이터를 읽을 수 없습니다. 공유 설정은 `[Serializable]`을 붙인 `partial` 클래스나 설정용 비헤이비어에 보관합니다([직렬화](../serialization.md#your-own-classes-and-structs) 참조). `Gizmos`는 `OnDrawGizmos` 코드가 빌드될 수 있도록 존재하지만 게임에서는 모든 `Gizmos` 호출이 아무 동작도 하지 않습니다.

## 파일, 네트워크 및 시스템 접근 [#files-network-and-system-access]

파일 시스템은 제공되지 않습니다. `System.IO`를 사용한 코드는 컴파일되지만 디스크에는 접근할 수 없습니다. 월드에서 데이터를 저장하려면 [파일 저장소](../file-storage.md)를 사용합니다. 스크립트 인스턴스 간 [네트워킹](../networking.md) 외에는 네트워크 접근도 불가능하므로 소켓이나 HTTP를 사용할 수 없습니다. 월드 권한인 `HttpApiAllowed`와 `HttpAllowedDomains`는 존재하지만 현재 게임 빌드에는 이에 대응하는 HTTP API가 없습니다.

`DateTime.UtcNow`와 `Stopwatch`는 실제 시계의 값을 읽습니다. `Guid.NewGuid()`, `RandomNumberGenerator`, 기본 시드 등 런타임이 시스템에 요청하는 난수는 암호학적으로 안전하지 않은 생성기에서 가져오므로 비밀 정보에 사용하지 않습니다. 출력은 게임 로그에 기록되는 `Debug.Log`를 사용합니다.

| API | 상태 |
| --- | --- |
| `System.Diagnostics.Process` | 프로세스 실행 불가 |
| `[DllImport]` | 컴파일되지만 호출할 네이티브 코드가 없으므로 메서드를 호출하면 `PlatformNotSupportedException`(`Lazy PInvoke resolution is not supported when targeting WebAssembly.`)이 발생합니다. |
| `System.Reflection.Emit` | CCK에서 사용하는 컴파일러가 지원하지 않습니다. 일반 리플렉션은 `CCKWasmProjectDescriptor`에서 활성화하지 않는 한 꺼져 있으며 활성화하면 모듈 크기가 크게 늘어납니다. |
| `System.Threading.Thread`, `Task`, `async` | 컴파일되지만 스크립트는 단일 스레드에서 실행되므로 병렬로 실행되는 작업은 없습니다. 모든 Unity 및 CVR 호출은 메인 스레드에서 이루어져야 합니다. |

## 실행되지 않는 이벤트 [#events-that-never-run]

게임은 `WasmBehaviour`의 `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized`, `OnConnectedToServer`를 호출하지 않습니다. 실제로 호출되는 이벤트는 [이벤트](../events.md)에서 확인할 수 있습니다.

## 요약 [#summary]

| 작업 | 사용 방법 |
| --- | --- |
| 파일 읽기 또는 쓰기 | [파일 저장소](../file-storage.md) (월드 전용, 플레이어 권한 필요) |
| 다른 플레이어에게 데이터 전송 | [네트워킹](../networking.md) |
| 키보드, 마우스 또는 컨트롤러 입력 읽기 | 모든 콘텐츠에서 [CVR 입력](cvr-input.md), 월드에서는 `Input` 사용 가능 |
| 런타임에 오브젝트 소환 | 월드에서 씬의 템플릿에 `Instantiate` 사용. 프롭과 아바타에서는 불가능합니다. |
| 일정 시간 후 작업 실행 | `Update`에서 타이머 사용 |
| 플레이어의 식별 정보 조회 | `AccessUserIdentity` 월드 권한을 얻어 `Player.GetUserId()` 호출 |
| 런타임에 에셋 로드 | 빌드 전에 필드로 에셋 참조 |
| 다른 스레드에서 작업 실행 | 지원하지 않음 |

## 관련 문서 [#related]

[바인딩 목록](bindings-surface.mdx)에는 바인딩된 API 전체가 정리되어 있습니다. 월드 전용 멤버와 제한은 [UnityEngine 바인딩 목록](unity-surface.md)에, 바인딩된 멤버를 호출해도 예외가 발생하는 이유는 [권한](../permissions.md)에 나와 있습니다.
