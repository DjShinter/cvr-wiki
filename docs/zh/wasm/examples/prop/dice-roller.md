---
title: "道具：掷骰子"
description: 只有生成道具的玩家可以掷骰子，掷出的点数会同步给实例中的所有玩家。
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

这个面数可配置的骰子道具演示了如何让所有玩家看到一致的道具状态。只有生成者可以掷骰子，结果以 `Reliable` 方式发出，而观看者的客户端只接受来自道具生成者的结果消息。如果某个客户端较晚才加载该道具，就会向生成者请求当前点数。脚本通过 `WasmUtils.GetOwnerContext()` 判断当前客户端是否为生成者的客户端。

## 场景配置（道具根对象） [#scene-setup-prop-root]

在道具根对象上添加 `DiceRoller` 组件，再创建一个带 `TextMeshProUGUI` 的子对象，将该文本组件指定给 `faceLabel` 以显示点数。如需显示操作反馈，可为 `statusLabel` 指定一个 TMP 文本组件。

可以添加 `Button`，将其 `OnClick ()` 事件绑定到 `Roll()`，也可以添加 `CVRInteractable`，通过 `MethodCall` 操作调用同一方法。UnityEvent 要求作为调用目标的 `Roll` 声明为 `public`，并带有 `[ExternallyVisible]` 特性。具体机制见[Unity 事件重新绑定](../../unity-events-rewiring.md)。

## 代码要点 [#code-highlights]

```csharp
[ExternallyVisible]
public void Roll()
{
    if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
    int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
    ApplyResult(face);
    SendResult(face, null);
}

private bool IsSpawner()
{
    // Ownership context is "Self" on the spawner's client for prop VMs.
    return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
}
```

代码使用完整类型名 `UnityEngine.Random`，以免与 `using System;` 引入的 `System.Random` 混淆。

## 消息协议 [#message-protocol]

| 消息标签 | 消息名称 | 发送方与接收方 | 载荷 |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | 生成者向所有玩家广播，或单独回复请求者 | `int` 类型的点数 |
| 2 | `MSG_REQUEST` | 观看者向生成者发送请求 | 无载荷 |

## 以生成者为权威端的状态同步 [#why-spawner-authoritative]

每个观看者的场景中都有一份道具副本，但道具状态应由生成者统一修改，否则各客户端分别掷骰子时，玩家看到的点数就可能不同。由生成者掷骰子并广播结果，既能让所有玩家看到同一个点数，也能让接收端通过核对发送者来识别其他玩家伪造的结果。

## 观看者加入后的状态同步 [#late-viewer-re-sync]

如果观看者在掷骰子之后才加入实例，该客户端会比生成者晚加载道具，结果广播发出时，观看者端的虚拟机尚未创建。观看者端可在 `Start` 中主动将 `MSG_REQUEST` 发往生成者的网络 ID，由生成者通过 `MSG_RESULT` 单独回复请求者。由于请求是从观看者端的虚拟机发出的，请求抵达时，该虚拟机就已经能接收回复，无需生成者另行判断何时发送。

## 实现要点与常见错误 [#tips-and-common-mistakes]

调用 `WasmUtils.GetOwnerContext()` 判断本地玩家是否为道具生成者。每次收到 `MSG_RESULT`，都必须核对发送者是否为 `Prop.GetCurrentProp().GetSpawner()` 返回的玩家，否则其他玩家就能借任何未校验的状态更新消息修改道具状态。还要检查载荷，示例会丢弃点数超出 `1..sides` 范围的结果。掷骰子这类由玩家触发的离散事件适合使用 `Reliable` 投递，每掷一次只发送一次结果，无需在每次 `Update` 中发送。回复请求时，用 `new short[] { sender.GetNetworkId() }` 将接收者限定为请求者。

在道具脚本中，`prop.Destroy()` 要求所有者上下文为 `Self`，因此只有生成者的虚拟机能成功调用该方法，观看者的客户端调用时会抛出异常。

`Random.Range` 的整数重载包含下限 `min`，但不包含上限 `max`。例如，`Random.Range(1, 7)` 只可能返回 1 到 6，因此示例用 `sides + 1` 作为上限。

## 脚本验证 [#validator]

将 `DiceRoller.cs` 粘贴到[脚本验证器](../../validator.mdx)中，并选择 **Prop** 上下文。由于脚本未调用仅限世界的接口，选择 **World** 也能通过验证。

## 玩法扩展 [#extending-it]

| 扩展功能 | 实现方式 |
| --- | --- |
| 同时掷多个骰子 | 掷 N 个骰子，以 `byte[]` 发送各自的点数，`BufferWriter.Write(byte[])` 会自动写入数组长度。 |
| 物理骰子 | 用物理模拟代替点击直接出点数，待骰子停稳后读取朝上一面的点数。 |
| 翻滚动画 | 让点数标签轮流显示不同点数，200 毫秒后再显示结果。 |
| 掷骰记录 | 将最近 10 次结果存入环形缓冲区，再用第二个文本标签显示。 |

## 完整源码 [#full-source]

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class DiceRoller : WasmBehaviour
{
    public TextMeshProUGUI faceLabel;
    public TextMeshProUGUI statusLabel;
    public int sides = 6;

    [WasmSerialized] private int lastRoll = 0;

    private const byte MSG_RESULT = 1;
    private const byte MSG_REQUEST = 2;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
        // A viewer whose copy of the prop just loaded asks the spawner for the current face.
        if (!IsSpawner()) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    // Called from a Unity Button.onClick on the prop.
    [ExternallyVisible]
    public void Roll()
    {
        if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
        int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
        ApplyResult(face);
        SendResult(face, null);
    }

    private void ApplyResult(int face)
    {
        lastRoll = face;
        Refresh();
        SetStatus($"rolled {face}");
    }

    private void SendResult(int face, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_RESULT);
        w.Write(face);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (IsSpawner() && lastRoll > 0) SendResult(lastRoll, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_RESULT) return;

        // Accept results only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int face);
        if (face < 1 || face > sides) return;
        ApplyResult(face);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }

    private bool IsSpawner()
    {
        // Ownership context is "Self" on the spawner's client for prop VMs.
        return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    private void Refresh()
    {
        if (faceLabel != null) faceLabel.text = lastRoll > 0 ? $"{lastRoll}" : "-";
    }

    private void SetStatus(string s)
    {
        if (statusLabel != null) statusLabel.text = s;
    }
}
```

## 相关文档 [#related]

道具脚本的可用功能见[道具脚本示例](/wasm/examples/prop/)，回调签名见[道具事件](../../events.md#prop-events)。有关 `SendType` 及指定接收者的方法，参见[网络通信](../../networking.md)。
