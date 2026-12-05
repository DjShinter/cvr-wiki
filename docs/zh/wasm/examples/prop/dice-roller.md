---
title: "道具：掷骰子"
description: 这个道具由生成者掷骰子，实例中的所有玩家都会看到相同的结果。
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

这个骰子道具的面数可配置，用它可以了解如何让每个人看到同一个道具状态。只有生成者能掷骰子。结果通过 `Reliable` 发出，每个观看者只接受道具生成者发来的结果。道具加载得较晚的观看者会向生成者请求当前点数。脚本通过 `WasmUtils.GetOwnerContext()` 判断自己是否是生成者。

## 场景配置（道具根对象）

在道具根 GameObject 上添加 `DiceRoller` 组件，再创建一个带 `TextMeshProUGUI` 的子对象，将其文本组件赋给 `faceLabel` 来显示掷出的点数。你也可以给 `statusLabel` 配置一个 TMP 文本组件来显示状态反馈。

添加一个 `Button`，让它的 `OnClick ()` 调用 `Roll()`，或添加一个 `CVRInteractable`，通过其 `MethodCall` 操作调用同一方法。作为 UnityEvent 的调用目标，`Roll` 必须声明为 `public` 并标注 `[ExternallyVisible]`。原因见 [Unity 事件重新绑定](../../unity-events-rewiring.md)。

## 代码要点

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

这里写出 `UnityEngine.Random` 的完整名称，因为 `using System;` 也会将 `System.Random` 引入作用域。

## 消息协议

| 标签 | 名称 | 发送方与接收方 | 载荷 |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | 生成者发给所有人，或只发给请求者 | `int` 类型的点数 |
| 2 | `MSG_REQUEST` | 观看者发给生成者 | 无 |

## 为什么由生成者担任权威端

每个观看者的场景里都有一份道具，但只有生成者应当修改它的状态。如果各客户端各掷各的，每个人就可能看到不同的点数。让生成者掷骰子并广播结果，所有人就能看到相同的点数。接收时检查发送者，还能防止其他玩家伪造结果。

## 为较晚加载道具的观看者同步状态

如果观看者在掷骰之后才加入实例，广播发出时，观看者的虚拟机还没创建。为此，让观看者准备好后主动请求。在 `Start` 中，生成者以外的客户端将 `MSG_REQUEST` 发往生成者的网络 ID，生成者通过 `MSG_RESULT` 单独回复请求者。请求由观看者自己的虚拟机发出，因此请求到达时，观看者已经可以接收回复。

## 实用技巧与常见错误

用 `WasmUtils.GetOwnerContext()` 判断自己是否是生成者。每次收到 `MSG_RESULT` 时，都要确认发送者与 `Prop.GetCurrentProp().GetSpawner()` 返回的玩家一致。任何会改变状态的消息只要漏了这项检查，其他玩家就能修改状态。也要验证载荷，处理逻辑会丢弃超出 `1..sides` 范围的点数。掷骰子是离散事件，适合用 `Reliable` 发送。既然由玩家触发，每掷一次就发送一次，无需在每次 `Update` 中发送。回复请求时，用 `new short[] { sender.GetNetworkId() }` 指定接收者，只发给请求者。

`prop.Destroy()` 要求所有者上下文为 `Self`，所以观看者的客户端调用它会抛出异常。只有生成者的虚拟机可以调用它。

注意 `Random.Range` 的上下限。整数重载包含 `min`，不包含 `max`，所以 `Random.Range(1, 7)` 会返回 1 到 6。这就是示例使用 `sides + 1` 的原因。

## 验证器

将 `DiceRoller.cs` 粘贴到[验证器](../../validator.mdx)中，选择 **Prop** 上下文。脚本没有用到世界专用接口，所以在 **World** 上下文中也能通过验证。

## 扩展玩法

| 扩展 | 做法 |
| --- | --- |
| 一次掷多个骰子 | 掷 N 个骰子，将结果作为 `byte[]` 发送。`BufferWriter.Write(byte[])` 会自动写入长度。 |
| 物理骰子 | 用受物理模拟驱动的骰子替代点击掷骰，等骰子静止后读取朝上一面的点数。 |
| 翻滚动画 | 先让点数标签循环变化 200 毫秒，再显示结果。 |
| 掷骰记录 | 用环形缓冲区保存最近 10 次结果，并在另一个文本标签中显示。 |

## 完整源码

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

## 相关文档

[道具上下文](/wasm/examples/prop/)概述了可用功能，[事件](../../events.md#prop-events)列出了道具事件的签名，[网络通信](../../networking.md)说明了 `SendType` 和指定接收者的方式。
