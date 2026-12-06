---
title: "02: 클릭 카운터"
description: Unity의 영구 호출을 재연결해 UI 버튼을 누를 때마다 클릭 횟수를 늘리고 TextMeshPro 레이블에 표시하는 예제입니다.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

UI 버튼으로 WASM 스크립트의 메서드를 호출하는 예제입니다. `UnityEngine.UI.Button.onClick`에 등록한 영구 호출의 대상은 `public`으로 선언하고 `[ExternallyVisible]`을 붙인 `ClickCounter` 비헤이비어의 메서드입니다. CCK가 빌드에서 이 호출을 재연결하면 버튼을 누를 때 `TriggerScriptEvent("OnClicked")`를 통해 WASM 게스트에 클릭이 전달되고, 클릭 횟수가 `TextMeshProUGUI` 레이블에 표시됩니다.

## 씬 설정 (월드 컨텍스트) [#scene-setup-world-context]

월드 좌표계에 렌더링되는 `Canvas`를 만들고, 자식으로 `Button`(`UnityEngine.UI.Button`)과 클릭 횟수를 표시할 `TextMeshProUGUI`를 추가합니다. 횟수 초기화 기능이 필요하면 두 번째 `Button`도 추가합니다.

게임 오브젝트에 `ClickCounter` 컴포넌트를 추가한 뒤, 클릭 횟수를 표시할 텍스트 컴포넌트를 `Display` 필드로 끌어다 놓습니다. 버튼의 **OnClick ()** 목록에서 `ClickCounter` 컴포넌트를 대상으로 지정한 뒤 `OnClicked`를 선택하며, 초기화 버튼의 목록에서는 `OnResetClicked`를 선택합니다. 콘텐츠 루트인 월드 루트에는 `CCKWasmProjectDescriptor`를 추가합니다.

Unity 바인딩 목록에는 `UnityEngine.UI.Button`이 없으므로 스크립트에서 버튼을 참조하지 않으며, 버튼과 메서드의 연결은 모두 영구 호출로 설정합니다.

## 코드 [#code]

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

소스는 `examples/02_ClickCounter.cs` 파일에 있습니다.

## 빌드 시 영구 호출 재연결 [#what-happens-at-build-time]

빌드 프로세서는 `PersistentCall`이 `Button.onClick`에 등록되어 있고 `WasmBehaviour`를 대상으로 할 때마다, 호출 대상인 `m_Target`을 같은 게임 오브젝트에 있는 대체 컴포넌트 `WasmRuntimeBehaviour`로 바꿉니다. 메서드 이름을 담는 `m_MethodName`에 `TriggerScriptEvent`를 지정하는 방식은 `OnClicked`처럼 반환값이 없는 콜백에 적용되며, 원래 메서드 이름인 `"OnClicked"`는 `m_StringArgument`에 저장됩니다.

실행 중에 버튼을 누르면 `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`가 메서드 이름을 게스트 익스포트 `scripting_call_trigger_script_event`로 넘기고, 생성된 디스패처가 해당 비헤이비어의 `OnClicked`를 찾아 호출합니다. 디스패처에서 호출할 수 있는 메서드는 `[ExternallyVisible]`을 붙인 것뿐이므로 UnityEvent에 연결하는 메서드마다 이 특성을 붙입니다.

재연결의 전체 과정과 타입이 있는 인수를 넘길 때 사용하는 두 호출의 조합은 [Unity 이벤트 재연결](../unity-events-rewiring.md)에 나와 있습니다.

## 타입별 인수 연결 예제 [#typed-argument-examples]

| 메서드 | 재연결 방식 |
| --- | --- |
| `AddAmount(int)` | Inspector에서 고정된 int 값을 인수로 지정하면 빌드 프로세서가 `set__InternalEventIntArg(42)`와 `TriggerScriptEventInt("AddAmount")` 호출을 한 쌍으로 삽입합니다. |
| `SetLabel(string)` | 같은 방식으로 `set__InternalEventStringArg`와 `TriggerScriptEventString`을 짝지어 사용합니다. |

인수를 넘기는 호출에서는 매개변수가 하나인 메서드만 재연결할 수 있습니다. 자세한 규칙은 [이벤트](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings)에 나와 있습니다.

## 권한 모델 [#permission-model]

Unity에서 버튼 입력을 받으면 `Button.onClick`에 등록된 영구 호출이 `WasmRuntimeBehaviour`와 게스트 익스포트를 거쳐 스크립트 메서드까지 이어집니다. `TextMeshProUGUI.text`에 쓰려면 레이블이 스크립트와 같은 콘텐츠(범위 `Self`)에 속해야 하며, 이 예제에서는 둘이 같은 월드에 있으므로 해당 조건을 충족합니다.

## 추가 실습 [#things-to-try]

`TextMeshProUGUI`를 하나 더 추가해 마지막 클릭 이후의 경과 시간을 표시할 수 있습니다. `Time.time` 값의 차이를 `Update`에서 계산하면 됩니다. 부동 소수점 인수 하나를 받는 호출도 재연결할 수 있으므로 슬라이더의 `onValueChanged(float)`를 `public`으로 선언하고 `[ExternallyVisible]`을 붙인 `void SetStep(float)`에 연결할 수 있습니다. 여러 세션에 걸쳐 클릭 횟수를 유지하려면 [05: 파일 저장소 메모장](05-file-storage-notepad.md)의 저장 방식을 함께 적용합니다.

스크립트 메서드에 전달할 수 있는 인수의 타입은 [이벤트](../events.md)에 정리되어 있습니다.
