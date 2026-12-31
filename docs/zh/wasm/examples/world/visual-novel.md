---
title: 视觉小说与故事分镜
description: 适用于世界的小型分支视觉小说引擎，支持逐字显示对话，并通过两个选项切换剧情分支。
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "31eecae3d807"
---

这是一个小型分支对话引擎，可用于制作世界中的视觉小说或故事分镜。剧情通过一组可在 Inspector 中编辑的 `DialogNode` 结构体数组编排，每个节点包含说话人、台词、默认的下一节点，以及两个选项的文本和跳转索引。脚本逐字显示台词，再根据当前节点是否定义了选项，显示继续按钮或带有两个选项的面板。整个过程都在本地场景中完成，无需数据存储或网络通信，因此每位玩家都能按自己的节奏阅读剧情。脚本面向世界编写，所用功能均不局限于世界，因此也能在道具上运行。

## 场景设置 [#scene-setup]

在世界中的 Canvas 上准备以下元素。

| 元素 | 用途 |
| --- | --- |
| `speakerLabel`（TMP） | 显示当前说话人。 |
| `textLabel`（TMP） | 显示逐字出现的台词。 |
| `continuePanel` | 放置用于继续对话的 `Advance` 按钮（`onClick` → `OnAdvanceClicked`）。 |
| `choicePanel` | 放置两个选项按钮，标签分别为 `choiceALabel`、`choiceBLabel`，依次绑定到 `OnChoiceAClicked` 和 `OnChoiceBClicked`。 |

在各按钮的 On Click () 列表中配置调用，然后在世界中的 GameObject 上添加 `VisualNovel` 组件，将标签和面板拖入相应字段，并在其 `Nodes` 数组中编排剧情。每个条目都包含 `speaker` 和 `text`，通过 `nextDefault` 按顺序推进剧情，或通过 `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` 设置分支。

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

逐字显示尚未结束时，`OnAdvanceClicked` 会立即显示完整台词，否则切换到 `nextDefault` 指定的节点。`OnChoiceAClicked` 和 `OnChoiceBClicked` 会跳转到相应索引。这三个方法均为 `public`，且带有 `[ExternallyVisible]` 特性，因为按钮通过 UnityEvent 调用它们。

CCK 会为 `DialogNode` 生成保存 Inspector 字段值的代码，因此需要像声明脚本行为一样，将该结构体声明为 `partial`。省略 `partial` 时脚本仍能编译，但 CCK 不会为结构体生成保存代码。只要 `Nodes` 中有一个条目，CCK 就会在保存 Inspector 字段值时抛出 `InvalidCastException`，导致构建中止。

也可下载 [/assets/examples/world/VisualNovel.cs](/assets/examples/world/VisualNovel.cs)。

## 实现要点与常见错误 [#tips-and-common-mistakes]

在 Inspector 中用一个 `DialogNode[]` 保存全部对话内容，运行时就无需解析，也无需逐节点读取文件。如果改在运行时通过 `FileStorage` 加载这些原本属于静态资源的内容，则需要获得玩家授权，而且每个节点都需要读取一次文件。

逐字显示时，脚本用 `Time.time` 在 `Update` 中计算相对于已记录的 `revealStartTime` 的时间差。这种做法开销很小，会话期间的计时漂移也不会影响台词显示的节奏。脚本无法调用 `StartCoroutine`，因此这里无法使用 Unity 协程。逐字显示期间，`Substring` 每帧分配一次字符串，这点开销可以接受，但应避免额外分配字符串。

如需在测试时通过 Inspector 选择起始节点，为 `currentIndex` 添加 `[SerializeField]` 特性。示例使用的是 `[WasmSerialized]`，Unity 不会显示该字段，因此剧情始终从节点 0 开始。跳转前应检查 `nextDefault`、`choiceAGoto` 和 `choiceBGoto` 是否在 `nodes.Length` 限定的索引范围内，否则索引无效时跳转无效果，也不会报错。

如果需要根据用户选择剧情分支，不要使用 `Player.GetUsername()`，因为用户名并非稳定的身份标识。为每位用户分别保存进度时，可以使用 `Player.GetUserId()`（需要 `AccessUserIdentity` 权限），也可以直接使用本身就按用户区分的 `FileStorage`。

## 测试 [#test-it]

在 CCK 的构建界面中使用 Build & Test。第一个节点的台词会逐字显示，按一次继续按钮即可立即显示完整台词，再按一次进入下一节点。遇到有选项的节点时，两个选项按钮均会出现，点击后分别跳转到各自对应的节点。如果某个按钮无效果，检查其跳转索引是否在数组范围内。

## 脚本验证 [#validator]

将 `VisualNovel.cs` 粘贴到[验证器](../../validator.mdx)，选择 **World** 上下文。由于对话完全在本地运行，脚本没有定义任何游戏事件。

## 玩法扩展 [#extending-it]

| 扩展方向 | 实现方式 |
| --- | --- |
| 逐句配音 | 将 `AudioClip` 字段加入 `DialogNode`，并在 `ShowNode` 中播放对应音频。 |
| 人物立绘 | 添加 `Sprite` 字段，在专用的 `UnityEngine.UI.Image` 上切换显示的立绘。 |
| 进度保存 | 结合[放置游戏](idle.md)的存档方式，跨会话记录上次阅读到的节点。 |
| 基于标志位的分支 | 添加 `bool[] flags` 状态，并将按条件执行的 `goto` 逻辑加入 `TakeChoice`。 |
| 富文本 | TMP 支持行内标签，可在节点文本中嵌入 `<color>` / `<b>`，为个别词语设置样式。 |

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

如需保存剧情进度，参阅[文件存储](../../file-storage.md)。[事件](../../events.md)列出了可以代替协程使用的事件。
