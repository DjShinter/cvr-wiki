---
title: 비주얼 노벨과 스토리보드
description: 대사를 한 글자씩 표시하고 두 선택지로 이야기를 분기하는 간단한 월드용 비주얼 노벨 엔진입니다.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "31eecae3d807"
---

월드에서 비주얼 노벨이나 스토리보드를 구현할 때 쓰는 간단한 분기형 대화 엔진입니다. 이야기는 Inspector에서 편집하는 `DialogNode` 구조체 배열로 구성합니다. 각 노드에는 화자, 대사, 기본으로 이동할 다음 노드, 두 선택지의 문자열과 이동할 노드의 인덱스가 들어갑니다. 스크립트는 대사를 한 글자씩 표시한 뒤 현재 노드에 선택지가 있는지에 따라 다음으로 넘어가는 버튼이나 선택지 두 개가 담긴 패널을 표시합니다. 저장이나 네트워킹 없이 모든 동작을 씬에서 로컬로 처리하므로 플레이어마다 자신의 속도로 이야기를 읽을 수 있습니다. 월드용으로 작성했지만 월드 전용 기능을 사용하지 않으므로 프롭에서도 실행됩니다.

## 씬 설정 [#scene-setup]

월드의 Canvas에는 다음 요소가 필요합니다.

| 요소 | 용도 |
| --- | --- |
| `speakerLabel` (TMP) | 화자 표시 |
| `textLabel` (TMP) | 대사 표시(시간에 따라 조금씩 표시) |
| `continuePanel` | `Advance` 버튼(`onClick` → `OnAdvanceClicked`) |
| `choicePanel` | 레이블이 각각 `choiceALabel`, `choiceBLabel`인 버튼 두 개를 `OnChoiceAClicked`와 `OnChoiceBClicked`에 연결합니다. |

각 버튼의 On Click () 목록에서 호출 대상을 연결합니다. 월드의 게임 오브젝트에 `VisualNovel` 컴포넌트를 추가하고 레이블과 패널을 끌어다 연결한 뒤 `Nodes` 배열에 이야기를 구성합니다. 각 항목에 `speaker`, `text`를 입력하고, 이야기가 순서대로 이어지면 `nextDefault`를, 선택에 따라 분기하면 `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto`를 지정합니다.

## 데이터 구조 [#shape]

```csharp
[Serializable]
public partial struct DialogNode
{
    public string speaker;
    public string text;
    public int    nextDefault;
    public string choiceA;
    public int    choiceAGoto;
    public string choiceB;
    public int    choiceBGoto;
}
```

Unity Inspector에는 다음과 같이 노드를 입력할 수 있습니다.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## 주요 코드 [#code-highlights]

```csharp
void Update()
{
    if (revealed || nodes == null || nodes.Length == 0 || textLabel == null) return;
    string full = nodes[currentIndex].text ?? "";
    float t = Time.time - revealStartTime;
    int chars = Mathf.Clamp(Mathf.FloorToInt(t * charsPerSecond), 0, full.Length);
    textLabel.text = full.Substring(0, chars);
    if (chars >= full.Length) EndReveal();
}
```

`OnAdvanceClicked`는 대사가 나타나는 중이면 즉시 전체 대사를 표시하고, 이미 전부 표시된 상태면 `nextDefault`로 이동합니다. `OnChoiceAClicked`와 `OnChoiceBClicked`는 각 선택지에 지정된 인덱스로 이동합니다. 버튼에서 UnityEvents를 통해 호출하므로 세 메서드는 모두 `public`이며 `[ExternallyVisible]`이 지정되어 있습니다.

CCK는 `DialogNode`의 Inspector 값을 저장하는 코드를 생성하므로 비헤이비어와 마찬가지로 `partial`로 선언합니다. `partial`이 없어도 스크립트는 컴파일되지만 구조체의 저장 코드는 생성되지 않습니다. `Nodes`에 항목이 하나라도 있으면 Inspector 값을 저장하는 과정에서 `InvalidCastException`이 발생해 CCK 빌드가 중단됩니다.

[/assets/examples/world/VisualNovel.cs](/assets/examples/world/VisualNovel.cs)에서 다운로드할 수도 있습니다.

## 팁과 주의 사항 [#tips-and-common-mistakes]

대화 전체를 Inspector에서 하나의 `DialogNode[]`에 담으면 런타임에 데이터를 파싱하거나 노드마다 파일을 읽을 필요가 없습니다. 정적 에셋인 대화 데이터를 런타임에 `FileStorage`에서 불러오려면 플레이어의 권한이 필요하고 노드마다 파일을 읽어야 합니다.

대사를 표시할 때는 `Update`에서 `Time.time`과 저장된 `revealStartTime`의 차이를 사용합니다. 연산 비용이 낮으며 세션 중 시간 오차가 쌓여도 대사 표시 속도에는 문제가 없습니다. 스크립트에서는 `StartCoroutine`을 사용할 수 없으므로 여기서 Unity 코루틴을 쓸 수 없습니다. 대사가 나타나는 동안 `Substring`으로 프레임마다 문자열을 한 번 할당하는 정도는 괜찮지만 그 외의 문자열 할당은 피합니다.

테스트할 때 Inspector에서 시작 노드를 선택하려면 `currentIndex`에 `[SerializeField]`를 지정합니다. 예제에서는 `[WasmSerialized]`가 지정되어 Unity에 표시되지 않으므로 항상 0번 노드에서 이야기가 시작됩니다. 인덱스가 유효하지 않으면 메시지가 표시되지 않고 노드도 바뀌지 않으므로 이동하기 전에 `nextDefault`, `choiceAGoto`, `choiceBGoto`가 `nodes.Length`를 기준으로 배열 범위 안에 있는지 확인합니다.

사용자별로 이야기를 분기할 때는 안정적인 식별 정보가 아닌 `Player.GetUsername()`을 사용하지 않습니다. 사용자별로 진행 상태를 저장하려면 `Player.GetUserId()`를 사용합니다(`AccessUserIdentity` 권한 필요). 이미 사용자별로 분리되는 `FileStorage`만 사용해도 됩니다.

## 동작 테스트 [#test-it]

CCK 빌더의 Build & Test를 사용합니다. 첫 노드의 대사가 한 글자씩 나타납니다. 다음으로 넘어가는 버튼을 한 번 누르면 대사 전체가 표시되고 한 번 더 누르면 다음 노드로 이동합니다. 선택지가 있는 노드에서는 두 선택지 버튼이 나타나며 각각 지정된 노드로 이동합니다. 버튼을 눌러도 아무 동작도 하지 않으면 버튼에 지정된 이동 인덱스가 배열 범위 안에 있는지 확인합니다.

## 검증기 [#validator]

`VisualNovel.cs`의 내용을 [검증기](../../validator.mdx)에 붙여 넣고 컨텍스트를 **World**로 설정합니다. 대화는 전부 로컬에서 진행되므로 스크립트에서는 게임 이벤트를 정의하지 않습니다.

## 추가 실습 [#extending-it]

| 추가 기능 | 구현 방법 |
| --- | --- |
| 대사별 오디오 | `DialogNode`에 `AudioClip` 필드를 추가하고 `ShowNode`에서 재생합니다. |
| 캐릭터 초상화 | `Sprite` 필드를 추가하고 초상화 전용 `UnityEngine.UI.Image`에 표시할 이미지를 바꿉니다. |
| 진행 상태 저장 | [방치형 게임](idle.md)의 저장 방식을 활용해 세션을 다시 시작해도 마지막으로 본 노드를 기억하도록 합니다. |
| 플래그 기반 분기 | `bool[] flags` 상태를 추가하고 `TakeChoice`에 조건에 따라 이동 대상을 정하는 `goto` 로직을 넣습니다. |
| 리치 텍스트 | TMP는 인라인 태그를 지원하므로 노드의 대사에 `<color>` / `<b>`를 넣어 개별 단어에 스타일을 적용합니다. |

## 전체 소스 [#full-source]

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;

public partial class VisualNovel : WasmBehaviour
{
    [Serializable]
    public partial struct DialogNode
    {
        public string speaker;
        public string text;
        public int    nextDefault;
        public string choiceA;
        public int    choiceAGoto;
        public string choiceB;
        public int    choiceBGoto;
    }

    public DialogNode[] nodes;
    public TextMeshProUGUI speakerLabel;
    public TextMeshProUGUI textLabel;
    public TextMeshProUGUI choiceALabel;
    public TextMeshProUGUI choiceBLabel;
    public GameObject choicePanel;
    public GameObject continuePanel;

    public float charsPerSecond = 40f;

    [WasmSerialized] private int currentIndex;
    [WasmSerialized] private float revealStartTime;
    [WasmSerialized] private bool revealed;

    void Start()
    {
        if (nodes == null || nodes.Length == 0) return;
        currentIndex = Mathf.Clamp(currentIndex, 0, nodes.Length - 1);
        ShowNode(currentIndex);
    }

    void Update()
    {
        if (revealed || nodes == null || nodes.Length == 0 || textLabel == null) return;
        string full = nodes[currentIndex].text ?? "";
        float t = Time.time - revealStartTime;
        int chars = Mathf.Clamp(Mathf.FloorToInt(t * charsPerSecond), 0, full.Length);
        textLabel.text = full.Substring(0, chars);
        if (chars >= full.Length) EndReveal();
    }

    [ExternallyVisible]
    public void OnAdvanceClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        if (!revealed)
        {
            if (textLabel != null) textLabel.text = nodes[currentIndex].text;
            EndReveal();
            return;
        }
        int next = nodes[currentIndex].nextDefault;
        if (next < 0 || next >= nodes.Length) return;
        ShowNode(next);
    }

    [ExternallyVisible]
    public void OnChoiceAClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        TakeChoice(nodes[currentIndex].choiceAGoto);
    }

    [ExternallyVisible]
    public void OnChoiceBClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        TakeChoice(nodes[currentIndex].choiceBGoto);
    }

    private void TakeChoice(int goTo)
    {
        if (nodes == null || goTo < 0 || goTo >= nodes.Length) return;
        ShowNode(goTo);
    }

    private void ShowNode(int idx)
    {
        currentIndex = idx;
        revealed = false;
        revealStartTime = Time.time;

        DialogNode n = nodes[idx];
        if (speakerLabel != null) speakerLabel.text = n.speaker ?? "";
        if (textLabel != null) textLabel.text = "";

        bool hasChoices = !string.IsNullOrEmpty(n.choiceA) || !string.IsNullOrEmpty(n.choiceB);
        if (choicePanel != null) choicePanel.SetActive(false);
        if (continuePanel != null) continuePanel.SetActive(!hasChoices);

        if (choiceALabel != null) choiceALabel.text = n.choiceA ?? "";
        if (choiceBLabel != null) choiceBLabel.text = n.choiceB ?? "";
    }

    private void EndReveal()
    {
        revealed = true;
        DialogNode n = nodes[currentIndex];
        bool hasChoices = !string.IsNullOrEmpty(n.choiceA) || !string.IsNullOrEmpty(n.choiceB);
        if (choicePanel != null) choicePanel.SetActive(hasChoices);
        if (continuePanel != null) continuePanel.SetActive(!hasChoices);
    }
}
```

## 관련 문서 [#related]

진행 상태 저장 기능을 추가할 때는 [파일 저장소](../../file-storage.md)를 참고할 수 있으며, 코루틴 대신 사용할 수 있는 이벤트는 [이벤트](../../events.md)에 정리되어 있습니다.
