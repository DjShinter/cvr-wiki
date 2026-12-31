---
title: "02: 클릭 카운터"
description: "UI 버튼의 On Click 목록에 스크립트를 연결해 누를 때마다 TextMeshPro 레이블의 카운터를 늘리는 예제입니다."
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "c3506eb6581b"
---

월드 좌표계에 버튼을 만들고 클릭 횟수를 TextMeshPro 레이블에 표시하는 예제입니다. UI 버튼이나 다른 UnityEvent에서 스크립트의 메서드를 호출하는 방법을 보여 줍니다. 버튼의 On Click 목록에서 `public`으로 선언하고 `[ExternallyVisible]`을 붙인 메서드를 선택합니다. 월드용 예제지만 프롭에서도 동작합니다.

## 씬 설정 [#scene-setup]

1. 월드에 World Space 렌더링으로 설정한 `Canvas`를 만듭니다.
2. 자식으로 `Button`(`UnityEngine.UI.Button`)과 `TextMeshProUGUI` 레이블을 추가합니다. 필요하면 횟수를 초기화할 두 번째 `Button`도 추가합니다.
3. 게임 오브젝트를 만들고 `ClickCounter` 컴포넌트를 추가한 뒤 레이블을 `Display`에 끌어다 놓습니다.
4. 버튼의 On Click () 목록에 항목을 추가하고 `ClickCounter`가 붙은 게임 오브젝트를 끌어다 놓은 뒤 `ClickCounter > OnClicked`를 선택합니다. 초기화 버튼도 같은 방법으로 `OnResetClicked`를 연결합니다.

스크립트가 버튼을 직접 참조하는 일은 없습니다. 스크립트에서는 `UnityEngine.UI.Button`을 사용할 수 없어 코드에서 리스너를 추가할 수 없으므로 Inspector에서 연결을 설정합니다.

## 코드 [#code]

이 스크립트는 월드와 프롭에서 실행됩니다.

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

[/assets/examples/02_ClickCounter.cs](/assets/examples/02_ClickCounter.cs) 파일로도 다운로드할 수 있습니다.

## 클릭에서 메서드 호출까지의 과정 [#how-the-click-reaches-your-method]

빌드할 때 CCK는 스크립트를 가리키는 UnityEvent 항목을 모두 변경해 게임에서 메서드를 이름으로 호출할 수 있도록 합니다. 처리된 항목마다 Unity 콘솔에 `[RewireUnityEvents]` 로그가 한 줄씩 표시됩니다. 게임에서 버튼을 클릭하면 다른 이벤트와 마찬가지로 연결된 메서드가 실행됩니다.

이 호출이 동작하려면 두 가지 조건이 있습니다. 메서드가 `public`이어야 Unity의 드롭다운 목록에 나타납니다. 또한 `[ExternallyVisible]`을 붙여야 합니다. CCK는 이 특성이 붙은 메서드만 이벤트에서 호출할 수 있도록 처리하므로, 특성이 없는 메서드를 연결한 버튼을 클릭해도 아무 동작도 하지 않습니다.

| 메서드 | 연결 방법 |
| --- | --- |
| `OnClicked()`, `OnResetClicked()` | 인수 없음. On Click () 목록에서 메서드를 선택합니다. |
| `AddAmount(int)` | 선택한 뒤 항목에 `5`와 같은 수를 직접 입력합니다(정적 인수). |
| `SetLabel(string)` | 같은 방법으로 정적 문자열 인수를 지정합니다. |

메서드는 인수를 받지 않거나 `int`, `float`, `string`, `bool`, `UnityEngine.Object` 타입의 인수를 하나 받을 수 있습니다. 항목에 입력한 정적 값 외에도 이벤트 자체에서 인수를 전달할 수 있습니다. 예를 들어 `float` 값은 `Slider`의 On Value Changed에서, `string` 값은 입력 필드에서 받을 수 있습니다. 전체 규칙은 [이벤트](../events.md#calling-your-methods-from-unity-events)에 정리되어 있습니다.

## 동작 범위 [#where-it-works]

월드에서는 레이블이 월드 씬에 속하므로 스크립트가 값을 쓸 수 있습니다. 프롭에서도 레이블이 해당 프롭 내부에 있으면 같은 방식으로 동작합니다. 다른 콘텐츠에 속한 레이블의 `text`에 값을 쓰면 대상이 스크립트가 속한 콘텐츠에 없다는 예외가 발생합니다. 현재 게임 빌드에서는 아바타의 레이블에 값을 써도 예외가 발생합니다([아바타 컨텍스트 예제](avatar/index.md)).

클릭 횟수는 클라이언트별로 관리됩니다. 각 플레이어에게 별도의 값이 있어 다른 플레이어에게는 클릭 결과가 보이지 않습니다. 횟수를 공유하려면 [06: 네트워크 카운터](06-networked-counter.md)의 방식을 사용합니다.

## 동작 테스트 [#test-it]

CCK 빌더에서 Build & Test를 실행합니다. 게임에서 레이저나 마우스로 버튼을 클릭해 레이블의 횟수가 증가하는지 확인한 뒤 초기화 버튼을 누릅니다. 클릭해도 아무 동작도 하지 않으면 On Click () 항목이 여전히 `ClickCounter`를 가리키는지, 메서드에 `[ExternallyVisible]`이 붙었는지 확인하고 게임 로그([게임 로그](/logs/))에서 예외를 찾아봅니다.

## 추가 실습 [#things-to-try]

`TextMeshProUGUI`를 하나 더 추가하고 마지막 클릭 이후의 경과 시간을 표시합니다. `Time.time`을 사용해 `Update`에서 시간을 계산합니다. `Slider`의 On Value Changed (Single)를 새로 만든 `public`, `[ExternallyVisible]` `void SetStep(float)`에 연결하고 동적 항목을 선택하면 슬라이더 값이 전달됩니다. 세션 사이에 클릭 횟수를 유지하려면 [05: 파일 저장소 메모장](05-file-storage-notepad.md)의 방식을 함께 적용합니다.

빌드 단계의 자세한 동작은 [Unity 이벤트 재연결](../unity-events-rewiring.md)에서 설명합니다.
