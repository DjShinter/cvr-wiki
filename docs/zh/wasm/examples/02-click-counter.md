---
title: "02：点击计数器"
description: 通过重新绑定 Unity 持久化调用，让 UI 按钮增加计数，并将结果显示在 TextMeshPro 文本标签上。
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

这个示例演示如何用 UI 按钮调用 WASM 脚本。`UnityEngine.UI.Button.onClick` 的持久化调用以一个标记为 `public`、带有 `[ExternallyVisible]` 特性的方法为目标。这个方法定义在 `ClickCounter` 行为中。CCK 构建时会改写这个调用，点击按钮时，WASM 模块通过 `TriggerScriptEvent("OnClicked")` 收到事件。计数显示在 `TextMeshProUGUI` 文本标签上。

## 场景设置（世界上下文）

创建一个在世界空间渲染的 `Canvas`，添加两个子对象，一个是 `Button`（`UnityEngine.UI.Button`），另一个是用来显示计数的 `TextMeshProUGUI`。你也可以再加一个用于重置的 `Button`。

创建一个带有 `ClickCounter` 组件的 GameObject，把显示计数的文本对象拖到 `Display` 字段。在按钮的 **OnClick ()** 列表中，将 `ClickCounter` 组件设为目标并选择 `OnClicked`。如果加了重置按钮，就在它的列表中选择 `OnResetClicked`。在内容根对象（世界根对象）上添加 `CCKWasmProjectDescriptor`。

脚本从头到尾都没有保存按钮的引用。`UnityEngine.UI.Button` 不在 Unity 的绑定范围内，按钮和脚本之间完全通过持久化调用连接。

## 代码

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

源文件为 `examples/02_ClickCounter.cs`。

## 构建时如何改写调用

CCK 会逐个处理持久化调用（`PersistentCall`）。如果它位于 `Button.onClick` 上并指向 `WasmBehaviour`，CCK 就把 `m_Target` 改为同一个 GameObject 上用于替换原行为的 `WasmRuntimeBehaviour`。`m_MethodName` 会被替换为 `TriggerScriptEvent`（适用于 `OnClicked` 这样的 void 回调），原方法名 `"OnClicked"` 则存入 `m_StringArgument`。

运行时，点击按钮会调用 `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`，将方法名传给模块导出项 `scripting_call_trigger_script_event`。生成的分发器随后在这个行为上找到 `OnClicked` 并调用它。分发器只开放标记了 `[ExternallyVisible]` 的方法，所以每个用作 UnityEvent 目标的方法都要加上这个特性。

[Unity 事件重新绑定](../unity-events-rewiring.md)介绍了完整的机制，包括传递带类型的实参时使用的两次调用形式。

## 带类型的实参示例

| 方法 | 重新绑定方式 |
| --- | --- |
| `AddAmount(int)` | 在 Inspector 中用静态 int 实参绑定这个方法。构建处理器会插入一对调用，先调用 `set__InternalEventIntArg(42)`，再调用 `TriggerScriptEventInt("AddAmount")`。 |
| `SetLabel(string)` | 同样会插入一对调用，先调用 `set__InternalEventStringArg`，再调用 `TriggerScriptEventString`。 |

对于带参数的方法，只有单参数方法可以重新绑定，具体规则见[事件](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings)。

## 权限模型

Unity 输入触发 `Button.onClick`，再经过持久化调用、`WasmRuntimeBehaviour` 和模块导出项，最终进入你的方法。写入 `TextMeshProUGUI.text` 时，标签必须位于你自己的内容中（作用域为 `Self`）。同一世界里的标签符合这一条件。

## 动手试试

你可以再加一个 `TextMeshProUGUI`，显示距上次点击过了多久。用 `Time.time` 算出时间差，在 `Update` 中刷新。也可以用滑动条，把 `onValueChanged(float)` 绑定到 `public`、带有 `[ExternallyVisible]` 特性的 `void SetStep(float)`，因为单个 float 实参可以重新绑定。要让计数在下次进入时还能恢复，可以结合[05：文件存储记事本](05-file-storage-notepad.md)。

[事件](../events.md)列出了脚本方法可以接收的实参类型。
