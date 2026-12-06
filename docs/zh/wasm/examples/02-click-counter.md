---
title: "02：点击计数器"
description: 通过重新绑定 Unity 的持久化调用，用 UI 按钮增加计数，并在 TextMeshPro 文本标签上显示结果。
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

本示例用 UI 按钮调用 WASM 脚本。`UnityEngine.UI.Button.onClick` 的持久化调用指向 `public` 且带有 `[ExternallyVisible]` 特性的方法，该方法定义在 `ClickCounter` 脚本行为中。CCK 在构建时改写这项调用，使按钮点击能以 `TriggerScriptEvent("OnClicked")` 的形式传到 WASM 模块。点击次数显示在 `TextMeshProUGUI` 文本标签上。

## 场景配置（世界上下文） [#scene-setup-world-context]

创建一个世界空间的 `Canvas`，再添加两个子对象，分别使用 `Button`（`UnityEngine.UI.Button`）处理点击，使用 `TextMeshProUGUI` 显示计数。如需重置，可另加一个 `Button`。

添加一个带有 `ClickCounter` 组件的 GameObject，将显示计数的文本对象拖入 `Display` 字段。在计数按钮的 **OnClick ()** 列表中，将目标设为 `ClickCounter` 组件并选择 `OnClicked`。如有重置按钮，则在其列表中选择 `OnResetClicked`。最后在内容根对象（即世界根对象）上添加 `CCKWasmProjectDescriptor`。

脚本并不持有按钮的引用。由于 `UnityEngine.UI.Button` 不在 Unity 的绑定范围内，按钮与脚本之间完全通过持久化调用相连。

## 代码 [#code]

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

脚本源文件为 `examples/02_ClickCounter.cs`。

## 构建时的调用改写 [#what-happens-at-build-time]

CCK 逐项处理 `PersistentCall`，对其中由 `Button.onClick` 发起并指向 `WasmBehaviour` 的调用，将 `m_Target` 改为同一 GameObject 上用于替换原脚本行为的 `WasmRuntimeBehaviour`。对于不返回值的回调，CCK 将 `m_MethodName` 改为 `TriggerScriptEvent`，例如 `OnClicked` 就按这种方式处理，原方法名 `"OnClicked"` 则保存到 `m_StringArgument`。

运行时，点击按钮会调用 `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`，由它将方法名传给模块导出项 `scripting_call_trigger_script_event`。随后，生成的分发器会在当前脚本行为上查找并调用 `OnClicked`。分发器只开放带有 `[ExternallyVisible]` 特性的方法，因此所有作为 UnityEvent 调用目标的方法都须加上这个特性。

完整机制见 [Unity 事件重新绑定](../unity-events-rewiring.md)，其中也说明了如何通过两次调用传递带类型的实参。

## 带实参的调用示例 [#typed-argument-examples]

| 方法 | 调用改写方式 |
| --- | --- |
| `AddAmount(int)` | 在 Inspector 中绑定此方法，并为它指定一个固定的 int 实参。构建处理器会插入两次调用，先执行 `set__InternalEventIntArg(42)`，再执行 `TriggerScriptEventInt("AddAmount")`。 |
| `SetLabel(string)` | 同样拆成两次调用，依次执行 `set__InternalEventStringArg` 和 `TriggerScriptEventString`。 |

如果方法带参数，只有恰好带一个参数的方法支持重新绑定，具体规则见[事件](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings)。

## 权限模型 [#permission-model]

输入由 Unity 处理并触发 `Button.onClick`，随后依次经过持久化调用、`WasmRuntimeBehaviour` 和模块导出项，最终调用脚本方法。写入 `TextMeshProUGUI.text` 时，目标标签必须属于脚本所在的内容（作用域为 `Self`），同一世界中的标签符合这一条件。

## 可选练习 [#things-to-try]

可再加一个 `TextMeshProUGUI`，用 `Time.time` 计算距上次点击的时间差，并在 `Update` 中更新显示。也可用滑动条，将其 `onValueChanged(float)` 绑定到 `public` 且带有 `[ExternallyVisible]` 特性的 `void SetStep(float)`，因为重新绑定支持传递单个 float 实参。要跨会话保留计数，可结合[05：文件存储记事本](05-file-storage-notepad.md)实现。

脚本方法可接收的实参类型见[事件](../events.md)。
