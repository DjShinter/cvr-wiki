---
title: 视觉小说与故事分镜
description: 一个可放在世界里的小型视觉小说引擎，支持逐字显示文本，并通过两个选项进入不同的剧情分支。
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

这个小型分支对话引擎可以用来在世界里做视觉小说或故事分镜。剧情由一组 `DialogNode` 结构体组成，你可以在 Inspector 里编辑这个数组。每个节点都有说话人、台词、默认的下一个节点，以及两段选项文本和对应的跳转索引。脚本逐字显示台词，再根据当前节点是否定义了选项，显示继续按钮或带两个选项的面板。整个流程在本地场景中运行，无需存储或网络通信。

## 场景设置

在世界空间的 Canvas 上准备以下元素。

| 元素 | 用途 |
| --- | --- |
| `speakerLabel`（TMP） | 显示说话人。 |
| `textLabel`（TMP） | 逐字显示台词。 |
| `continuePanel` | 放置用于推进对话（`Advance`）的按钮，连接方式为 `onClick` → `OnAdvanceClicked`。 |
| `choicePanel` | 放置两个带标签的按钮，标签为 `choiceALabel` 和 `choiceBLabel`，按钮分别接到 `OnChoiceAClicked` 和 `OnChoiceBClicked`。 |

在世界根对象上挂载 `VisualNovel` 组件，把剧情填进它的 `nodes[]` 数组。每个条目都填写 `speaker` 和 `text`。如果剧情顺序推进，就用 `nextDefault` 指向下一个节点。如果剧情分支，就填写 `choiceA`、`choiceAGoto`、`choiceB` 和 `choiceBGoto`。

## 数据结构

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

下面是几个可以照着填到 Unity Inspector 里的示例节点。

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## 代码要点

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

如果台词还在逐字显示，`OnAdvanceClicked` 会立即显示整句。台词已完整显示时，它会跳到 `nextDefault`。`OnChoiceAClicked` 和 `OnChoiceBClicked` 则按对应的跳转索引前往下一节点。按钮通过 UnityEvents 调用这三个方法，所以它们都是 `public`，并带有 `[ExternallyVisible]` 特性。

`DialogNode` 含有字符串，CCK 源代码生成器会为它生成序列化代码。将它声明为 `partial`，让生成的代码能与原有声明合在一起。

源文件为 `examples/world/VisualNovel.cs`。

## 使用技巧与常见错误

在 Inspector 里用一个 `DialogNode[]` 存放全部对话，省去运行时解析和逐个节点读文件的开销。对话本来就是静态资源，如果在运行时从 `FileStorage` 加载，还得请求用户授权，且每次读取都要调用宿主。

脚本在 `Update` 中用 `Time.time` 减去已记录的 `revealStartTime`，算出逐字显示经过了多久。这种做法开销小，一次会话内的计时漂移也不影响阅读节奏。绑定范围里没有 `StartCoroutine`，因此这里无法使用 Unity 协程。逐字显示期间，每帧调用 `Substring` 会分配一个字符串，这点开销可以接受，尽量避免再分配其他字符串。

给 `currentIndex` 加上 `[WasmSerialized]` 后，你可以在测试时通过 Inspector 设置起始节点。跳转前，检查 `nextDefault`、`choiceAGoto` 和 `choiceBGoto` 是否在 `nodes.Length` 所限定的范围内。无效索引会被悄悄忽略。

如果要根据用户选择剧情分支，别用 `Player.GetUsername()` 来标识用户，因为用户名会变。需要为每位用户单独存档时，用 `Player.GetUserId()`（需要 `AccessUserIdentity` 权限），也可以直接用本来就按用户区分的 `FileStorage`。

## 验证器

将 `VisualNovel.cs` 粘贴到[验证器](../../validator.mdx)中，选择 **World** 上下文。对话完全在本地运行，因此脚本无需定义游戏事件。

## 扩展玩法

| 扩展 | 做法 |
| --- | --- |
| 逐句配音 | 给 `DialogNode` 添加一个 `AudioClip` 字段，在 `ShowNode` 中播放。 |
| 人物立绘 | 添加一个 `Sprite` 字段，并在专用的 `UnityEngine.UI.Image` 上切换显示。 |
| 保存进度 | 结合[放置游戏](idle.md)的存档方式，记住上一会话看到的最后一个节点。 |
| 按标志位分支 | 用 `bool[] flags` 记录状态，在 `TakeChoice` 中加入有条件的 `goto` 跳转逻辑。 |
| 富文本 | TMP 支持行内标签，可以在节点文本中插入 `<color>` 或 `<b>`，为个别词语设置样式。 |

## 完整源码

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

## 相关文档

要保存进度，可以参阅[文件存储](../../file-storage.md)。[事件](../../events.md)列出了可用于替代协程的事件。
