---
title: Unity 이벤트 재연결
description: UI 버튼, 토글, 슬라이더에서 WASM 비헤이비어의 메서드를 호출할 수 있도록 CCK가 빌드 중 Unity의 영구 리스너를 재연결하는 과정을 설명합니다.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Inspector에서 버튼을 스크립트에 연결하면 Unity의 `UnityEvent`는 그 연결을 영구 호출로 저장합니다. `Button.onClick`과 `Slider.onValueChanged`, CCK 트리거 등에 쓰이는 영구 호출은 대상 `Object`와 메서드 이름을 담은 직렬화 데이터입니다. 빌드 중에는 각 `WasmBehaviour`가 교체되므로 CCK가 이를 가리키는 영구 호출도 모두 재연결합니다. 호출 대상은 새 `WasmRuntimeBehaviour`로 바꾸고, 메서드는 이름을 받아 WASM 쪽으로 호출을 넘기는 정해진 중계 메서드 중 하나로 바꿉니다.

## 인수 타입별 재연결 규칙 [#the-rewrite-map]

빌드 프로세서는 `WasmBuildProcessor.RewireMap`을 기준으로 인수 타입에 맞는 설정자, 트리거, 직렬화 필드를 찾습니다.

| 원래 인수 타입 (`m_Mode`) | 설정자 메서드 | 트리거 메서드 | 직렬화된 인수 필드 |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

`m_Mode`에 들어가는 값은 Unity의 `PersistentListenerMode`로 정해집니다.

| 값 | 이름 | 동작 |
| --- | --- | --- |
| 0 | EventDefined | 이벤트의 제네릭 인수 타입에 맞춰 설정자와 트리거를 고릅니다. 인수가 없으면 Void 모드의 `TriggerScriptEvent`를 한 번 호출하도록 바꿉니다. |
| 1 | Void | 전달할 인수가 없으므로 `TriggerScriptEvent("MethodName")`을 한 번만 호출합니다. |
| 2 | Object | `set__InternalEventObjectArg`로 값을 저장한 뒤 `TriggerScriptEventObject`를 호출합니다. |
| 3 | Int | `set__InternalEventIntArg`로 값을 저장한 뒤 `TriggerScriptEventInt`를 호출합니다. |
| 4 | Float | `set__InternalEventFloatArg`로 값을 저장한 뒤 `TriggerScriptEventFloat`를 호출합니다. |
| 5 | String | `set__InternalEventStringArg`로 값을 저장한 뒤 `TriggerScriptEventString`을 호출합니다. |
| 6 | Bool | `set__InternalEventBoolArg`로 값을 저장한 뒤 `TriggerScriptEventBool`을 호출합니다. |

## 인수를 전달하는 두 번의 호출 [#the-two-call-pattern]

인수를 전달하는 모드에서는 빌드 프로세서가 직렬화된 호출 하나를 아래 순서로 실행할 두 호출로 나눕니다.

1. 설정자 `set__InternalEventXxxArg(value)`를 호출해 하드코딩한 인수나 이벤트에서 받은 인수를 런타임 비헤이비어에 저장합니다.
2. 트리거 `TriggerScriptEventXxx("MethodName")`로 호출을 게스트에 넘깁니다. 게스트는 앞서 저장한 인수를 꺼내 해당 메서드를 호출합니다.

설정자 호출에는 원래 인수 타입에 해당하는 모드(2부터 6까지)가 들어갑니다. 트리거에 직렬화하는 인수는 메서드 이름 문자열이므로 트리거 호출의 모드는 항상 `5`(String)입니다.

## 하드코딩한 인수와 이벤트에서 받는 인수 [#hardcoded-vs-event-defined-arguments]

하드코딩한 인수는 영구 호출을 직렬화할 때 함께 저장합니다. 예를 들어 정수 인수를 받는 이벤트에서 Inspector에 `42`를 입력하면 `isHardcoded = true`가 되어 설정자에 입력한 값이 그대로 전달됩니다.

`Slider.onValueChanged(float)`가 슬라이더의 현재 값을 넘기는 것처럼, 이벤트에서 받는 인수는 런타임에 이벤트가 호출될 때 정해집니다. 이 경우 `isHardcoded = false`이며, 빌드 중에는 설정자의 인수 필드를 0으로 두고 런타임에 실제 값으로 채웁니다.

## `m_TargetAssemblyTypeName` [#m_targetassemblytypename]

재연결한 모든 호출에서 이 필드에는 호스트의 런타임 비헤이비어 타입을 어셈블리까지 명시한 `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`가 들어갑니다. 원래 MonoScript가 없어도 Unity는 이 이름을 바탕으로 런타임에 리플렉션을 써서 메서드를 찾을 수 있습니다.

## `[ExternallyVisible]` 특성 요구 사항 [#externallyvisible-is-required]

`WasmScripting.ExternallyVisibleAttribute`는 WASM 모듈 외부에서 호출할 수 있는 메서드를 표시합니다. Preview.11-WASM부터 호스트가 이름으로 호출할 수 있는 메서드는 `WasmScripting.ExternallyVisibleAttribute`가 붙은 메서드뿐이며, 호출에는 `TriggerScriptEvent(methodName)`을 사용합니다.

따라서 Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, 애니메이션 이벤트, CVRInteractable 등 UnityEvent의 영구 리스너에 연결할 메서드는 모두 `public`으로 선언하고 `[ExternallyVisible]`을 붙여야 합니다.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### 특성이 필요한 메서드 [#what-needs-the-attribute]

UnityEvent의 영구 리스너가 참조하는 메서드에는 `UnityEngine.UI.Button.onClick`처럼 인수를 전달하지 않는 경우에도 이 특성이 필요합니다. 호스트가 이름으로 호출하는 메서드도 마찬가지입니다. `CVRInteractable`이 호출하는 메서드, `CVRPointer` 이벤트를 `TriggerScriptEvent`로 전달할 때 호출되는 메서드, 애니메이션 이벤트 콜백 등이 여기에 해당합니다.

### 특성이 필요 없는 메서드 [#what-doesnt]

Unity 생명 주기 메서드(`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy`, `OnTrigger*` / `OnCollision*` 계열)는 `WasmBuildProcessor.ScanForUnityEvents`가 열거형 이름을 기준으로 찾으므로 이 특성이 필요하지 않습니다. 게임 이벤트(`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`)도 `ScanForGameEvents`가 같은 방식으로 찾습니다. `OnInstanceOwnerChange` 역시 감지되지만, 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않습니다. 따라서 인스턴스 소유자를 기준으로 처리 권한을 정하지 말고 [네트워킹](networking.md#authority-patterns)에 나오는 방식을 사용합니다.

`Networking.OnReceiveMessage += HandleMessage`처럼 델리게이트를 구독할 때는 호스트가 디스패처에서 이름을 찾지 않고 델리게이트 포인터로 호출하므로 특성이 필요 없습니다. 같은 VM 안에서 한 비헤이비어가 다른 비헤이비어를 직접 호출하는 경우(`other.RunMethod()`)도 호스트를 거치지 않는 일반 C# 호출이므로 특성이 필요 없습니다.

### Inspector에서 연결한 버튼을 눌러도 메서드가 호출되지 않습니까? [#failure-mode]

UnityEvent에 연결한 메서드에 특성이 빠져도 에디터나 빌드에서 오류가 나지 않으며, 재연결 과정에서도 리스너는 `TriggerScriptEvent("YourMethod")`로 바뀝니다. 그러나 CCK 빌드 도구 모음이 생성하는 게스트 측 디스패처에는 이 메서드 이름이 등록되지 않으므로 런타임에 호출해도 아무 동작도 하지 않습니다. Inspector에서 버튼이 연결된 것으로 보여도 연결한 코드는 실행되지 않습니다.

## 지원 시그니처 [#supported-signatures]

재연결할 수 있는 메서드는 인수를 최대 하나만 받습니다.

```csharp
public partial class Panel : WasmBehaviour
{
    public void OnButtonClicked()             { }   // Void mode
    public void OnSliderChanged(float v)      { }   // Float mode
    public void OnNameEntered(string name)    { }   // String mode
    public void OnToggled(bool on)            { }   // Bool mode
    public void OnCountSet(int n)             { }   // Int mode
    public void OnObjectPicked(UnityEngine.Object o) { }  // Object mode
}
```

Unity의 영구 호출에는 인수가 여러 개인 메서드를 연결할 수 없으므로, 넘길 데이터를 인수 하나로 묶어 받는 핸들러를 연결한 뒤 그 안에서 해당 메서드를 호출합니다.

## 빌드 중 재연결 순서 [#integration-in-the-build-flow]

`WasmBuildProcessor.BuildScripts`에서는 다음 세 단계 가운데 마지막에 이벤트를 재연결합니다.

1. `WasmBehaviour`를 `WasmRuntimeBehaviour`로 교체한 뒤 이전 인스턴스 ID와 새 인스턴스 ID의 대응 관계를 기록합니다.
2. `RemapWasmBehaviourReferences(...)`에서 이전 비헤이비어를 가리키는 직렬화된 오브젝트 참조를 새 런타임 비헤이비어로 재지정합니다.
3. `RewireUnityEvents(...)`에서 모든 컴포넌트를 재귀적으로 탐색해 `SerializedProperty` 항목 가운데 `PersistentCall` 타입을 찾은 뒤, 교체 전 인스턴스 ID를 가리키는 호출을 위 표의 규칙에 따라 재연결합니다.

## 디버그 로그 [#debug-logging]

빌드 프로세서는 호출을 재연결할 때마다 다음 형식으로 로그를 남깁니다.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

영구 호출이 재연결되었는지 확인하려면 CCK 빌드가 끝난 뒤 Unity의 Console에서 해당 호출의 로그를 찾습니다.

## 재연결에서 지원하지 않는 호출 [#what-to-avoid]

`UnityEvent.AddListener(lambda)`로 동적으로 추가한 리스너는 C# 런타임에만 존재하며 영구 호출로 저장되지 않습니다. WASM 런타임 비헤이비어에는 이에 해당하는 기능이 없으므로 Inspector에서 영구 호출을 설정하거나 게스트에서 직접 이벤트를 전달하도록 구현합니다. 재연결 규칙은 Unity에서 직렬화할 수 있는 기본 타입 다섯 가지와 `Object`만 다루므로, UI에서 인수가 여러 개인 메서드를 호출하거나 사용자 정의 구조체처럼 직렬화할 수 없는 타입을 넘기는 호출은 재연결할 수 없습니다.

## 소스 [#source]

| 타입 | 역할 |
| --- | --- |
| `WasmBuildProcessor` | `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget`에서 호출을 재연결하고, `RewireMap` 딕셔너리에 모드별 설정자와 트리거 쌍을 정의합니다. |
| `WasmRuntimeBehaviour` | 재연결 후 호출할 `_InternalEventXxxArg` 설정자와 `TriggerScriptEvent` / `TriggerScriptEvent{String,Int,Float,Bool,Object}` 중계 메서드를 제공합니다. |
| `WasmScripting.ExternallyVisibleAttribute` | 게스트 측 디스패처가 메서드를 찾을 때 확인하는 특성입니다. |

## 관련 문서 [#related]

[이벤트](events.md)에는 빌드 프로세서가 재연결과는 별개로 검색하는 Unity 이벤트와 게임 이벤트가 정리되어 있습니다. 재연결한 호출을 받는 `scripting_call_trigger_script_event*` 익스포트는 [런타임 생명 주기](runtime-lifecycle.md)에서, 비헤이비어의 권장 메서드 시그니처는 [WASM 스크립트 작성](authoring.md)에서 확인할 수 있습니다.
