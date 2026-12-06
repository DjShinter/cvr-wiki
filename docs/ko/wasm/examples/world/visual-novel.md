---
title: 비주얼 노벨과 스토리보드
description: 대사를 한 글자씩 표시하고, 선택지 두 개로 이야기를 분기할 수 있는 월드용 비주얼 노벨 엔진입니다.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

월드에서 비주얼 노벨이나 스토리보드를 만드는 데 쓰는 간단한 분기형 대화 엔진입니다. 이야기는 Inspector에서 `DialogNode` 구조체 배열로 편집합니다. 각 노드에는 화자와 대사, 기본으로 이어지는 노드, 두 선택지의 문구와 각 선택지가 가리키는 노드 인덱스를 설정할 수 있습니다. 스크립트는 대사를 한 글자씩 표시한 뒤 현재 노드에 선택지가 있으면 두 선택지를 담은 패널을 띄우고, 없으면 다음 대사로 넘어가는 버튼을 표시합니다. 대화는 모두 씬에서 로컬로 처리하며 저장 기능이나 네트워킹은 사용하지 않습니다.

## 씬 설정 [#scene-setup]

월드에 배치할 Canvas에는 다음 요소가 필요합니다.

| 요소 | 용도 |
| --- | --- |
| `speakerLabel` (TMP) | 화자 표시 |
| `textLabel` (TMP) | 대사를 한 글자씩 표시 |
| `continuePanel` | `Advance` 버튼을 배치합니다(`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | `choiceALabel`, `choiceBLabel`을 레이블로 쓰는 버튼 두 개를 배치하고 각각 `OnChoiceAClicked`와 `OnChoiceBClicked`에 연결합니다. |

월드 루트에 `VisualNovel` 컴포넌트를 배치하고 `nodes[]` 배열에 이야기를 구성합니다. 각 노드에 `speaker`와 `text`를 입력한 뒤, 다음 노드가 정해져 있으면 `nextDefault`를, 선택에 따라 갈라지면 `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto`를 지정합니다.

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

다음은 Unity Inspector에 입력할 수 있는 노드 예시입니다.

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

`OnAdvanceClicked`는 대사가 한 글자씩 나타나는 중에 호출하면 나머지를 즉시 표시하고, 대사가 전부 표시된 상태에서 호출하면 `nextDefault`로 이동합니다. `OnChoiceAClicked`와 `OnChoiceBClicked`는 선택한 항목에 지정된 인덱스의 노드로 이동합니다. 버튼에서 UnityEvents를 통해 호출할 수 있도록 세 메서드를 모두 `public`으로 선언하고 `[ExternallyVisible]`을 지정합니다.

`DialogNode`에는 문자열이 들어 있으므로 CCK 소스 생성기가 이 구조체를 직렬화하는 코드를 생성합니다. 생성된 코드가 같은 구조체에 포함되도록 `partial`로 선언합니다.

예제의 소스는 `examples/world/VisualNovel.cs`에 있습니다.

## 팁과 자령과 주의 사항 [#tips-and-common-mistakes]

대화 전체를 Inspector에서 하나의 `DialogNode[]`에 담으면 런타임에 데이터를 파싱하거나 노드마다 파일을 읽을 필요가 없습니다. 대화는 정적 에셋이지만 런타임에 `FileStorage`에서 불러오는 방식을 쓰면 사용자 권한이 필요하고 파일을 읽을 때마다 호스트를 호출해야 합니다.

대사를 표시할 때는 `Time.time`을 기준으로, `Update`에서 미리 저장한 `revealStartTime`과의 차이를 계산합니다. 이 계산에는 비용이 거의 들지 않으며, 한 세션 동안 시간 오차가 쌓여도 대사가 나타나는 속도에는 지장이 없습니다. `StartCoroutine`은 바인딩 목록에 없으므로 이 스크립트에서는 Unity 코루틴을 사용할 수 없습니다. 대사가 나타나는 동안 `Substring`으로 프레임마다 문자열을 한 번 할당하는 정도는 문제가 없지만, 그 밖의 문자열 할당은 피합니다.

`currentIndex`에 `[WasmSerialized]`를 지정하면 테스트할 때 Inspector에서 시작 노드를 정할 수 있습니다. 인덱스가 유효하지 않으면 아무 메시지도 표시되지 않고 노드도 바뀌지 않으므로, 이동 전에 `nextDefault`, `choiceAGoto`, `choiceBGoto`를 `nodes.Length`와 비교해 범위 안에 있는지 확인합니다.

사용자마다 다른 분기로 보내는 경우, 사용자 이름은 바뀔 수 있으므로 `Player.GetUsername()`을 식별에 사용하지 않습니다. 진행 상태를 사용자별로 저장하려면 `Player.GetUserId()`로 사용자를 구분합니다. 이 메서드에는 `AccessUserIdentity` 권한이 필요합니다. 이미 사용자 단위로 나뉘는 `FileStorage`를 그대로 사용해도 됩니다.

## 검증기 [#validator]

`VisualNovel.cs`의 내용을 [검증기](../../validator.mdx)에 붙여 넣고 컨텍스트를 **World**로 설정합니다. 대화 전체가 로컬에서 진행되므로 스크립트에 게임 이벤트를 정의하지 않습니다.

## 추가 실습 [#extending-it]

| 추가 기능 | 구현 방법 |
| --- | --- |
| 대사별 오디오 | `DialogNode`에 `AudioClip` 필드를 추가하고 클립을 `ShowNode`에서 재생합니다. |
| 캐릭터 초상화 | `Sprite` 필드를 추가해 초상화 전용 `UnityEngine.UI.Image`에 표시할 이미지를 바꿉니다. |
| 진행 상태 저장 | [방치형 게임](idle.md)의 저장 방식을 적용해 다음 세션에서도 마지막으로 본 노드를 기억하도록 합니다. |
| 플래그 기반 분기 | `bool[] flags`로 상태를 관리하고, `TakeChoice`에 플래그 값에 따라 이동할 노드를 고르는 `goto` 로직을 추가합니다. |
| 리치 텍스트 | TMP에서 인라인 태그를 지원하므로 노드의 대사에 `<color>` / `<b>`를 넣어 원하는 단어에 스타일을 적용할 수 있습니다. |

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

진행 상태를 저장하는 데 필요한 API는 [파일 저장소](../../file-storage.md)에서 설명하며, 코루틴 대신 사용할 수 있는 이벤트는 [이벤트](../../events.md)에 나와 있습니다.
