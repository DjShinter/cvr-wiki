---
title: "道具：掷骰子"
description: 由道具生成者掷骰子，实例中的所有玩家都能看到相同的结果。
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "791d921ed5c1"
---

这个骰子道具可以配置面数，用简短的示例演示如何在所有客户端保持一致的道具状态。只有生成者可以掷骰子，结果通过 `Reliable` 消息发出，各道具副本只接受来自生成者的结果。较晚加载道具副本的观看者会向生成者请求当前点数。

## 场景配置 [#scene-setup]

1. 创建道具根对象，添加 `CVR Spawnable` 和 `DiceRoller` 组件。
2. 在根对象下添加世界空间的 `Canvas`，并添加用于显示点数的 `TextMeshProUGUI`，将其拖入 `Face Label`。还可添加第二个文本标签并指定给 `Status Label`。
3. 设置 `Sides`（默认值为 `6`）。
4. 添加供玩家掷骰子的控件。可以在 Canvas 上添加 `Button`，将 On Click () 绑定到 `Roll()`，也可在碰撞体所在对象上添加 `CVR Interactable`，配置动作的 Method Call 操作以调用 `DiceRoller.Roll`。`Roll` 必须声明为 `public` 并标注 `[ExternallyVisible]`（原因详见[Unity 事件重新绑定](../../unity-events-rewiring.md)）。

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

这里使用完整类型名 `UnityEngine.Random`，因为 `using System;` 也会将 `System.Random` 引入当前作用域。

## 消息协议 [#message-protocol]

| 消息标签 | 名称 | 发送方与接收方 | 载荷 |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | 生成者发给所有玩家或单个请求者 | `int` 类型的点数 |
| 2 | `MSG_REQUEST` | 观看者发给生成者 | 无 |

## 由生成者决定点数的原因 [#why-the-spawner-decides]

每个观看者的场景中都有道具副本，但只有生成者可以修改道具状态。若各客户端独立掷骰子，玩家看到的点数就会不同。由生成者掷骰子并发送结果，可以让所有玩家看到相同点数，接收消息时核对发送者还可以防止其他玩家伪造结果。游戏会为消息提供发送者身份，该身份独立于消息内容，因此可信。

## 较晚加载道具的观看者 [#late-viewers]

观看者在掷骰子后才加入实例时，其道具副本会比生成者的副本晚加载，点数消息在该副本创建之前就已发出。因此由观看者主动请求当前点数，无需猜测副本何时准备就绪。在 `Start` 中，观看者的副本向生成者的网络 ID 发送 `MSG_REQUEST`，生成者只向该请求者回复 `MSG_RESULT`。请求由观看者自己的道具副本发出，因此请求抵达时，该副本必然已经在运行。

## 适用范围 [#where-it-works]

脚本面向道具编写。所有接口都可在道具中使用，因此也能在世界中构建和运行。但在世界中，`WasmUtils.GetOwnerContext()` 返回 `Any`，各客户端上的 `IsSpawner()` 均为 false，因此所有玩家都无法掷骰子。需要改用自行选取的权威端进行检查，参见 [06：联网计数器](../06-networked-counter.md)。当前游戏版本中，脚本无法在 avatar 上运行（参见 [avatar 上下文示例](../avatar/index.md)）。在道具中，只有 Scripts 内容过滤设置允许该道具运行脚本的观看者才会运行它，默认为生成者和生成者的好友。其他玩家只能看到没有脚本效果的骰子，无法看到掷骰结果。

## 测试方法 [#test-it]

当前游戏版本的 Build & Test 不会生成道具（ChilloutVR 显示 "Loading local test prop"，但道具不会出现），因此需要上传道具。在本地客户端生成骰子即可测试掷骰功能。测试同步时，使用第二个客户端加入同一实例，该客户端的玩家必须是生成者的好友，或将道具的 Scripts 过滤选项设为 Show，否则该客户端不会运行脚本副本。

1. 在第一个客户端生成骰子并掷骰，确认两个客户端显示相同点数。
2. 在第二个客户端尝试掷骰。其状态栏会显示 "only the spawner can roll"，点数不会变化。
3. 让第二个客户端重新加入，确认其道具副本加载后立即显示上次掷出的点数。

## 实现要点与常见错误 [#tips-and-common-mistakes]

使用 `WasmUtils.GetOwnerContext()` 判断当前客户端是否属于生成者。每次收到 `MSG_RESULT`，都要核对发送者是否为 `Prop.GetCurrentProp().GetSpawner()` 返回的玩家。任何修改状态的消息缺少这项检查，都会使其他玩家有机会篡改状态。还应验证载荷，处理方法会丢弃超出 `1..sides` 范围的点数。掷骰子这类离散事件适合使用 `Reliable` 发送，每次掷骰由玩家触发，因此每掷一次只发一条结果消息，无需在每次 `Update` 中发送。回复请求时，使用 `new short[] { sender.GetNetworkId() }` 指定接收者即可，无需广播给所有玩家。

`Prop.Destroy()` 仅在生成者的客户端可用，在观看者的客户端调用会抛出异常。

留意 `Random.Range` 的取值范围。整数重载包含下限 `min`，不包含上限 `max`，所以 `Random.Range(1, 7)` 返回 1 到 6 的整数，示例因此以 `sides + 1` 为上限。

## 脚本验证 [#validator]

将脚本粘贴到[脚本验证器](../../validator.mdx)，选择 Prop 上下文。脚本没有使用仅限世界的接口，因此在 World 上下文中也能通过验证。

## 玩法扩展 [#extending-it]

| 扩展功能 | 实现方式 |
| --- | --- |
| 同时掷多个骰子 | 掷 N 个骰子，将各自的点数作为 `byte[]` 发送。`BufferWriter.Write(byte[])` 会自动写入数组长度。 |
| 物理骰子 | 使用物理模拟的骰子代替点击掷骰，待骰子静止后读取朝上一面的点数。 |
| 翻滚动画 | 让点数标签交替显示不同点数，持续 200 毫秒后再显示结果。 |
| 掷骰记录 | 在环形缓冲区中保留最近 10 次结果，并用第二个文本标签显示。 |

## 完整源码 [#full-source]

此脚本适用于道具，也可下载 [/assets/examples/prop/DiceRoller.cs](/assets/examples/prop/DiceRoller.cs)。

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

[道具脚本示例](/wasm/examples/prop/)概述道具脚本的可用功能，[事件](../../events.md#prop-events)列出道具事件签名，[网络通信](../../networking.md)介绍 `SendType` 及指定接收者的方法。
