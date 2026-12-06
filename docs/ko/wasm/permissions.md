---
title: 권한과 접근 제어
description: CVR이 월드와 프롭에 각각 적용하는 링커, 소유자 및 범위 컨텍스트, 바인딩별 접근 검사로 WASM 스크립트의 접근을 제한하는 방식입니다.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

WASM 스크립트의 접근 범위는 두 단계로 정해집니다. 먼저 콘텐츠 유형에 따라 링커가 정해지며, 프롭과 아바타에 쓰는 링커에는 월드 전용 API가 없습니다. 이어서 각 바인딩에서 `WasmAccessManager.CheckAccess`가 스크립트의 소유자 컨텍스트와 대상 오브젝트의 범위를 바인딩 코드에 지정된 마스크와 각각 대조합니다. 둘 중 하나라도 마스크에서 허용하지 않으면 `WasmAccessDeniedException`이 발생합니다.

## 1단계. 콘텐츠 유형별 링커 [#layer-1-the-linker]

CCK 4.0.2 Preview.3부터는 런타임에서 오브젝트 컨텍스트를 검사하지 않습니다. 인스턴스를 생성할 때 월드에는 월드 링커를, 프롭과 아바타에는 프롭 링커를 사용합니다. 두 링커가 나뉘는 방식은 [WASM 런타임 구조](architecture.md#two-linkers-world-and-prop)에 나와 있습니다. `Object.Instantiate`, `FileStorage.WriteFile`, `RenderSettings.fog = ...` 같은 월드 전용 함수는 프롭 링커에 정의되어 있지 않아 로드할 때 해당 임포트를 빈 스텁으로 채웁니다. 따라서 프롭이나 아바타에서 이런 함수를 호출하면 예외 없이 기본값만 반환되므로, 처음 접할 때는 원인을 알아차리기 어렵습니다.

| 콘텐츠 유형 | 링커 | 월드 전용 API 사용 여부 |
| --- | --- | --- |
| 월드 | 월드 링커 | 가능 |
| 프롭 | 프롭 링커 | 불가 |
| 아바타 | 프롭 링커 | 불가 |

컴파일할 때 콘텐츠 유형에 따라 코드를 분기하려면 `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP`, `CVR_SCRIPTING_CONTEXT_AVATAR` 전처리기 기호를 사용합니다. 기호 사용법은 [WASM 스크립트 작성](authoring.md#compile-defines)에 나와 있습니다.

## 2단계. 스크립트 컨텍스트 [#layer-2-the-script-context]

`CVRScriptContext`는 콘텐츠 루트의 `ICleanableContent` 컴포넌트를 기준으로 VM의 오브젝트 컨텍스트와 소유자 컨텍스트를 정합니다.

| 루트 컴포넌트 | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| 로컬 플레이어가 소환한 `CVRSpawnable` | `Prop` | `Self` |
| 다른 플레이어가 소환한 `CVRSpawnable` | `Prop` | `Other` |
| `CVRAvatar` 등 그 밖의 컴포넌트 | `None` | `None` |

아래는 `CVRScriptObjectContext`와 관련 열거형의 정의이며, CCK 쪽에도 `WasmScripting.CVRScriptObjectContext` 등의 대응 정의가 있습니다.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar`는 이제 `CVRScriptObjectContext`에서 빠졌지만, VM에 적용할 연산 한도는 여전히 오브젝트 컨텍스트에 따라 정해집니다. 컨텍스트별 연산 한도는 [제한](limits.md#compute-budget)에 정리되어 있습니다.

:::caution[이 빌드의 아바타 스크립트 접근 제한]
아바타 루트의 소유자 컨텍스트는 `None`으로 정해지는데, `Any`를 비롯한 어떤 소유자 마스크도 `None`을 허용하지 않습니다. 따라서 2026-11-28자 public-scripting 게임 빌드(27001621)에서는 아바타 스크립트가 `CheckAccess`를 호출하는 바인딩을 쓰면 모두 실패합니다. `Player.GetAllPlayers`와 `Avatar.GetWearer`를 비롯한 대부분의 CVR 읽기 접근자와 네트워킹 호출은 이 검사를 건너뛰므로 계속 쓸 수 있습니다. 반면 자동 생성된 Unity 바인딩은 `Transform.position`처럼 값만 읽는 경우에도 `WasmAccessDeniedException`을 발생시킵니다. CCK 에디터 테스트 모드는 항상 `Self` / `Any`를 사용하므로, 이 동작은 게임 클라이언트에서 테스트할 때만 확인할 수 있습니다.
:::

## 대상 오브젝트의 범위 [#scope-of-a-target-object]

호스트가 오브젝트를 핸들로 감쌀 때 `WasmAccessManager.GetWrappedObjectScope`는 다음 규칙을 순서대로 적용해 처음 일치하는 항목의 범위를 기록합니다.

1. 프리팹 에셋에 속하면 `None`으로 기록하며, 이 값은 어떤 범위 검사도 통과하지 못합니다.
2. CVR 내부 오브젝트(`ContentTools.IsInternalObject`)에 해당하면 `ExternalContent`로 기록합니다.
3. 프롭 VM에서는 프롭 루트의 자식 오브젝트를 `Self`로 기록합니다.
4. 월드 VM에서는 `DontDestroyOnLoad`가 적용되지 않고 월드 씬에 속하는 오브젝트를 `Self`로 기록합니다.
5. 다른 플레이어, 아바타, 프롭 등 앞의 규칙에 해당하지 않는 오브젝트는 `ExternalContent`로 기록합니다.

스크립트에 넘기는 비헤이비어 핸들은 항상 `Self` 범위로 감쌉니다. 열거형에 정의된 `GameInternal`은 오류 메시지에도 나오지만, 이 빌드에는 그 값을 할당하는 코드 경로가 없습니다.

스크립트에서 `WasmUtils.GetScopeContext(obj)`를 호출하면 오브젝트의 범위를 알 수 있고, `WasmUtils.GetOwnerContext()`를 호출하면 실행 중인 스크립트의 소유자 컨텍스트를 알 수 있습니다.

## CheckAccess [#checkaccess]

접근 검사를 수행하는 메서드는 `WasmScripting.WasmAccessManager`에 정의되어 있습니다.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

먼저 대상의 범위를 검사해 `scopeContextMask & targetScopeContext`가 0이면 예외를 발생시킵니다. 이 검사를 통과하면 소유자 컨텍스트를 검사하며, `ownerContextMask & OwnerContext`가 0일 때도 예외가 발생합니다. 범위 검사에 실패했을 때는 `Transform_set_position_1 requires Self scope, the target object is ExternalContent.`처럼 대상의 범위가, 소유자 검사에 실패했을 때는 `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`처럼 스크립트의 소유자 컨텍스트가 메시지에 표시됩니다.

바인딩은 `WasmBindingUtils.CheckAccess`를 통해 접근 검사를 호출하며, 검사에서 발생한 예외를 잡아 `WasmBindingUtils.RaiseException`으로 게스트에 전달합니다. 따라서 스크립트에서도 `try`/`catch`로 처리할 수 있으며, 호스트는 게스트에 전달한 예외를 빠짐없이 오류로 기록합니다.

## 바인딩별 예제 [#worked-examples]

### Transform.position [#transformposition]

`TransformLinks`는 읽기 접근자와 설정자에 각각 다른 범위 마스크를 적용합니다.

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

프리팹 에셋을 제외하면 핸들을 얻을 수 있는 트랜스폼의 위치는 모두 읽을 수 있지만, 위치를 바꿀 수 있는 것은 스크립트가 속한 콘텐츠 안의 트랜스폼뿐입니다.

### Prop.Destroy [#propdestroy]

`PropBindings`의 소유자 마스크는 `Self`이며 대상의 범위는 모두 허용합니다. 월드 스크립트(소유자 컨텍스트 `Any`)에서도 호출할 수 있으며, 프롭 스크립트는 같은 프롭이라도 소환한 플레이어의 클라이언트에서 실행될 때만 호출할 수 있습니다.

### LocalPlayer.Respawn [#localplayerrespawn]

`LocalPlayerBindings`가 `(Any, Any, Any)`로 검사하고 두 링커 모두 이 함수를 제공하므로, 월드 스크립트와 프롭 스크립트 모두 로컬 플레이어를 재소환할 수 있습니다.

## 일반적인 접근 규칙 [#rules-of-thumb]

아래 표는 자동 생성된 바인딩 대부분에 적용되는 규칙으로, 바인딩에 따라 세부 조건이 달라질 수 있습니다.

| 호출 유형 | 소유자 컨텍스트 | 대상 범위 |
| --- | --- | --- |
| 인스턴스 읽기 접근자 | `Any` | `Self` 또는 `ExternalContent` |
| 인스턴스 설정자 및 상태 변경 메서드 | `Any` | `Self` |
| 핸들로 감싼 오브젝트를 받는 매개변수 | `Any` | 대개 호출 대상에 적용하는 마스크와 같은 마스크로 검사 |
| 값 타입의 정적 헬퍼(`Vector3`, `Mathf`, `Quaternion`) | 검사 없음 | 게스트 안에서 실행되므로 검사 없음 |
| CVR 읽기 접근자(`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | 대부분 검사 없음 | 대부분 검사 없음 |
| CVR 상태 변경 메서드(`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`이며 `Prop.Destroy`에는 `Self` 적용 | `Any` 또는 호출 대상의 범위 |

대체로 값을 읽는 데는 제한이 없지만, 값을 바꿀 수 있는 범위는 스크립트가 속한 콘텐츠 내부로 한정됩니다. 호출이 실패하면 아래 증상을 바탕으로 어느 단계에서 막혔는지 확인할 수 있습니다.

| 증상 | 원인과 해결 방법 |
| --- | --- |
| "requires Self scope" | 스크립트가 속한 콘텐츠의 루트 밖에 있는 오브젝트에 접근한 경우입니다. 해당 루트의 자식 오브젝트를 참조합니다. |
| "requires Self owner context" | 콘텐츠를 소유한 클라이언트에서만 가능한 호출입니다. 먼저 `WasmUtils.GetOwnerContext()`로 스크립트의 소유자 컨텍스트를 확인합니다. |
| 예외도 없고 아무 동작도 하지 않음 | 프롭이나 아바타에서 월드 전용 함수를 호출한 경우입니다. |

## 소스 [#source]

| 타입 | 역할 |
| --- | --- |
| `CVRScriptContext` | 콘텐츠 루트의 컴포넌트를 기준으로 오브젝트 컨텍스트와 소유자 컨텍스트를 정합니다. |
| `WasmAccessManager` | 핸들 테이블을 관리하고 `GetWrappedObjectScope`와 `CheckAccess`를 구현합니다. |
| `WasmBindingUtils` | `CheckAccess` 래퍼와 `RaiseException`을 제공하며, 범위와 소유자 컨텍스트의 이름을 다룹니다. |
| `WasmAccessDeniedException` | 접근 검사에 실패했을 때 발생하는 예외 타입입니다. |
| `WasmScripting.CVRScriptContext` | CCK 쪽 정의로, 에디터 전용 대체 값인 `Self` / `Any`를 포함합니다. |

## 관련 문서 [#related]

이러한 접근 검사에 더해 사용자 승인이 필요한 기능은 [월드 권한](world-permissions.md)에서 다룹니다. 월드 링커와 프롭 링커의 구분은 [WASM 런타임 구조](architecture.md)에서 설명하며, 함수별 마스크는 [CVR 호스트 함수](api/cvr-bindings.md)에 정리되어 있습니다.
