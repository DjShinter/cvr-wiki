---
title: "02: 클릭 카운터"
description: Unity의 영구 호출을 재연결해 UI 버튼을 누를 때마다 TextMeshPro 레이블에 표시되는 횟수를 늘립니다.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

이 예제에서는 UI 버튼으로 WASM 스크립트를 호출합니다. `UnityEngine.UI.Button.onClick`의 영구 호출은 `public`으로 선언하고 `[ExternallyVisible]`을 붙인 메서드를 대상으로 삼습니다. 여기서는 `ClickCounter` 비헤이비어의 메서드를 연결합니다. CCK 빌드에서 이 호출을 재연결하면 클릭이 `TriggerScriptEvent("OnClicked")`를 통해 WASM 게스트에 전달됩니다. 클릭 횟수는 `TextMeshProUGUI` 레이블에 표시됩니다.

## 씬 설정(월드 컨텍스트)

월드 좌표계에서 렌더링하는 `Canvas`를 만들고, 그 아래에 `Button`(`UnityEngine.UI.Button`)과 횟수를 표시할 `TextMeshProUGUI`를 추가하세요. 횟수를 초기화할 두 번째 `Button`은 필요할 때 추가하세요.

GameObject에 `ClickCounter` 컴포넌트를 추가하고 `Display` 필드에 횟수를 표시할 텍스트 컴포넌트를 끌어다 놓으세요. 버튼의 **OnClick ()** 목록에서 `ClickCounter` 컴포넌트를 대상으로 지정하고 `OnClicked`를 선택하세요. 초기화 버튼의 목록에서는 `OnResetClicked`를 선택하세요. 콘텐츠(월드) 루트에는 `CCKWasmProjectDescriptor`를 추가하세요.

`UnityEngine.UI.Button`은 Unity 바인딩 목록에 없으므로 스크립트는 버튼을 직접 참조하지 않습니다. 이 연결은 영구 호출만으로 이루어집니다.

## 코드

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    void Start()
    {
        Refresh();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        Refresh();
    }

    [ExternallyVisible]
    public void AddAmount(int amount)
    {
        count += amount;
        Refresh();
    }

    [ExternallyVisible]
    public void SetLabel(string label)
    {
        if (display != null) display.text = $"{label}: {count}";
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Clicks: {count}";
    }
}
```

소스 파일은 `examples/02_ClickCounter.cs`입니다.

## 빌드 시 처리 과정

`PersistentCall`이 `Button.onClick`에 등록되어 있고 `WasmBehaviour`를 대상으로 하면, `m_Target`은 같은 GameObject에 있는 대체 컴포넌트 `WasmRuntimeBehaviour`로 바뀝니다. `m_MethodName`은 `TriggerScriptEvent`로 바뀝니다. 이 방식은 `OnClicked`처럼 반환값이 없는 콜백에 적용되며, 원래 메서드 이름인 `"OnClicked"`는 `m_StringArgument`에 저장됩니다.

런타임에 버튼을 누르면 `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`가 호출되어 메서드 이름을 게스트의 익스포트 `scripting_call_trigger_script_event`로 넘깁니다. 빌드에서 생성된 디스패처는 이 비헤이비어에서 `OnClicked`를 찾아 호출합니다. 디스패처는 `[ExternallyVisible]`을 붙인 메서드만 노출하므로 UnityEvent에 연결할 모든 메서드에 이 특성을 붙이세요.

[Unity 이벤트 재연결](../unity-events-rewiring.md)에서는 전체 처리 과정과 타입이 지정된 인수를 넘길 때 호출을 두 번 사용하는 방법을 설명합니다.

## 타입이 지정된 인수 예제

| 메서드 | 재연결 방식 |
| --- | --- |
| `AddAmount(int)` | Inspector에서 정적 int 인수를 지정해 연결하세요. 빌드 프로세서가 `set__InternalEventIntArg(42)`와 `TriggerScriptEventInt("AddAmount")`를 한 쌍으로 삽입합니다. |
| `SetLabel(string)` | 같은 방식으로 `set__InternalEventStringArg`와 `TriggerScriptEventString`을 사용합니다. |

인수를 전달하려면 메서드가 인수를 하나만 받아야 합니다. 세부 규칙은 [이벤트](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings)에서 확인하세요.

## 권한 모델

Unity 입력은 `Button.onClick`에 전달된 뒤 영구 호출, `WasmRuntimeBehaviour`, 게스트의 익스포트를 거쳐 스크립트 메서드에 도달합니다. `TextMeshProUGUI.text`에 값을 쓰려면 레이블이 스크립트와 같은 콘텐츠(범위 `Self`) 안에 있어야 합니다. 이 예제에서는 레이블이 같은 월드 안에 있으므로 쓸 수 있습니다.

## 더 해보기

`TextMeshProUGUI`를 하나 더 추가하고 마지막 클릭 이후 경과한 시간을 표시해 보세요. `Time.time`의 차이를 `Update`에서 계산하면 됩니다. 슬라이더를 연결해도 됩니다. 부동 소수점 값 하나를 인수로 전달할 수 있으므로, 슬라이더의 `onValueChanged(float)`를 `public`으로 선언하고 `[ExternallyVisible]`을 붙인 `void SetStep(float)`에 연결하세요. 세션이 끝나도 횟수를 보관하려면 [05: 파일 저장소 메모장](05-file-storage-notepad.md)과 함께 사용하세요.

스크립트 메서드가 받을 수 있는 인수 타입은 [이벤트](../events.md)에서 확인할 수 있습니다.
