---
title: 视觉小说与故事分镜
description: 在世界中运行的小型视觉小说引擎，可逐字显示台词，并通过两个选项引出不同的剧情分支。
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

用这个小型分支对话引擎可以在世界中制作视觉小说或故事分镜。剧情由一个可在 Inspector 中编辑的 `DialogNode` 结构体数组定义，每个节点包含说话人、台词、默认的下一个节点，以及两个选项的文本和各自的跳转索引。台词逐字显示完毕后，脚本会根据当前节点是否定义了选项，显示继续按钮或提供两个选项的面板。从显示台词到切换节点，整个流程都在本地场景中完成，无需存储数据或进行网络通信。

## 场景设置 [#scene-setup]

在世界空间的 Canvas 中准备以下界面元素。

| 元素 | 用途 |
| --- | --- |
| `speakerLabel`（TMP） | 标明当前说话人。 |
| `textLabel`（TMP） | 显示逐字出现的台词。 |
| `continuePanel` | 放置用于推进对话的 `Advance` 按钮（`onClick` → `OnAdvanceClicked`）。 |
| `choicePanel` | 放置两个选项按钮，文本标签为 `choiceALabel` 和 `choiceBLabel`，依次绑定到 `OnChoiceAClicked` 和 `OnChoiceBClicked`。 |

在世界根对象上添加 `VisualNovel` 组件，在其 `nodes[]` 数组中编排剧情。每个节点都要填写 `speaker` 和 `text`，按顺序推进的节点通过 `nextDefault` 指定下一节点，有分支的节点则填写 `choiceA`、`choiceAGoto`、`choiceB` 和 `choiceBGoto`。

## 数据结构 [#shape]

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

以下是可在 Unity 的 Inspector 中填写的几个对话节点示例。

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## 代码要点 [#code-highlights]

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

如果台词尚未显示完毕，`OnAdvanceClicked` 会立即显示当前节点的全部台词，否则会跳到 `nextDefault` 指定的节点。`OnChoiceAClicked` 和 `OnChoiceBClicked` 则按各自的跳转索引切换节点。按钮通过 UnityEvent 调用这三个方法，因此它们均声明为 `public`，并带有 `[ExternallyVisible]` 特性。

由于 `DialogNode` 含有字符串字段，CCK 源代码生成器会为其生成序列化代码。将该类型声明为 `partial`，以便将生成的代码并入同一类型。

脚本源文件位于 `examples/world/VisualNovel.cs`。

## 实现要点与常见错误 [#tips-and-common-mistakes]

在 Inspector 中用一个 `DialogNode[]` 保存全部对话，可省去运行时解析和逐节点读取文件的开销。对话属于静态资源，若改为在运行时从 `FileStorage` 加载，除了要取得用户授权，每次读取还需调用一次宿主。

脚本在 `Update` 中用 `Time.time` 减去记录的 `revealStartTime`，根据经过的时间决定显示多少字。这样做开销小，会话中的计时漂移也不影响台词显示的节奏。由于绑定范围未包含 `StartCoroutine`，此处无法使用 Unity 协程。逐字显示期间，`Substring` 每帧分配一次字符串，这点开销可以接受，但应避免分配额外的字符串。

为 `currentIndex` 标注 `[WasmSerialized]` 后，测试时可在 Inspector 中指定起始节点。跳转前，应检查 `nextDefault`、`choiceAGoto` 和 `choiceBGoto` 是否落在 `nodes.Length` 限定的索引范围内，因为索引无效时，脚本会忽略这次跳转且不会报错。

若需按用户区分剧情分支，不要用 `Player.GetUsername()` 标识用户，因为用户名并不固定。需要为每位用户分别存档时，可用 `Player.GetUserId()`（需要 `AccessUserIdentity` 权限），也可直接使用本身就按用户区分的 `FileStorage`。

## 验证器 [#validator]

在[验证器](../../validator.mdx)中粘贴 `VisualNovel.cs`，并选择 **World** 上下文。由于对话完全在本地运行，脚本没有定义游戏事件。

## 扩展思路 [#extending-it]

| 扩展方向 | 做法 |
| --- | --- |
| 台词音频 | 为 `DialogNode` 添加 `AudioClip` 字段，由 `ShowNode` 播放该节点的音频。 |
| 人物立绘 | 添加一个 `Sprite` 字段，在专用的 `UnityEngine.UI.Image` 上切换显示的立绘。 |
| 进度保存 | 采用与[放置游戏](idle.md)类似的存档方式，跨会话记住玩家上次读到的节点。 |
| 基于标志位的分支 | 添加 `bool[] flags` 保存状态，再在 `TakeChoice` 中按条件执行 `goto` 跳转。 |
| 富文本 | 利用 TMP 支持的行内标签，在节点文本中嵌入 `<color>` 或 `<b>`，为特定词语设置样式。 |

## 完整源码 [#full-source]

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

## 相关文档 [#related]

需要保存剧情进度时，可参阅[文件存储](../../file-storage.md)。可代替协程的事件见[事件](../../events.md)。
