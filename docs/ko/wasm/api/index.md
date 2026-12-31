---
title: API 레퍼런스
description: "ChilloutVR WASM API와 타입별 월드, 프롭, 아바타 지원 여부 확인법, 변경 가능한 오브젝트 및 호출 거부를 설명합니다."
tags: [wasm, api, reference]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "39eabaf4caf3"
---

`WasmBehaviour` 스크립트에서는 일반 C#에 더해 ChilloutVR API, `WasmScripting`의 편의 기능, Unity API의 상당 부분을 사용할 수 있습니다. 각 API의 구성과 타입 문서에서 지원 여부를 확인하는 방법, 변경할 수 있는 오브젝트, 실행 중인 콘텐츠에서 호출이 지원되지 않을 때의 동작을 설명합니다.

이 절의 설명은 CCK 4.0.3-Preview.2-WASM(CCK WASM 모듈 0.0.86)과 게임의 public-scripting 2026-12-31 빌드(27800895)를 기준으로 합니다.

## 호출할 수 있는 API [#what-you-can-call]

| 구분 | 네임스페이스 | 구성 | 관련 문서 |
| --- | --- | --- | --- |
| ChilloutVR API | `CVR` | `Player`, `LocalPlayer`, `LocalPlayer.CharacterController`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, `World`, `WorldSettings`, `CVRInput`, 그리고 `Networking`과 `SendType`(빌드에서는 `CVR`, Unity에서는 `WasmScripting`에 속하므로 두 네임스페이스를 모두 가져옵니다.) | [CVR API](cvr-bindings.md) |
| 스크립팅 편의 기능 | `WasmScripting` | `WasmBehaviour`, `FileStorage`, `WorldPermissions`, `WasmUtils`, `BufferWriter`, `BufferReader`, 직렬화 및 이벤트 특성 | [CVR API](cvr-bindings.md), [BufferReader와 BufferWriter](buffer-reader-writer.md), [WASM 스크립트용 C# 특성](available-attributes.md) |
| Unity API | `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables`, `UnityEngine.EventSystems` | 트랜스폼, 물리, 렌더링, 오디오, 애니메이션, UI, 텍스트, 내비게이션 관련 타입 약 320개 | [UnityEngine 바인딩 목록](unity-surface.md), [타입 레퍼런스](/wasm/api/types/), [바인딩 목록](bindings-surface.mdx) |
| 일반 C# | `System` 및 나머지 .NET | 수학 연산, 문자열, 컬렉션, LINQ 및 `Vector3`, `Quaternion`, `Color`와 같은 Unity 값 타입 | 게임에 요청할 필요 없이 스크립트 내부에서 실행되므로 모든 콘텐츠 유형에서 동작합니다. |

`Application`, `PlayerPrefs`, 코루틴 등 이외의 기능은 제공되지 않습니다. 자주 사용하는 API 중 지원되지 않는 항목과 대체 방법은 [노출되지 않은 API](not-exposed.md)에 정리되어 있습니다.

## Unity와 빌드에서 모두 컴파일되는 코드 작성 [#write-code-that-compiles-in-unity-and-in-the-build]

스크립트는 두 번 컴파일됩니다. Unity는 CCK에 포함된 API를 기준으로 컴파일하므로 스크립트를 편집하고 Inspector에서 필드 값을 설정할 수 있습니다. 빌드할 때 CCK는 게임에서 실행하는 API인 CCK WASM 모듈 0.0.86을 기준으로 다시 컴파일합니다. 실제 게임에서는 두 번째 컴파일 결과를 사용하며 두 API의 내용은 정확히 일치하지 않습니다.

| Unity에서 | 빌드에서 | 대응 방법 |
| --- | --- | --- |
| `StartCoroutine`, `Invoke`, `Application`, `PlayerPrefs`, `Resources`, `[TextArea]`, `[ContextMenu]` 등 바인딩되지 않은 Unity 멤버 | 존재하지 않습니다. 주로 CS0103, CS0117, CS0246 또는 CS1061 오류로 빌드가 실패합니다. | 사용하지 않습니다. Unity 전용 특성은 `#if !CVR_SCRIPTING_ENVIRONMENT` 안에 작성합니다. |
| `Networking`과 `SendType`이 `WasmScripting`에 속함 | `CVR`에 속함 | `using CVR;`과 `using WasmScripting;`을 작성하고 짧은 이름을 사용합니다. |
| `WasmAccessDeniedException`이 존재함 | 해당 이름으로 존재하지 않음 | `Exception`을 처리합니다. [처리할 수 있는 오류](#errors-you-can-catch)를 참조합니다. |
| `CVRFile.Bytes`의 타입은 `byte[]` | 타입은 `Span<byte>` | 스팬으로 사용합니다. |
| `CVR.CVRCamera`가 존재함 | 존재하지 않음 | 사용하지 않습니다. [CVR 카메라](cvr-camera.md)를 참조합니다. |
| `CVR.CVRClone`, `CVR.CVRUtils`, `CVR.WasmVM`이 존재하지 않음 | 존재함 | 이 타입을 사용하는 코드는 `#if CVR_SCRIPTING_ENVIRONMENT` 안에 작성합니다. 실제로 동작하는 것은 `CVRUtils.CrashVM()`뿐입니다. [제한](../limits.md#what-a-call-that-runs-over-does)을 참조합니다. |
| `CVRLayers`가 `ABI_RC.Core`에 속함 | `CVR.CVRLayers` | [레이어](/cck/layers#the-layer-table)에 나온 레이어 번호를 사용합니다. |

두 환경 모두에서 이름이 충돌하는 경우도 있습니다. `using CVR;`과 `using UnityEngine;`을 함께 쓰면 `Avatar`가 `CVR.Avatar` 또는 `UnityEngine.Avatar`를 가리킬 수 있으므로 `CVR.Avatar`로 작성해야 합니다. 그렇지 않으면 CS0104 오류로 컴파일에 실패합니다.

빌드 시 콘텐츠 유형에 따라 `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP`, `CVR_SCRIPTING_CONTEXT_AVATAR` 중 하나가 정의되므로 `#if CVR_SCRIPTING_CONTEXT_WORLD`로 프롭에서 월드 전용 코드를 제외할 수 있습니다. Unity에서는 이 기호가 모두 정의되지 않으며, 런타임에는 `WasmUtils.GetObjectContext()`로 같은 정보를 확인할 수 있습니다.

`CVR_SCRIPTING_ENVIRONMENT`는 모든 빌드에서 정의되며 Unity에서는 정의되지 않습니다. 따라서 `#if CVR_SCRIPTING_ENVIRONMENT`로 Unity에서 빌드 전용 이름을 제외하고 `#if !CVR_SCRIPTING_ENVIRONMENT`로 빌드에서 Unity 전용 코드를 제외할 수 있습니다([전처리기 기호](../authoring.md#compile-defines) 참조).

## 타입 문서 읽는 방법 [#reading-a-type-page]

바인딩된 모든 타입은 [타입 레퍼런스](/wasm/api/types/)에 개별 문서가 있습니다. 멤버마다 월드, 프롭, 아바타 스크립트의 지원 여부를 나타내는 배지 세 개가 표시됩니다.

| 배지 | 의미 |
| --- | --- |
| Works | 호출이 동작합니다. Access 열에서 사용할 수 있는 오브젝트를 확인합니다. |
| Limited | 일부 오버로드만 동작하거나 읽기 또는 쓰기 중 한쪽만 가능합니다. |
| Does nothing | 월드 전용 멤버입니다. 프롭과 아바타에서는 컴파일되지만 아무 동작도 하지 않고 기본값을 반환합니다. |
| Throws | 호출하면 예외가 발생합니다. 아바타에서는 접근 검사를 거치는 모든 멤버가 해당합니다. |

| Access | 의미 |
| --- | --- |
| none | 검사하지 않으므로 아바타 스크립트에서도 동작합니다. |
| any target | 모든 오브젝트를 허용합니다. 월드와 프롭에서는 예외가 발생하지 않고 아바타에서는 항상 예외가 발생합니다. |
| own or other content | 스크립트가 속한 콘텐츠와 씬의 다른 콘텐츠를 허용합니다. 프리팹 에셋을 대상으로 하면 예외가 발생합니다. |
| own content only | 스크립트가 속한 콘텐츠의 오브젝트만 허용하며 나머지는 예외가 발생합니다. |
| spawner's copy only | 프롭에서는 소환한 플레이어의 클라이언트에서 실행되는 스크립트 인스턴스만 호출할 수 있습니다. 월드 스크립트는 항상 검사를 통과합니다. |

같은 속성도 읽기와 쓰기의 조건이 서로 다른 경우가 많습니다. `Transform.position`은 다른 콘텐츠의 값도 읽을 수 있지만 쓰려면 스크립트가 속한 콘텐츠여야 합니다. [바인딩 목록](bindings-surface.mdx)에서는 모든 멤버의 동일한 정보를 한곳에서 검색할 수 있으며, 게임이 아바타, 프롭, 월드에 각 컴포넌트 타입을 유지하는지도 확인할 수 있습니다.

## 스크립트가 속한 콘텐츠 [#your-own-content]

오브젝트를 다루는 대부분의 호출은 먼저 그 오브젝트가 어느 콘텐츠에 속하는지 검사합니다.

| 스크립트 위치 | 스크립트가 속한 콘텐츠의 범위 |
| --- | --- |
| 월드 | 월드 자체 씬의 모든 오브젝트(스크립트가 해당 씬에 생성한 오브젝트 포함) |
| 프롭 | 프롭의 루트 오브젝트와 그 아래의 모든 오브젝트 |
| 아바타 | 현재 게임 빌드에서 사용할 수 있는 대상 없음(아래 설명 참조) |

플레이어와 그 아바타, 다른 프롭, 포털, 게임 자체 오브젝트 등 나머지는 모두 다른 콘텐츠에 해당합니다. 다른 콘텐츠의 값은 대개 읽을 수 있지만 변경하면 예외가 발생합니다. 어느 씬에도 속하지 않은 프리팹 에셋은 읽기를 포함한 모든 호출에서 거부됩니다. `Instantiate`도 마찬가지이므로 월드에서 복제본을 소환하려면 씬에 비활성화된 템플릿 오브젝트를 두고 이를 인스턴스화합니다. `Physics.Raycast`나 `Time.time`과 같은 정적 멤버에는 대상 오브젝트가 없으므로 스크립트가 실행되는 콘텐츠 유형에만 영향을 받습니다.

프롭 스크립트는 프롭을 로드한 클라이언트 중 Scripts 콘텐츠 필터에서 실행을 허용한 모든 클라이언트에서 실행됩니다(기본값은 프롭을 소환한 플레이어와 그 친구들의 클라이언트). 소환한 플레이어의 컴퓨터에서 실행되는 인스턴스만 소유자로 취급되며 `Prop.Destroy()` 같은 일부 호출은 소유자의 인스턴스에서만 가능합니다. `WasmUtils.GetOwnerContext()`로 현재 인스턴스가 어느 쪽인지 확인합니다. 월드 스크립트 역시 모든 클라이언트에서 실행되며 소유자 관련 검사를 모두 통과합니다.

아바타 스크립트는 로드되고 실행되지만 현재 게임 빌드에서는 소유자가 지정되지 않으므로 접근 검사를 거치는 모든 호출에서 예외가 발생합니다. `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString`, `Object.GetHashCode`를 제외한 모든 Unity 멤버와 값을 변경하는 모든 CVR 호출이 해당합니다. 일반 C#, 대부분의 CVR 읽기 접근자(`Player.GetUserId()`, `GetUsername()` 제외), `Networking`, `CVRInput`, `== null` 검사는 여전히 동작하며 타입 문서에서 멤버별 지원 여부를 확인할 수 있습니다.

오브젝트를 변경할 수 있는지 미리 확인하려면 `WasmUtils.GetScopeContext(obj)`를 호출합니다. 스크립트가 속한 콘텐츠는 `Self`, 다른 콘텐츠는 `ExternalContent`, 프리팹 에셋은 `None`을 반환합니다. 다음 월드 또는 프롭 스크립트는 지정한 오브젝트가 같은 월드 또는 프롭에 속할 때만 회전시킵니다.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SafeRotator : WasmBehaviour
{
    public Transform target;   // any object, set in the inspector

    void Update()
    {
        if (target == null) return;   // never set, or destroyed since

        // Only change objects that belong to this world or prop.
        if (WasmUtils.GetScopeContext(target) != CVRScriptScopeContext.Self) return;

        try
        {
            target.Rotate(0f, 45f * Time.deltaTime, 0f);
        }
        catch (Exception e)
        {
            Exception cause = e.GetBaseException();   // debug builds wrap the error, see below
            Debug.LogWarning("SafeRotator stopped: " + cause.Message);
            target = null;
        }
    }
}
```

Unity의 Play Mode에서는 이러한 접근 조건을 검증할 수 없습니다. 에디터에서 CCK는 모든 오브젝트를 스크립트가 속한 콘텐츠로, 모든 스크립트를 소유자로 취급하므로 게임에서 예외가 발생하는 호출도 정상적으로 동작합니다. 월드 스크립트는 Build & Test로 게임에서 테스트합니다. 현재 게임 빌드에서 Build & Test는 프롭을 소환하지 않으므로 프롭을 업로드하고 소환한 후 소환한 플레이어가 아닌 두 번째 클라이언트에서 다시 확인합니다. 해당 플레이어가 소환한 플레이어의 친구이거나 프롭의 Scripts 필터를 Show로 설정했을 때만 두 번째 클라이언트에서 프롭 스크립트가 실행됩니다.

## 현재 콘텐츠에서 지원되지 않는 호출의 동작 [#when-a-call-does-not-work-where-you-are]

네 가지 결과가 발생할 수 있으며 빌드 중에 확인할 수 있는 것은 첫 번째뿐입니다.

| 결과 | 발생 조건 | 확인할 수 있는 현상 |
| --- | --- | --- |
| 빌드 실패 | 빌드의 API에 멤버가 없음 | Unity에서 스크립트가 컴파일되었더라도 CCK 빌드 출력에 C# 오류가 표시됩니다. 주로 CS0103, CS0117, CS0246 또는 CS1061입니다. |
| 호출이 아무 동작도 하지 않음 | 프롭 또는 아바타 스크립트에서 월드 전용 멤버 호출 | 오류가 발생하지 않습니다. 숫자는 0, `bool`은 false, 구조체는 모든 값이 0으로 반환됩니다. Unity 멤버의 문자열과 배열은 `null`, `FileStorage` 같은 CVR 멤버에서는 빈 문자열과 배열을 반환합니다. 오브젝트를 반환해야 하는 호출은 `null`이나 `null`은 아니지만 실제로 존재하지 않는 오브젝트를 반환합니다. 이를 사용하면 `Handle resolves to ..., expected ...` 오류가 발생하거나 스크립트가 속한 콘텐츠의 다른 오브젝트에 동작이 적용됩니다. |
| 호출에서 예외 발생 | 접근 검사 실패, 제한 도달 또는 미구현 멤버 호출 | 게임의 메시지가 포함된 예외가 발생합니다. 아래 설명을 참조합니다. |
| 스크립트 실행 중단 | 한 번의 호출이 허용된 실행 시간을 초과함 | [제한](../limits.md) 참조 |

프롭에서도 사용할 수 있는 공용 코드라면 월드 전용 멤버를 호출하기 전에 `WasmUtils.GetObjectContext()`로 콘텐츠 유형을 검사해야 합니다. 호출한 뒤에는 아무 동작도 하지 않았는지 확인할 방법이 없기 때문입니다.

### 처리할 수 있는 오류 [#errors-you-can-catch]

자주 발생하는 오류 메시지는 다음과 같습니다.

| 메시지 | 원인 |
| --- | --- |
| `... requires Self scope, the target object is ExternalContent.` | 스크립트가 속한 콘텐츠 밖의 오브젝트를 변경함 |
| `... requires Self or ExternalContent scope, the target object is None.` | 대상 오브젝트가 프리팹 에셋임 |
| `... requires Any owner context, this script runs as None.` | 아바타 스크립트에서 접근 검사를 거치는 멤버를 호출함 |
| `... requires Self owner context, this script runs as Other.` | 소환한 플레이어 외의 클라이언트에서 실행되는 프롭 스크립트가 소유자 전용 멤버를 호출함 |
| `The method or operation is not implemented.` | 멤버는 존재하지만 아직 구현되지 않음(`World`, `Player.SetOriginPosition`) |
| `Texture dimensions are out of range ...`, `Physics.gravity magnitude is capped at 1000.` 등 | 안전 제한에 도달함. [제한 및 안전 규칙](unity-surface.md#limits-and-safety-rules) 참조 |
| `File Storage API is currently not permitted. ...` | 플레이어가 파일 저장소 권한을 허용하지 않음 |

접근 오류 메시지의 첫 단어는 게임에서 사용하는 멤버 이름입니다. 예를 들어 `Transform_set_position_1`은 `Transform.position`의 설정자를 가리킵니다.

빌드 방식에 따라 `catch`에서 받는 예외가 달라집니다. 일반 빌드(Build & Test, 업로드)에서 게임이 보고하는 모든 오류는 위 메시지를 담은 `WasmScripting.WasmRemoteException`으로 전달됩니다. 이 타입은 빌드에만 존재하므로 Unity에서는 해당 타입을 대상으로 한 `catch`를 컴파일할 수 없습니다. 디버그 빌드(Unity의 Play Mode 또는 `CCKWasmProjectDescriptor`에서 디버깅을 켠 경우)에서는 `try` 안에서 발생한 모든 예외를 CCK가 별도의 예외로 감싸서 `catch`에 전달하며, 직접 작성한 코드에서 발생한 오류도 마찬가지입니다. 이때 `e.Message`는 실제 오류 메시지가 아닙니다(감싸는 예외 자체에는 메시지가 없고 리플렉션을 켜지 않았다면 `Exception_WasThrown, ...` 같은 형태로 표시됩니다). 실제 예외는 `e.InnerException`에 있습니다. 따라서 `catch`에서는 특정 예외 타입 대신 `Exception`을 처리하고 위 예제처럼 `e.GetBaseException().Message`로 메시지를 읽습니다. `catch (IndexOutOfRangeException)`처럼 타입을 지정하면 일반 빌드에서는 해당 예외를 처리할 수 있지만 디버그 빌드에서는 일치하지 않습니다.

예외 처리 여부와 관계없이 게임은 `Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.` 같은 로그 줄과 예외의 전체 내용을 기록합니다. 처리하지 않은 예외도 로그에 기록됩니다(`OnWorldPermissionsChanged`에서 발생하면 `TrapException`으로 표시됩니다. [월드 권한](../world-permissions.md#when-your-script-learns-the-answer) 참조). `Update`처럼 여러 스크립트에 한꺼번에 전달되는 이벤트에서 예외가 발생하면 나머지 스크립트에 대한 이벤트 전달도 중단됩니다. 같은 월드나 프롭에서 아직 `Update`를 받지 못한 비헤이비어는 해당 프레임에 이벤트를 받지 못합니다.

### 오브젝트 참조 [#objects-you-hold]

API에서 받은 오브젝트는 게임 내부 오브젝트에 대한 참조이며 해당 클라이언트의 스크립트용 테이블에 보관됩니다. `== null`로 검사하면 게임에 오브젝트가 아직 존재하는지 확인할 수 있습니다. `is null`, `?.`, `??`는 C# 변수만 확인합니다. 파괴된 오브젝트는 `null`과 같다고 판정되며 호출하면 예외가 발생합니다.

참조는 현재 클라이언트의 해당 스크립트에서만 의미가 있으므로 파일 저장소에 보관하거나 네트워크 메시지로 전송하지 않습니다. 대신 `Player.GetNetworkId()`나 스크립트가 속한 콘텐츠의 오브젝트 배열 인덱스처럼 일정하게 유지되는 값을 전송합니다. `Player.GetAllPlayers()`나 `GetComponents<T>()` 등으로 받은 배열은 호출 시점에 만들어진 복사본입니다. 최신 데이터가 필요하면 다시 호출하고, 매 프레임 요청하는 대신 가져온 값을 필드에 보관합니다([성능](../performance.md) 참조).

모든 코드는 호출한 이벤트가 실행되는 동안 게임의 메인 스레드에서 실행됩니다. `CCKWasmProjectDescriptor`에서 활성화하지 않는 한 리플렉션은 꺼져 있으며, 활성화하면 모듈 크기가 크게 늘어납니다.

## 기능별 문서 [#where-to-find-each-area]

| 작업 | 문서 |
| --- | --- |
| 플레이어, 프롭, 아바타, 포털 찾기 | [CVR API](cvr-bindings.md) |
| 로컬 플레이어 이동, 속력, 점프, 중력 변경 | [LocalPlayer.CharacterController](character-controller.md) |
| 플레이어 입력 읽기 또는 덮어쓰기 | [CVR 입력](cvr-input.md) |
| 프롭이나 다른 플레이어 숨기기 | [월드 설정](world-settings.md) |
| 플레이어의 카메라 또는 직접 만든 카메라 사용 | [CVR 카메라](cvr-camera.md) |
| 다른 플레이어에게 데이터 전송 | [네트워킹](../networking.md) 및 [BufferReader와 BufferWriter](buffer-reader-writer.md) |
| 다음 방문까지 데이터 저장 | [파일 저장소](../file-storage.md) 및 [월드 권한](../world-permissions.md) |
| Inspector에서 필드 설정, 버튼으로 메서드 호출 | [WASM 스크립트용 C# 특성](available-attributes.md) 및 [직렬화](../serialization.md) |
| 플레이어 입장, 트리거 및 입력에 반응 | [이벤트](../events.md) |
| Unity 타입 사용 및 제한 확인 | [UnityEngine 바인딩 목록](unity-surface.md) |
| 지원되지 않는 기능의 원인 확인 | [노출되지 않은 API](not-exposed.md) |
| 개별 멤버 확인 | [타입 레퍼런스](/wasm/api/types/) 또는 [바인딩 목록](bindings-surface.mdx) |
