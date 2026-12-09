---
title: API 레퍼런스
description: CVR WASM 스크립트에서 호출할 수 있는 API와 임포트 이름 규칙을 설명하고, 월드와 프롭 및 아바타에서 사용할 수 있는 바인딩을 비교합니다.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "6a68d70e660f"
---

C# 스크립트에서 Unity 타입과 일부 CVR 타입(`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking` 등)의 멤버를 호출하면 각 호출은 WASM 임포트로 컴파일됩니다. 게임은 콘텐츠 유형에 따라 두 링커 중 하나에서 임포트에 맞는 바인딩을 찾습니다. 월드 스크립트에는 월드 링커를, 프롭과 아바타 스크립트에는 프롭 링커를 사용합니다. 월드 링커는 프롭 링커의 모든 바인딩에 더해 오브젝트 생성, 전역 렌더링 및 물리 상태, GPU 연산, `Input`, World, WorldSettings, WorldPermissions, FileStorage API를 제공합니다.

이 문서의 설명은 CCK 4.0.3-Preview.2-WASM(WASM 모듈 0.0.86)과 게임의 public-scripting 브랜치 빌드(2026-12-08, 빌드 27217775, 스크립팅을 지원하는 2026.4.0 정식 릴리스)를 기준으로 합니다.

## API 레퍼런스 문서 [#pages-in-this-section]

| 문서 | 주요 내용 |
| --- | --- |
| [바인딩 목록](bindings-surface.mdx) | 네임스페이스별 전체 Unity 바인딩 타입과 월드 및 프롭에서의 지원 여부 |
| [CVR 호스트 함수](cvr-bindings.md) | API별로 정리한 `CVR` 모듈의 전체 임포트와 접근 검사 조건 |
| [LocalPlayer.CharacterController](character-controller.md) | 로컬 플레이어의 이동, 중력, 점프, 텔레포트 제어 |
| [UnityEngine 바인딩 목록](unity-surface.md) | 스크립트에서 자주 쓰는 Unity 타입의 활용법 |
| [노출되지 않은 API](not-exposed.md) | 샌드박스에서 빠진 API와 대체 수단 |
| [WASM 스크립트용 C# 특성](available-attributes.md) | WASM 빌드 도구 모음에서 인식하는 특성 |
| [BufferReader와 BufferWriter](buffer-reader-writer.md) | 네트워크 메시지와 파일 데이터를 바이너리 형식으로 묶는 헬퍼 |
| [CVR 입력](cvr-input.md) | `CVR.CVRInput`을 통한 로컬 플레이어 입력 읽기와 덮어쓰기 |
| [CVR 카메라](cvr-camera.md) | `CVR.CVRCamera` 스텁의 현재 빌드 지원 상태 |
| [월드 설정](world-settings.md) | `CVR.WorldSettings`를 통한 프롭과 플레이어의 로컬 표시 여부 제어 |

## 스크립트에서 게임까지의 호출 경로 [#how-a-call-reaches-the-game]

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

스크립트를 컴파일할 때는 CCK WASM 모듈의 호환 코드를 참조합니다. 호환 코드는 Unity나 CVR 멤버 호출을 WASM 임포트로 바꾸며, 예를 들어 `UnityEngine` 모듈의 `Transform_set_position_1`이 이런 임포트 이름입니다. 게임에서는 월드 또는 프롭 링커의 호스트 델리게이트가 임포트를 받아 `WasmAccessManager.CheckAccess`로 소유자, 범위, 대상 오브젝트의 범위를 검사한 뒤 실제 Unity 또는 CVR 멤버를 호출합니다.

CCK는 빌드 시 게스트 호환 코드가 들어 있는 CCK WASM 모듈을 다운로드합니다. 호스트 구현은 타입별로 `WasmScripting.Bindings.<Namespace>.<Type>Links` 클래스(예를 들어 `WasmScripting.Bindings.UnityEngine.TransformLinks`)로 생성되며, CCK와 게임의 `Assembly-CSharp.dll`에 각각 포함됩니다. 일부 Unity 바인딩은 `WasmScripting.Bindings.Manual`에 직접 작성하고, CVR API는 `WasmScripting.PlayerBindings` 같은 바인더 클래스에 둡니다.

## 임포트 이름 규칙 [#import-naming]

WASM 임포트는 바인딩된 타입의 C# 네임스페이스에 따라 모듈을 나눕니다. Unity 바인딩의 모듈 이름은 `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro`이며, CVR API는 `CVR` 모듈에 들어갑니다. 각 모듈에서 임포트 이름은 같은 규칙을 따릅니다.

| 이름 형식 | 예시 | 멤버 종류 |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | 메서드이며, `<n>`은 오버로드를 구분하는 번호입니다. |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | 속성의 읽기 접근자 |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | 속성 설정자 |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | 생성자 |

중첩 타입의 이름은 `ParticleSystem_MainModule`처럼 바깥 타입과 안쪽 타입 사이를 밑줄로 연결합니다. 호환 코드가 임포트 이름을 자동으로 정하므로 빌드 로그, 트랩 메시지, [바인딩 데이터](bindings-surface.mdx)에서만 이 이름을 접하게 됩니다.

## 월드 링커와 프롭 링커 [#world-linker-versus-prop-linker]

시작 시 `WasmManager`가 만드는 `Linker` 오브젝트 두 개는 하나의 `Engine`을 공유합니다. `BindingManager.BindWorld`는 월드 링커에, `BindingManager.BindProp`은 프롭 링커에 각각 바인딩을 등록합니다. 콘텐츠가 로드되면 `WasmScriptingBridge`는 월드 모듈의 인스턴스를 `WasmManager.WorldLinker`로 만들고, 아바타와 프롭 모듈의 인스턴스는 모두 `WasmManager.PropLinker`로 만듭니다.

| 바인딩 그룹 | 월드 스크립트 | 프롭 스크립트 | 아바타 스크립트 |
| --- | --- | --- | --- |
| 자동으로 생성하는 Unity 바인딩(대부분의 타입) | 사용 가능 | 접근 검사 통과 시 사용 가능 | 예외 발생(아래 설명 참고) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, `RenderParams` 생성자, 인수 12개를 받는 `DrawMeshInstanced` 오버로드를 제외한 모든 `Graphics` 호출 | 사용 가능 | 스텁만 제공 | 스텁만 제공 |
| 공유 타입의 월드 전용 멤버(오브젝트 생성자, 전역 설정자, 직접 렌더링) | 사용 가능 | 스텁만 제공 | 스텁만 제공 |
| `Object.Instantiate`, `GameObject.AddComponent`(직접 작성한 바인딩) | 사용 가능 | 스텁만 제공 | 스텁만 제공 |
| Unity 2022 호환 임포트(`Rigidbody.velocity`, `drag`, `PhysicMaterial`, `Object.GetInstanceID` 등, [Unity 2022 호환 임포트](unity-surface.md#compatibility-imports) 참고) | 사용 가능 | 접근 검사 통과 시 사용 가능 | 예외 발생 |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`(직접 작성한 바인딩, 접근 검사 없음) | 사용 가능 | 사용 가능 | 사용 가능 |
| `Object.Destroy`, `GameObject.GetComponent*`(직접 작성한 바인딩) | 사용 가능 | 접근 검사 통과 시 사용 가능 | 예외 발생 |
| `CVR`의 Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils | 사용 가능 | 사용 가능 | 사용 가능(아래 설명 참고) |
| `CVR`의 World, WorldSettings, WorldPermissions, FileStorage | 사용 가능(모든 `World` 멤버에서 `NotImplementedException` 발생) | 스텁만 제공 | 스텁만 제공 |

공유 타입이라도 오브젝트를 생성하거나 전역 상태를 바꾸는 Unity 멤버는 월드 전용입니다. 생성자 중에서는 `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()`(오버로드 하나 제외), `new RenderTexture()`, `new AnimationClip()`이 이에 해당합니다. 그 밖에 `RenderTexture.GetTemporary`, `Sprite.Create`, 모든 `RenderSettings` 설정자, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, `QualitySettings`의 그림자 설정자, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render`, 커맨드 버퍼 메서드 등이 있으며, 타입별 멤버는 [바인딩 목록](bindings-surface.mdx)에 정리되어 있습니다.

프롭이나 아바타 모듈이 월드 전용 함수를 임포트해도 모듈은 로드됩니다. 모듈의 인스턴스를 만들기 전에 `WasmVM.FillNonLinkedWithEmptyStubs`가 링커에서 찾지 못한 임포트를 모두 반환값을 0으로 채우는 스텁으로 정의하기 때문입니다. 스텁을 호출하면 아무 동작도 하지 않고 예외도 발생하지 않으며, 반환 타입에 따라 `0`, `false`, 모든 값이 0인 구조체, 빈 문자열을 돌려줍니다. 오브젝트를 반환하는 호출에서는 핸들 `0`이 돌아오지만, 모듈은 `-1`만 null로 처리하므로 이 핸들을 null이 아닌 오브젝트로 감쌉니다. 따라서 요청한 오브젝트를 받지 못했는데도 null 검사를 통과합니다.

현재 게임 빌드의 `CVRScriptContext`는 프롭의 `CVRSpawnable`과 월드의 `CVRWorld`만 콘텐츠 루트로 인식하므로, 아바타의 오브젝트 컨텍스트와 소유자 컨텍스트는 모두 `None`입니다. `CheckAccess`를 통과하려면 소유자 마스크와 스크립트의 소유자 컨텍스트에 겹치는 비트가 있어야 하지만, `None`은 어떤 마스크와도 겹치지 않습니다. 이 때문에 아바타 스크립트에서 접근 검사를 하는 바인딩을 호출하면 대상 제한이 없어도 `WasmAccessDeniedException`이 발생합니다. Unity 멤버는 `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode`, `Object.ToString`을 제외하면 모두 이 제약을 받으며, 상태를 바꾸는 CVR 멤버도 마찬가지입니다. 접근 검사 없이 동작하는 멤버는 `Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`의 읽기 접근자, `LocalPlayer.CharacterController`의 읽기 접근자, `Networking.SendMessage`를 비롯한 모든 `Networking` 호출, `WasmUtils.GetOwnerContext`입니다. 바인딩된 멤버 가운데 아바타에서 동작하는 약 137개는 [타입 레퍼런스](types/)에 각각 표시되어 있습니다. `Vector3`, `Quaternion`, `Mathf`의 산술 연산처럼 호스트를 호출하지 않는 코드는 모듈 내부에서 실행되므로 모든 콘텐츠 유형에서 동작합니다.

## 접근 검사 [#access-checks]

`CheckAccess`가 받는 인수는 호출에 필요한 소유자 마스크와 범위 마스크, 그리고 대상 오브젝트의 범위입니다. 오브젝트 컨텍스트는 앞서 설명한 링커 구분으로 처리하므로 여기서는 검사하지 않습니다.

| 검사 항목 | 값 | 값이 결정되는 방식 |
| --- | --- | --- |
| 소유자 | `Self`, `Other`, `Any` | 프롭을 소환한 플레이어의 클라이언트에서는 `Self`, 다른 클라이언트에서는 `Other`입니다. 월드에는 `Any`, 아바타에는 `None`이 적용됩니다. |
| 범위 | `Self`, `ExternalContent`, `GameInternal`, `Any` | 핸들마다 범위가 정해집니다. 대상이 스크립트와 같은 콘텐츠에 속하면 `Self`, 외부에 있으면 `ExternalContent`이며, 프리팹 에셋에는 `None`이 적용됩니다. |

Unity의 읽기 접근자는 대개 `Self | ExternalContent` 범위를 요구하고 설정자는 `Self` 범위를 요구하므로, 다른 콘텐츠의 값도 읽을 수 있지만 변경할 수 있는 값은 스크립트가 속한 콘텐츠의 값으로 한정됩니다. 정적 멤버와 값 타입의 멤버에는 보통 대상 오브젝트가 없어 소유자 컨텍스트만 검사합니다. 이 경우 월드와 프롭 스크립트는 모두 검사를 통과하고 아바타 스크립트에서는 예외가 발생합니다. 타입 문서에는 이런 멤버를 ‘대상 제한 없음’으로 표시하며, 검사 규칙은 [권한과 접근 제어](../permissions.md)에 나와 있습니다.

## 표의 열과 WASM 타입 표기 [#reading-the-tables]

| 열 | 의미 |
| --- | --- |
| 임포트 | `CVR` 모듈의 임포트 이름이며, 모듈 접두사는 생략합니다. |
| 소유자 / 범위 | `CheckAccess`에 넘기는 마스크입니다. 값이 `none`이면 바인딩은 `CheckAccess`를 호출하지 않습니다. |

시그니처는 WASM 타입으로 표기합니다. `i32`는 32비트 값으로 게스트 메모리의 포인터와 길이에도 쓰이고, `i64`는 오브젝트 핸들에 쓰이는 64비트 값입니다. `f32`와 `f64`는 부동 소수점 값을 나타냅니다.

## 핸들과 메모리 [#handles-and-memory]

호스트와 게스트 사이에서는 호스트 오브젝트를 64비트 핸들로 전달합니다. 핸들은 하위 32비트에 슬롯 인덱스, 상위 32비트에 버전을 담으며, 핸들과 오브젝트를 연결하는 테이블은 `WasmAccessManager`에 있습니다.

핸들은 포인터가 아니므로 핸들을 대상으로 산술 연산을 하거나 나중에 재사용할 목적으로 저장하지 않습니다. 슬롯이 해제되면 버전이 바뀌므로 예전 핸들을 사용하면 `WasmInvalidHandleException`("Handle ... is stale")이 발생합니다. null을 나타내는 핸들은 `-1`입니다.

문자열이나 배열처럼 길이가 가변적인 결과를 반환할 때는 호스트가 게스트 익스포트 `scripting_alloc(size)`를 호출하고, 돌려받은 버퍼에 결과를 쓴 뒤 포인터와 길이를 반환합니다. 호스트 예외는 `scripting_raise_exception`을 통해 게스트에서 발생하므로 C#의 `try`와 `catch`로 처리할 수 있습니다.

## 소스 [#source]

| 타입 | 관련 멤버 또는 역할 |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared` |
| `WasmManager` | `WorldLinker`, `PropLinker` |
| `WasmScriptingBridge` | 콘텐츠 유형에 따른 링커 선택 |
| `CVRScriptContext` | 오브젝트 컨텍스트와 소유자 컨텍스트 결정 |
| `WasmAccessManager` | 핸들 관리, 범위 판정, `CheckAccess` |
| `RegisterBindings` | `RegisterWorld`, `RegisterProp` |
| `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | 두 링커에 등록되는 Unity 2022 호환 임포트 |

## 관련 문서 [#related]

API가 동작하는 구조는 [WASM 런타임 구조](../architecture.md)에, 접근 조건과 실행 한도는 [권한과 접근 제어](../permissions.md)와 [제한](../limits.md)에 나와 있습니다.
