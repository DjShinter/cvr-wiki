---
title: Unity 이벤트 재연결
description: CCK가 빌드할 때 Unity의 영구 리스너를 재연결해 UI 버튼, 토글, 슬라이더에서 WASM 비헤이비어의 메서드를 호출할 수 있게 하는 방식입니다.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Inspector에서 버튼을 스크립트에 연결하면 Unity의 `UnityEvent`가 그 연결을 영구 호출로 저장합니다. `Button.onClick`, `Slider.onValueChanged`, CCK 트리거 등이 이 방식을 사용합니다. 영구 호출에는 대상 `Object`와 메서드 이름이 직렬화되어 들어갑니다. 빌드할 때는 CCK가 각 `WasmBehaviour`를 교체하면서 이를 대상으로 삼는 영구 호출도 모두 재연결합니다. 호출 대상은 새 `WasmRuntimeBehaviour`로 바뀌고, 메서드는 이름으로 WASM에 호출을 전달하는 정해진 중계 메서드 중 하나로 바뀝니다.

## 재연결 매핑

`WasmBuildProcessor.RewireMap`은 인수 타입별로 사용할 메서드와 필드를 정합니다.

| 원래 인수 타입 (`m_Mode`) | 설정자 메서드 | 트리거 메서드 | 직렬화된 인수 필드 |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

`m_Mode`에는 Unity의 `PersistentListenerMode` 값이 들어갑니다.

| 값 | 이름 | 동작 |
| --- | --- | --- |
| 0 | EventDefined | 이벤트의 제네릭 인수 타입을 사용합니다. 해당 타입에 맞는 설정자와 트리거 쌍으로 바꾸며 인수가 없으면 `TriggerScriptEvent`의 Void 모드 호출로 바꿉니다. |
| 1 | Void | 인수가 없습니다. `TriggerScriptEvent("MethodName")` 호출 하나로 바꿉니다. |
| 2 | Object | `set__InternalEventObjectArg`와 `TriggerScriptEventObject`로 바꿉니다. |
| 3 | Int | `set__InternalEventIntArg`와 `TriggerScriptEventInt`를 사용합니다. |
| 4 | Float | `set__InternalEventFloatArg`와 `TriggerScriptEventFloat`를 사용합니다. |
| 5 | String | `set__InternalEventStringArg`와 `TriggerScriptEventString`을 사용합니다. |
| 6 | Bool | `set__InternalEventBoolArg`와 `TriggerScriptEventBool`을 사용합니다. |

## 인수를 전달하는 두 번의 호출

인수가 있는 모드에서는 빌드 프로세서가 직렬화된 호출 하나를 연속된 두 호출로 바꿉니다.

1. 설정자 `set__InternalEventXxxArg(value)`가 하드코딩한 인수나 이벤트에서 받은 인수를 런타임 비헤이비어에 저장합니다.
2. 트리거 `TriggerScriptEventXxx("MethodName")`가 게스트에 호출을 전달합니다. 게스트는 저장된 인수를 꺼내 메서드를 호출합니다.

설정자 호출의 모드에는 원래 인수 타입에 해당하는 값(2~6)이 들어갑니다. 트리거 호출의 직렬화된 인수에는 메서드 이름이 문자열로 들어가므로 트리거의 모드는 항상 `5`(String)입니다.

## 하드코딩한 인수와 이벤트에서 받는 인수

하드코딩한 인수는 영구 호출 데이터에 함께 저장됩니다. 예를 들어 int 이벤트의 값을 Inspector에서 `42`로 입력하면 `isHardcoded = true`가 되고, 설정자는 저장해 둔 값을 그대로 받습니다.

이벤트에서 받는 인수는 런타임에 이벤트가 호출될 때 정해집니다. 예를 들어 `Slider.onValueChanged(float)`는 슬라이더의 현재 값을 넘깁니다. 이 경우 `isHardcoded = false`가 되며, 빌드할 때 설정자의 인수 필드를 0으로 초기화하고 런타임에 실제 값을 채웁니다.

## `m_TargetAssemblyTypeName`

재연결한 호출에는 호스트의 런타임 비헤이비어 타입을 어셈블리까지 지정한 이름인 `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`가 들어갑니다. Unity는 이 이름을 사용해 원래 MonoScript가 사라진 뒤에도 런타임에 리플렉션으로 메서드를 찾습니다.

## `[ExternallyVisible]`이 필요한 이유

`WasmScripting.ExternallyVisibleAttribute`(`WasmScripting.ExternallyVisibleAttribute`)는 WASM 모듈 외부에서 호출할 수 있는 메서드를 표시하는 특성입니다. 호스트는 `TriggerScriptEvent(methodName)`으로 이 메서드를 호출합니다. Preview.11-WASM부터 호스트가 이름으로 메서드를 호출하는 경로는 이 방식뿐입니다.

UnityEvent의 영구 리스너에 연결하는 메서드는 모두 `public`으로 선언하고 `[ExternallyVisible]`을 붙이세요. Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, 애니메이션 이벤트, CVRInteractable 등이 여기에 해당합니다.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### 특성이 필요한 메서드

UnityEvent의 영구 리스너가 참조하는 메서드에는 리스너에 전달할 인수가 없을 때도(`UnityEngine.UI.Button.onClick`) 이 특성이 필요합니다. 호스트가 이름으로 호출하는 메서드에도 붙이세요. `CVRInteractable`의 메서드 호출, `CVRPointer` 이벤트를 `TriggerScriptEvent`로 전달하는 경우, 애니메이션 이벤트 콜백 등이 해당합니다.

### 특성 없이 호출되는 메서드

Unity 생명 주기 메서드(`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy`, `OnTrigger*` / `OnCollision*` 계열)는 `WasmBuildProcessor.ScanForUnityEvents`가 열거형 이름을 기준으로 찾으므로 이 특성 없이 호출됩니다. 게임 이벤트(`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`)는 `ScanForGameEvents`가 같은 방식으로 찾습니다. `OnInstanceOwnerChange`도 감지되지만 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않습니다. 처리 권한을 가진 플레이어를 정할 때는 [네트워킹](networking.md#authority-patterns)에 나온 방식을 사용하세요.

델리게이트 구독(예: `Networking.OnReceiveMessage += HandleMessage`)도 특성 없이 동작합니다. 호스트가 델리게이트 포인터로 직접 호출하므로 디스패처에서 이름을 조회할 필요가 없습니다. 같은 VM 안에서 비헤이비어끼리 직접 호출하는 경우(`other.RunMethod()`)도 일반 C# 호출로 처리되며 호스트를 거치지 않습니다.

### 특성을 빠뜨리면 나타나는 증상

UnityEvent에 연결한 메서드에 특성을 붙이지 않아도 에디터나 빌드에서 오류가 발생하지 않습니다. 재연결 단계에서 리스너는 그대로 `TriggerScriptEvent("YourMethod")`로 바뀝니다. 다만 CCK 빌드 도구 모음이 생성한 게스트 측 디스패처에 그 이름이 등록되지 않아 런타임에는 아무 일도 일어나지 않습니다. Inspector에는 버튼이 연결된 것으로 보이지만 스크립트 코드는 실행되지 않습니다.

## 지원하는 시그니처

인수가 없거나 하나인 메서드만 재연결할 수 있습니다.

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

Unity의 영구 호출은 인수가 여러 개인 메서드를 대상으로 삼을 수 없습니다. 이런 메서드는 페이로드를 하나로 묶어 받는 핸들러에서 호출하세요.

## 빌드에서 재연결하는 시점

`WasmBuildProcessor.BuildScripts`는 세 단계 중 마지막에 이벤트를 재연결합니다.

1. `WasmBehaviour`를 `WasmRuntimeBehaviour`로 교체하고 교체 전후의 인스턴스 ID 매핑을 기록합니다.
2. `RemapWasmBehaviourReferences(...)`에서 이전 비헤이비어를 가리키는 직렬화된 오브젝트 참조가 새 런타임 비헤이비어를 가리키도록 바꿉니다.
3. `RewireUnityEvents(...)`에서 모든 Component를 재귀적으로 탐색해 `SerializedProperty` 항목 중 타입이 `PersistentCall`인 항목을 찾습니다. 교체된 인스턴스 ID를 대상으로 하는 항목을 찾아 위 표에 따라 호출을 재연결합니다.

## 디버그 로그

빌드 프로세서는 재연결할 때마다 다음과 같은 줄을 로그에 남깁니다.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

영구 호출이 재연결되지 않은 것 같다면 CCK 빌드가 끝난 뒤 Unity Console에서 해당 호출의 로그를 찾아보세요.

## 피해야 할 사용 방식

`UnityEvent.AddListener(lambda)`로 동적으로 추가한 리스너는 C# 런타임에만 존재합니다. WASM 런타임 비헤이비어는 이 방식을 지원하지 않으므로 Inspector에서 영구 호출을 설정하거나 게스트에서 직접 이벤트를 전달하세요. 재연결 매핑이 지원하는 타입은 Unity에서 직렬화할 수 있는 다섯 가지 기본 타입과 `Object`로 한정됩니다. UI에서 인수가 여러 개인 메서드를 호출하는 경우나 직접 정의한 구조체처럼 직렬화할 수 없는 타입을 인수로 받는 경우에는 재연결할 수 없습니다.

## 소스

| 타입 | 역할 |
| --- | --- |
| `WasmBuildProcessor` | `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget`과 각 모드를 설정자와 트리거 쌍에 연결하는 `RewireMap` 딕셔너리를 정의합니다. |
| `WasmRuntimeBehaviour` | 재연결된 호출이 사용하는 `_InternalEventXxxArg` 설정자와 `TriggerScriptEvent` / `TriggerScriptEvent{String,Int,Float,Bool,Object}` 중계 메서드를 정의합니다. |
| `WasmScripting.ExternallyVisibleAttribute` | 게스트 측 디스패처가 찾는 특성입니다. |

## 관련 문서

[이벤트](events.md)에는 빌드 프로세서가 별도의 방식으로 찾는 Unity 이벤트와 게임 이벤트가 나와 있습니다. [런타임 생명 주기](runtime-lifecycle.md)에서는 재연결된 호출을 받는 `scripting_call_trigger_script_event*` 익스포트를, [WASM 스크립트 작성하기](authoring.md)에서는 비헤이비어에 권장하는 메서드 시그니처를 다룹니다.
