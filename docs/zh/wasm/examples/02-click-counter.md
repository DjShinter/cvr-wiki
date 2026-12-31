---
title: "02：点击计数器"
description: 通过 UI 按钮增加计数，在 TextMeshPro 文本标签中显示结果，并在按钮的 On Click 列表中绑定脚本。
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "c3506eb6581b"
---

本示例创建一个世界空间中的按钮，统计点击次数，并在 TextMeshPro 文本标签中显示总次数。示例演示了 UI 按钮或其他 UnityEvent 调用脚本方法的方式。在按钮的 On Click 列表中选择要调用的方法，该方法必须是 `public`，并带有 `[ExternallyVisible]` 特性。此示例面向世界制作，也适用于道具。

## 场景配置 [#scene-setup]

1. 在世界中创建一个 `Canvas`，将渲染模式设为 World Space。
2. 添加子对象，分别使用 `Button`（`UnityEngine.UI.Button`）和 `TextMeshProUGUI` 文本标签。如需重置计数，可再添加一个 `Button`。
3. 创建一个 GameObject，添加 `ClickCounter` 组件，将文本标签拖入 `Display` 字段。
4. 在按钮的 On Click () 列表中添加一项，将挂有 `ClickCounter` 的 GameObject 拖入该项，然后选择 `ClickCounter > OnClicked`。重置按钮的配置方式相同，但选择 `OnResetClicked`。

脚本本身无需持有按钮的引用。脚本无法使用 `UnityEngine.UI.Button`，因此也无法通过代码添加监听器，须在 Inspector 中完成绑定。

## 代码 [#code]

此脚本可在世界或道具中运行。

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

也可下载脚本文件 [/assets/examples/02_ClickCounter.cs](/assets/examples/02_ClickCounter.cs)。

## 点击事件调用脚本方法的方式 [#how-the-click-reaches-your-method]

构建时，CCK 会改写所有指向 WASM 脚本的 UnityEvent 条目，使游戏能够按名称调用对应方法。Unity 控制台每处理一项便会输出一条 `[RewireUnityEvents]` 日志。在游戏中，点击按钮就会像其他事件一样执行脚本方法。

能否成功调用取决于两个条件。方法必须是 `public`，否则 Unity 不会在下拉列表中显示它。方法还必须带有 `[ExternallyVisible]` 特性。CCK 只允许事件调用带有此特性的方法，如果条目中绑定的方法没有加上此特性，点击按钮便不会产生任何效果。

| 方法 | 绑定方式 |
| --- | --- |
| `OnClicked()`, `OnResetClicked()` | 无实参，在 On Click () 列表中选择方法即可。 |
| `AddAmount(int)` | 选择方法并在该条目中输入数值（静态实参），例如 `5`。 |
| `SetLabel(string)` | 设置方式相同，使用静态字符串实参。 |

方法可以无参数，也可以接受一个 `int`、`float`、`string`、`bool` 或 `UnityEngine.Object` 类型的参数。除了在条目中输入静态值，实参也可由事件本身提供，例如 `Slider` 的 On Value Changed 事件传入的 `float`，或输入框传入的 `string`。完整规则见[事件](../events.md#calling-your-methods-from-unity-events)。

## 适用范围 [#where-it-works]

在世界中，文本标签属于世界场景，因此脚本可以修改其内容。道具中的行为相同，只要标签位于该道具内即可。写入其他内容中的标签的 `text` 属性时，会抛出异常，提示目标不属于脚本所在的内容。当前游戏版本中，avatar 脚本写入标签也会抛出异常（见 [avatar 上下文示例](avatar/index.md)）。

各客户端独立计数。每位玩家都有自己的计数值，其他玩家看不到本地点击的结果。[06：联网计数器](06-networked-counter.md)介绍如何共享计数。

## 测试方法 [#test-it]

在 CCK 的构建工具中使用 Build & Test。进入游戏后，用激光指针或鼠标点击按钮，观察文本标签上的计数是否增加，再点击重置按钮。如果点击无效果，先检查 On Click () 条目是否仍指向 `ClickCounter`，确认方法带有 `[ExternallyVisible]` 特性，再查看游戏日志中是否有异常（见[游戏日志](/logs/)）。

## 可选练习 [#things-to-try]

再添加一个 `TextMeshProUGUI`，在 `Update` 中根据 `Time.time` 计算距上次点击的时间，并显示结果。将 `Slider` 的 On Value Changed (Single) 绑定到新建的 `public`、带有 `[ExternallyVisible]` 特性的 `void SetStep(float)` 方法，选择动态实参对应的条目，即可将滑动条的当前值传入方法。要跨会话保留计数，可结合 [05：文件存储记事本](05-file-storage-notepad.md)实现。

[Unity 事件重新绑定](../unity-events-rewiring.md)详细介绍构建时的处理步骤。
