---
title: API 레퍼런스
description: CVR WASM 스크립트에서 호출할 수 있는 API, 임포트 이름 규칙, 월드와 프롭 및 아바타 스크립트에서 쓸 수 있는 바인딩을 설명합니다.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a2f8c283798a"
---

C# 스크립트에서는 Unity 타입과 일부 CVR 타입(`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking` 등)을 호출할 수 있습니다. 각 호출은 WASM 임포트로 컴파일됩니다. 게임은 월드 스크립트의 임포트를 월드 링커에서, 프롭과 아바타 스크립트의 임포트를 프롭 링커에서 찾습니다. 월드 링커에는 프롭 링커의 바인딩이 모두 들어 있습니다. 여기에 오브젝트 생성, 전역 렌더링 및 물리 상태, 컴퓨트 연산, `Input`, World, WorldSettings, WorldPermissions, FileStorage API가 추가로 제공됩니다.

이 섹션은 CCK 4.0.3-Preview.2-WASM(WASM 모듈 0.0.86)과 public-scripting 2026-11-28 게임 빌드(빌드 27001621)를 기준으로 합니다.

## 이 섹션의 문서

| 문서 | 내용 |
| --- | --- |
| [바인딩 목록](bindings-surface.mdx) | 네임스페이스별로 바인딩된 모든 Unity 타입과 월드 및 프롭에서의 사용 가능 여부 |
| [CVR 호스트 함수](cvr-bindings.md) | `CVR` 모듈의 모든 임포트와 접근 검사, API별로 정리 |
| [LocalPlayer.CharacterController](character-controller.md) | 로컬 플레이어의 이동, 중력, 점프, 텔레포트 |
| [UnityEngine 바인딩 목록](unity-surface.md) | 자주 쓰는 Unity 타입의 사용법 |
| [노출되지 않은 API](not-exposed.md) | 샌드박스에서 사용할 수 없는 API와 대체 방법 |
| [사용할 수 있는 특성](available-attributes.md) | WASM 툴체인에서 인식하는 특성 |
| [BufferReader와 BufferWriter](buffer-reader-writer.md) | 네트워크 메시지와 파일 데이터를 바이너리로 묶는 헬퍼 |
| [CVR 입력](cvr-input.md) | `CVR.CVRInput`으로 로컬 플레이어의 입력 읽기 및 덮어쓰기 |
| [CVR 카메라](cvr-camera.md) | `CVR.CVRCamera` 스텁과 현재 빌드에서의 동작 |
| [월드 설정](world-settings.md) | `CVR.WorldSettings`로 로컬에서 프롭과 플레이어 표시 여부 제어 |

## 호출이 게임에 전달되는 방식

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

스크립트는 CCK WASM 모듈에 들어 있는 호환 코드를 참조해 컴파일합니다. 이 코드는 Unity나 CVR 멤버 호출을 WASM 임포트로 바꿉니다. 예를 들어 `UnityEngine` 모듈의 `Transform_set_position_1`이라는 임포트가 만들어집니다. 게임에서는 월드 또는 프롭 링커의 호스트 델리게이트가 이 임포트를 처리합니다. 델리게이트는 `WasmAccessManager.CheckAccess`로 소유자, 범위, 대상 범위를 검사한 뒤 실제 Unity 또는 CVR 멤버를 호출합니다.

게스트 쪽 호환 코드가 들어 있는 CCK WASM 모듈은 CCK가 빌드할 때 다운로드합니다. 호스트 쪽 구현은 타입별로 `WasmScripting.Bindings.<Namespace>.<Type>Links` 클래스(예를 들어 `WasmScripting.Bindings.UnityEngine.TransformLinks`)로 생성됩니다. CCK와 게임 모두 `Assembly-CSharp.dll`에 이 클래스들을 포함합니다. 일부 Unity 바인딩은 `WasmScripting.Bindings.Manual`에 직접 작성되어 있으며, CVR API는 `WasmScripting.PlayerBindings` 같은 바인더 클래스에 있습니다.

## 임포트 이름 규칙

각 임포트는 바인딩된 타입의 C# 네임스페이스 이름을 딴 WASM 모듈에 속합니다. 모듈 이름은 `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro`이며, CVR API는 `CVR` 모듈에 속합니다. 임포트 이름은 다음 규칙을 따릅니다.

| 형식 | 예 | 의미 |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | 메서드. `<n>`은 오버로드 번호입니다. |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | 속성 접근자 |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | 속성 설정자 |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | 생성자 |

중첩 타입은 밑줄로 구분합니다(`ParticleSystem_MainModule`). 호환 코드가 이름을 자동으로 만들기 때문에 빌드 로그, 트랩 메시지, [바인딩 데이터](bindings-surface.mdx)를 읽을 때만 이 이름을 보게 됩니다.

## 월드 링커와 프롭 링커

시작할 때 `WasmManager`는 `Linker` 오브젝트 두 개를 만듭니다. 두 링커는 하나의 `Engine`을 공유합니다. `BindingManager.BindWorld`는 월드 링커에, `BindingManager.BindProp`은 프롭 링커에 바인딩을 등록합니다. 콘텐츠를 로드하면 `WasmScriptingBridge`가 월드 모듈은 `WasmManager.WorldLinker`로, 아바타와 프롭 모듈은 모두 `WasmManager.PropLinker`로 인스턴스화합니다.

| 바인딩 그룹 | 월드 스크립트 | 프롭 스크립트 | 아바타 스크립트 |
| --- | --- | --- | --- |
| 자동 생성된 Unity 바인딩(대부분의 타입) | 가능 | 가능(접근 검사 적용) | 예외 발생(아래 설명 참고) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, `RenderParams` 생성자, 모든 `Graphics` 호출 | 가능 | 불가(스텁) | 불가(스텁) |
| 공유 타입의 월드 전용 멤버(오브젝트 생성자, 전역 설정자, 직접 렌더링) | 가능 | 불가(스텁) | 불가(스텁) |
| `Object.Instantiate`, `GameObject.AddComponent`(직접 작성한 바인딩) | 가능 | 불가(스텁) | 불가(스텁) |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`(직접 작성한 바인딩, 접근 검사 없음) | 가능 | 가능 | 가능 |
| `Object.Destroy`, `GameObject.GetComponent*`(직접 작성한 바인딩) | 가능 | 가능(접근 검사 적용) | 예외 발생 |
| `CVR`의 Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils | 가능 | 가능 | 가능(아래 설명 참고) |
| `CVR`의 World, WorldSettings, WorldPermissions, FileStorage | 가능(모든 `World` 멤버에서 `NotImplementedException` 발생) | 불가(스텁) | 불가(스텁) |

공유 타입의 월드 전용 멤버는 오브젝트를 만들거나 전역 상태를 바꾸는 Unity 멤버입니다. 예로 `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()`, `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, 모든 `RenderSettings` 설정자, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, `QualitySettings`의 그림자 설정자, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render`, 커맨드 버퍼 메서드가 있습니다. [바인딩 목록](bindings-surface.mdx)에서 타입별로 확인할 수 있습니다.

월드 전용 함수를 임포트하는 프롭이나 아바타 모듈도 로드됩니다. 인스턴스화하기 전에 `WasmVM.FillNonLinkedWithEmptyStubs`가 링커에서 찾지 못한 임포트를 모두 반환값을 0으로 채우는 스텁으로 정의합니다. 이 함수를 호출하면 실제 동작이나 예외 없이 `0`, `false`, 모든 값이 0인 구조체, 빈 문자열 중 하나가 반환됩니다. 오브젝트를 반환하는 호출은 핸들 `0`을 돌려줍니다. 모듈은 `-1`만 null로 처리하므로 이 핸들도 null이 아닌 오브젝트로 감쌉니다. 따라서 null 검사로는 요청한 오브젝트를 받지 못했다는 사실을 알아낼 수 없습니다.

현재 게임 빌드에서 `CVRScriptContext`는 `CVRSpawnable`(프롭)과 `CVRWorld`(월드) 루트만 인식합니다. 아바타 루트의 오브젝트 컨텍스트와 소유자 컨텍스트는 모두 `None`이 됩니다. `CheckAccess`를 통과하려면 소유자 마스크와 스크립트의 소유자 컨텍스트가 겹쳐야 하지만, `None`은 어떤 마스크와도 겹치지 않습니다. 따라서 아바타 스크립트에서는 대상을 가리지 않는 검사까지 포함해 접근 검사를 하는 모든 바인딩에서 `WasmAccessDeniedException`이 발생합니다. Unity 멤버 중에서는 `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode`, `Object.ToString`을 제외한 모든 멤버가 해당하며, 상태를 바꾸는 CVR 멤버도 모두 해당합니다. 접근 검사 없이 동작하는 멤버에는 `Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`의 접근자, `LocalPlayer.CharacterController`의 접근자, `Networking.SendMessage`와 나머지 `Networking` 호출, `WasmUtils.GetOwnerContext`가 있습니다. 바인딩된 멤버 중 약 137개가 아바타에서 동작하며 [타입 레퍼런스](types/)에 각각 표시되어 있습니다. `Vector3`, `Quaternion`, `Mathf`의 산술 연산처럼 호스트 호출이 없는 코드는 모듈 안에서 실행되므로 어떤 콘텐츠에서도 사용할 수 있습니다.

## 접근 검사

`CheckAccess`는 필요한 소유자 마스크, 필요한 범위 마스크, 대상 오브젝트의 범위를 인수로 받습니다. 오브젝트 컨텍스트는 앞에서 설명한 대로 링커를 나눠 처리하므로 검사 항목에 포함되지 않습니다.

| 검사 항목 | 값 | 값이 결정되는 방식 |
| --- | --- | --- |
| 소유자 | `Self`, `Other`, `Any` | 프롭은 소환한 플레이어의 클라이언트에서 `Self`, 그 외에는 `Other`입니다. 월드는 `Any`, 아바타는 `None`입니다. |
| 범위 | `Self`, `ExternalContent`, `GameInternal`, `Any` | 핸들마다 정해집니다. 자기 콘텐츠 안에서는 `Self`, 그 외에는 `ExternalContent`, 프리팹 에셋은 `None`입니다. |

Unity 접근자는 보통 `Self | ExternalContent` 범위를, 설정자는 `Self` 범위를 요구합니다. 다른 콘텐츠의 값은 읽을 수 있고, 자기 콘텐츠의 값은 읽고 바꿀 수 있습니다. 정적 멤버와 값 타입의 멤버에는 보통 대상 오브젝트가 없습니다. 이 경우 소유자 컨텍스트만 검사하므로 월드와 프롭에서는 모두 통과하고 아바타에서는 예외가 발생합니다. 타입 문서에서는 이런 멤버를 대상 제한 없음으로 표시합니다. [권한](../permissions.md)을 참고하세요.

## 표 읽는 법

| 열 | 의미 |
| --- | --- |
| 임포트 | 모듈 접두사를 제외한 `CVR` 모듈의 임포트 이름입니다. |
| 소유자 / 범위 | `CheckAccess`에 전달하는 마스크입니다. `none`은 바인딩에서 `CheckAccess`를 호출하지 않는다는 뜻입니다. |

시그니처에는 WASM 타입을 사용합니다. `i32`는 32비트 값이며 게스트 메모리의 포인터와 길이에도 쓰입니다. `i64`는 오브젝트 핸들에 쓰이는 64비트 값입니다. `f32`와 `f64`는 부동 소수점 값입니다.

## 핸들과 메모리

호스트 오브젝트는 64비트 핸들로 WASM 경계를 오갑니다. 핸들의 하위 32비트에는 슬롯 인덱스가, 상위 32비트에는 버전이 들어 있습니다. 이 값을 오브젝트와 연결하는 테이블은 `WasmAccessManager`에 있습니다.

핸들은 오브젝트를 식별하는 값입니다. 핸들로 포인터 연산을 하거나 나중에 쓰려고 저장해 두지 마세요. 슬롯이 해제되면 버전이 바뀌고, 기존 핸들을 쓰면 `WasmInvalidHandleException`("Handle ... is stale")이 발생합니다. null 핸들의 값은 `-1`입니다.

문자열이나 배열처럼 결과의 길이가 일정하지 않으면 호스트는 게스트 익스포트 `scripting_alloc(size)`를 호출해 받은 버퍼에 결과를 쓰고 포인터와 길이를 돌려줍니다. 호스트에서 발생한 예외는 `scripting_raise_exception`을 통해 게스트에 전달되므로 C#의 `try`와 `catch`로 처리할 수 있습니다.

## 관련 타입

| 타입 | 관련 멤버 |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared` |
| `WasmManager` | `WorldLinker`, `PropLinker` |
| `WasmScriptingBridge` | 콘텐츠 유형별 링커 선택. |
| `CVRScriptContext` | 오브젝트 및 소유자 컨텍스트 결정. |
| `WasmAccessManager` | 핸들, 범위 결정, `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld`, `RegisterProp` |

## 관련 문서

[아키텍처](../architecture.md), [권한](../permissions.md), [제한](../limits.md)을 참고하세요.
