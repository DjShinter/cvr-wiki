---
title: 권한과 접근 제어
description: CVR이 월드 및 프롭 링커, 소유자 컨텍스트, 범위 컨텍스트와 바인딩별 접근 검사로 WASM 스크립트의 접근을 제한하는 방식입니다.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

WASM 스크립트가 어디까지 접근할 수 있는지는 두 단계에서 결정됩니다. 먼저 콘텐츠 유형에 따라 링커가 정해지므로 프롭과 아바타에는 월드 전용 API가 아예 없습니다. 다음으로 각 바인딩에서 `WasmAccessManager.CheckAccess`가 스크립트의 소유자 컨텍스트와 대상 오브젝트의 범위를 해당 바인딩에 하드코딩한 마스크와 대조합니다. 마스크와 일치하지 않으면 `WasmAccessDeniedException`이 발생합니다.

## 1단계에서 사용하는 링커

CCK 4.0.2 Preview.3부터 런타임에서 오브젝트 컨텍스트를 검사하지 않습니다. 월드는 월드 링커로, 프롭과 아바타는 프롭 링커로 인스턴스를 생성합니다. [WASM 런타임 구조](architecture.md#two-linkers-world-and-prop)를 참고하세요. `Object.Instantiate`, `FileStorage.WriteFile`, `RenderSettings.fog = ...` 같은 월드 전용 함수는 프롭 링커에 정의되어 있지 않습니다. 로드할 때 해당 임포트를 빈 스텁으로 채웁니다. 그래서 프롭이나 아바타에서 호출하면 예외 없이 기본값이 반환되므로 처음에는 원인을 알아차리기 어렵습니다.

| 콘텐츠 | 링커 | 월드 전용 API 사용 가능 여부 |
| --- | --- | --- |
| 월드 | 월드 링커 | 가능 |
| 프롭 | 프롭 링커 | 불가 |
| 아바타 | 프롭 링커 | 불가 |

컴파일할 때 코드를 분기하려면 `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP`, `CVR_SCRIPTING_CONTEXT_AVATAR` 전처리기 기호를 사용하세요. [WASM 스크립트 작성하기](authoring.md#compile-defines)를 참고하세요.

## 2단계에서 검사하는 스크립트 컨텍스트

`CVRScriptContext`는 루트의 `ICleanableContent` 컴포넌트를 보고 VM을 분류합니다.

| 루트 컴포넌트 | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| 로컬 플레이어가 소환한 `CVRSpawnable` | `Prop` | `Self` |
| 다른 플레이어가 소환한 `CVRSpawnable` | `Prop` | `Other` |
| `CVRAvatar`를 포함한 나머지 | `None` | `None` |

`CVRScriptObjectContext`와 관련 열거형은 다음과 같습니다. CCK의 정의는 `WasmScripting.CVRScriptObjectContext`에서 확인할 수 있습니다.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar`는 이제 `CVRScriptObjectContext`의 값에 포함되지 않습니다. 연산 한도는 여전히 오브젝트 컨텍스트에 따라 결정됩니다. [제한](limits.md#compute-budget)을 참고하세요.

:::caution[이 빌드에서 아바타 스크립트를 실행할 때]
아바타 루트의 소유자 컨텍스트는 `None`입니다. `Any`를 포함한 모든 소유자 마스크에서 `None`은 검사를 통과하지 못합니다. 따라서 public-scripting 2026-11-28(빌드 27001621)에서 아바타 스크립트가 `CheckAccess`를 호출하는 바인딩을 사용하면 모두 실패합니다. `Player.GetAllPlayers`와 `Avatar.GetWearer` 등 대부분의 CVR 접근자와 네트워킹 호출은 이 검사를 건너뛰므로 그대로 사용할 수 있습니다. 자동 생성된 Unity 바인딩은 `Transform.position`처럼 값을 읽기만 하는 접근자도 `WasmAccessDeniedException`을 발생시킵니다. CCK 에디터 테스트 모드에서는 항상 `Self` / `Any`를 사용하므로 이 문제는 게임 클라이언트에서 테스트해야 확인할 수 있습니다.
:::

## 대상 오브젝트의 범위

호스트가 오브젝트를 핸들로 감쌀 때 `WasmAccessManager.GetWrappedObjectScope`는 아래에서 처음으로 해당하는 규칙에 따라 범위를 기록합니다.

1. 프리팹 에셋의 일부면 `None`으로 지정합니다. 어떤 범위 검사도 통과하지 못합니다.
2. CVR 내부 오브젝트(`ContentTools.IsInternalObject`)면 `ExternalContent`로 지정합니다.
3. 프롭 VM에서 오브젝트가 프롭 루트의 자식이면 `Self`로 지정합니다.
4. 월드 VM에서 오브젝트가 월드 씬에 있고 `DontDestroyOnLoad`가 적용되지 않았다면 `Self`로 지정합니다.
5. 다른 플레이어, 아바타, 프롭을 비롯한 나머지는 `ExternalContent`로 지정합니다.

스크립트에 전달되는 비헤이비어 핸들의 범위는 항상 `Self`입니다. `GameInternal`은 열거형과 오류 메시지에 나오지만 이 빌드에서 그 값이 할당되는 경우는 없습니다.

스크립트에서 오브젝트의 범위를 확인하려면 `WasmUtils.GetScopeContext(obj)`를, 스크립트 자체의 소유자 컨텍스트를 확인하려면 `WasmUtils.GetOwnerContext()`를 호출하세요.

## CheckAccess

검사는 `WasmScripting.WasmAccessManager`에서 수행합니다.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

먼저 범위를 검사하고 `scopeContextMask & targetScopeContext`가 0이면 예외를 발생시킵니다. 다음으로 소유자를 검사하고 `ownerContextMask & OwnerContext`가 0이면 예외를 발생시킵니다. 범위 검사에 실패하면 `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` 같은 메시지가, 소유자 검사에 실패하면 `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` 같은 메시지가 표시됩니다.

바인딩은 `WasmBindingUtils.CheckAccess`를 통해 이 검사를 호출합니다. 바인딩이 예외를 잡으면 `WasmBindingUtils.RaiseException`으로 게스트에 전달하므로 스크립트에서도 `try`/`catch`로 처리할 수 있습니다. 호스트는 전달한 예외를 모두 오류 로그에 기록합니다.

## 호출별 예제

### Transform.position

`TransformLinks`에서 접근자와 설정자는 서로 다른 범위 마스크를 사용합니다.

```csharp
// Transform_get_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent,
    current.AccessManager.GetScope(selfId), "Transform_get_position_1");

// Transform_set_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self,
    current.AccessManager.GetScope(selfId), "Transform_set_position_1");
```

프리팹 에셋을 제외하면 핸들을 얻을 수 있는 트랜스폼의 위치는 모두 읽을 수 있습니다. 위치를 바꿀 수 있는 트랜스폼은 스크립트가 속한 콘텐츠 내부로 제한됩니다.

### Prop.Destroy

`PropBindings`는 소유자 컨텍스트로 `Self`를 요구하며 대상 범위는 모두 허용합니다. 월드 스크립트(소유자 컨텍스트 `Any`)와 프롭을 소환한 플레이어의 클라이언트에서 실행 중인 프롭 스크립트는 호출할 수 있습니다. 같은 프롭이 다른 클라이언트에서 실행 중이면 호출할 수 없습니다.

### LocalPlayer.Respawn

`LocalPlayerBindings`는 `(Any, Any, Any)`로 검사합니다. 함수가 두 링커에 모두 있으므로 월드와 프롭 스크립트 모두 로컬 플레이어를 재소환할 수 있습니다.

## 일반적인 접근 규칙

아래 표는 자동 생성된 바인딩 대부분에 적용됩니다. 일부 바인딩에는 다른 규칙이 적용될 수 있습니다.

| 호출 유형 | 소유자 | 범위 |
| --- | --- | --- |
| 인스턴스 접근자 | `Any` | `Self` 또는 `ExternalContent` |
| 인스턴스 설정자와 상태를 바꾸는 메서드 | `Any` | `Self` |
| 핸들로 감싼 오브젝트를 받는 파라미터 | `Any` | 대개 대상과 같은 마스크로 검사 |
| 값 타입의 정적 헬퍼(`Vector3`, `Mathf`, `Quaternion`) | 검사 없음 | 게스트 내부에서 실행하므로 검사 없음 |
| CVR 접근자(`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | 대부분 검사 없음 | 대부분 검사 없음 |
| 상태를 바꾸는 CVR 메서드(`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, `Prop.Destroy`는 `Self` | `Any` 또는 대상의 범위 |

보통 값은 자유롭게 읽을 수 있고, 변경은 스크립트가 속한 콘텐츠 안에서만 할 수 있습니다. 호출에 실패하면 증상으로 어느 검사에 막혔는지 알 수 있습니다.

| 증상 | 원인과 해결 방법 |
| --- | --- |
| "requires Self scope" | 스크립트가 속한 콘텐츠 루트 밖의 오브젝트에 접근했습니다. 해당 루트의 자식 오브젝트를 참조하세요. |
| "requires Self owner context" | 콘텐츠를 소유한 클라이언트에서만 호출할 수 있습니다. 먼저 `WasmUtils.GetOwnerContext()`로 확인하세요. |
| 예외가 발생하지 않고 아무 일도 일어나지 않음 | 프롭이나 아바타에서 월드 전용 함수를 호출했습니다. |

## 소스

| 타입 | 역할 |
| --- | --- |
| `CVRScriptContext` | 루트 컴포넌트에서 오브젝트 컨텍스트와 소유자 컨텍스트를 결정합니다. |
| `WasmAccessManager` | 핸들 테이블, `GetWrappedObjectScope`, `CheckAccess`를 관리합니다. |
| `WasmBindingUtils` | `CheckAccess` 래퍼, `RaiseException`, 범위와 소유자의 이름을 제공합니다. |
| `WasmAccessDeniedException` | 접근이 거부될 때 발생하는 예외 타입입니다. |
| `WasmScripting.CVRScriptContext` | CCK 쪽 정의이며, 에디터에서만 사용하는 대체 값 `Self` / `Any`가 포함됩니다. |

## 관련 문서

[월드 권한](world-permissions.md)에서는 위 검사에 더해 사용자가 승인해야 하는 기능을 다룹니다. [WASM 런타임 구조](architecture.md)에서는 링커가 두 종류로 나뉘는 방식을 설명하고, [CVR 호스트 함수](api/cvr-bindings.md)에는 함수별 마스크가 정리되어 있습니다.
