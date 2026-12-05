---
title: 비주얼 노벨 / 스토리보드
description: 대사를 한 글자씩 표시하고 두 선택지에 따라 이야기가 갈라지는 월드용 비주얼 노벨 엔진입니다.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

월드에서 비주얼 노벨이나 스토리보드를 만들 때 쓸 수 있는 간단한 분기형 대화 엔진입니다. 이야기는 Inspector에서 편집하는 `DialogNode` 구조체 배열로 구성됩니다. 각 노드에는 화자, 대사, 기본으로 이어질 다음 노드, 그리고 선택지 두 개의 문구와 각 선택지가 가리키는 노드 인덱스가 들어갑니다. 스크립트는 대사를 한 글자씩 보여 준 뒤, 현재 노드에 선택지가 있으면 선택 버튼 두 개가 있는 패널을, 없으면 계속 버튼을 표시합니다. 모든 처리는 씬에서 로컬로 이루어지며 저장 기능이나 네트워킹은 사용하지 않습니다.

## 씬 설정

월드 Canvas에 다음 요소를 배치하세요.

| 요소 | 용도 |
| --- | --- |
| `speakerLabel` (TMP) | 현재 말하는 화자를 표시합니다. |
| `textLabel` (TMP) | 대사를 한 글자씩 표시합니다. |
| `continuePanel` | `Advance` 버튼을 담습니다(`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | 레이블이 `choiceALabel`, `choiceBLabel`인 버튼 두 개를 담습니다. 버튼은 각각 `OnChoiceAClicked`와 `OnChoiceBClicked`에 연결합니다. |

월드 루트에 `VisualNovel` 컴포넌트를 추가하고 `nodes[]` 배열에 이야기를 구성하세요. 각 항목에 `speaker`와 `text`를 채우세요. 이야기가 한 갈래로 이어지면 `nextDefault`를, 갈라지면 `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto`를 지정하세요.

## 데이터 구조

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

Unity Inspector에서 노드를 채울 때는 다음 예시를 참고하세요.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## 주요 코드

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

`OnAdvanceClicked`는 대사가 아직 표시되는 중이면 나머지 글자를 즉시 보여 주고, 이미 전부 표시됐다면 `nextDefault`로 넘어갑니다. `OnChoiceAClicked`와 `OnChoiceBClicked`는 각 선택지에 지정된 인덱스로 이동합니다. 버튼이 UnityEvents를 통해 호출하므로 세 메서드는 모두 `public`이며 `[ExternallyVisible]`이 붙어 있습니다.

`DialogNode`에는 문자열이 들어 있으므로 CCK 소스 생성기가 이 타입의 직렬화 코드를 만듭니다. 생성된 코드를 같은 타입에 합칠 수 있도록 `partial`로 선언하세요.

소스 파일은 `examples/world/VisualNovel.cs`입니다.

## 팁과 자주 하는 실수

대화 전체를 Inspector에서 하나의 `DialogNode[]`에 담으세요. 이렇게 하면 런타임에 파싱하거나 노드마다 파일을 읽을 필요가 없습니다. 대화는 정적인 에셋이므로 런타임에 `FileStorage`에서 불러오면 사용자에게 권한을 받아야 하고 읽을 때마다 호스트를 호출하게 됩니다.

대사 표시에는 `Time.time`을 사용합니다. `Update`에서 이 값과 저장해 둔 `revealStartTime`의 차이를 구합니다. 계산 비용이 낮고, 세션 중 시간 오차가 누적되어도 대사가 표시되는 속도에는 큰 문제가 없습니다. `StartCoroutine`은 바인딩 목록에 없으므로 여기서 Unity 코루틴을 쓸 수 없습니다. 대사를 표시하는 동안 `Substring`이 프레임마다 문자열을 한 번 할당하는 정도는 괜찮습니다. 여기에 문자열 할당을 더하지 마세요.

`currentIndex`에 `[WasmSerialized]`를 붙이면 테스트할 때 시작 노드를 Inspector에서 정할 수 있습니다. 유효하지 않은 인덱스는 오류 메시지 없이 무시되므로 이동 전에 `nextDefault`, `choiceAGoto`, `choiceBGoto`를 `nodes.Length`와 비교해 범위를 확인하세요.

사용자별로 분기를 다르게 처리할 때는 `Player.GetUsername()`을 쓰지 마세요. 사용자 이름은 바뀔 수 있습니다. 사용자별 진행 상태를 저장하려면 `Player.GetUserId()`로 사용자를 구분하세요(`AccessUserIdentity` 권한 필요). 사용자별로 이미 분리된 `FileStorage`를 그대로 써도 됩니다.

## 검증기

`VisualNovel.cs`를 [검증기](../../validator.mdx)에 붙여 넣고 **World** 컨텍스트를 선택하세요. 대화는 전부 로컬에서 처리되므로 스크립트는 게임 이벤트를 정의하지 않습니다.

## 더 해보기

| 추가 기능 | 구현 방법 |
| --- | --- |
| 대사별 오디오 | `DialogNode`에 `AudioClip` 필드를 추가하고 `ShowNode`에서 재생하세요. |
| 인물 초상 | `Sprite` 필드를 추가하고 초상 표시 전용 `UnityEngine.UI.Image`에 넣어 교체하세요. |
| 진행 상태 저장 | [방치형 게임](idle.md)의 저장 방식을 응용해 세션이 바뀌어도 마지막으로 본 노드를 기억하게 하세요. |
| 플래그에 따른 분기 | `bool[] flags`로 상태를 관리하고 `TakeChoice`에 플래그에 따라 이동할 노드를 고르는 `goto` 로직을 추가하세요. |
| 리치 텍스트 | TMP는 인라인 태그를 지원합니다. 노드의 대사에 `<color>` / `<b>`를 넣어 원하는 단어에 스타일을 적용하세요. |

## 전체 소스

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

## 관련 문서

진행 상태 저장을 추가하려면 [파일 저장소](../../file-storage.md)를 참고하세요. 코루틴 대신 사용할 수 있는 이벤트는 [이벤트](../../events.md)에서 확인할 수 있습니다.
