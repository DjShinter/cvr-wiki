---
title: "06：联网计数器"
description: "实例内所有玩家共用的计数器，由网络 ID 最小的玩家担任权威端，以 Reliable 方式发送用 BufferWriter 打包的更新。"
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "23ef4113ad82"
---

此示例在点击计数器的基础上加入网络同步，使同一实例中的所有玩家共用一个计数值。担任权威端的玩家修改 `count`，将其发送给所有玩家，其余客户端则应用收到的该玩家的更新。示例用到了 `Networking.SendMessage`、`Networking.OnReceiveMessage`、`BufferWriter` 和 `BufferReader`，并在权威端离开时完成交接。脚本面向世界编写。

## 场景配置 [#scene-setup]

参照 [02：点击计数器](02-click-counter.md) 搭建场景，放置一个世界空间的 Canvas、一到两个 Button 以及一个用于显示计数的 `TextMeshProUGUI`，但将 `ClickCounter` 组件换成 `NetworkedCounter`。将文本标签拖入 `Display`，并将按钮绑定到 `OnClicked` 和 `OnResetClicked`。

## 代码 [#code]

此脚本用于世界，也可以在道具中运行。

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;
using CVR;

public partial class NetworkedCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    private const byte MSG_COUNT = 1;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;
        count++;
        Broadcast();
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        if (!IsAuthority()) return;
        count = 0;
        Broadcast();
        Refresh();
    }

    // The authority sends the count to everyone when someone joins, and the next
    // authority takes over (and resends) when the current one leaves.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) Broadcast();
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) Broadcast();
    }

    // Networking.GetInstanceOwner() returns no player in the current game build, so every
    // client picks the same authority itself: the player with the lowest network id.
    // Pass the player who is leaving as ignore, because they can still be listed in OnPlayerLeft.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, playerIds: null, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        r.Read(out int newCount);

        Player owner = GetAuthority();
        if (owner == null || sender == null || sender != owner) return;

        count = newCount;
        Refresh();
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Shared clicks: {count}";
    }
}
```

也可以直接下载 [/assets/examples/06_NetworkedCounter.cs](/assets/examples/06_NetworkedCounter.cs)。

## 权威端的选取与同步 [#the-authority-pattern]

联网脚本中有两种常见问题。一是所有客户端都修改状态，最终因写入冲突导致各端状态逐渐不一致。二是非权威端发送更新，其他客户端也会接受。

此脚本只允许一个客户端写入状态，从而避免这两个问题。`Networking.GetInstanceOwner()` 看起来适合用于确定权威端，但它在当前游戏版本中不会返回有效玩家，因此在任意客户端上，将其与 `LocalPlayer.PlayerObject` 比较的结果都不会为真。各客户端改为独立选取权威端，`GetAuthority` 会遍历 `Player.GetAllPlayers()`（包括远端玩家和本地玩家），并返回网络 ID 最小的玩家。网络 ID 由服务器分配，在各客户端上一致，因此不必发送消息，各端就能选出同一个玩家。各客户端上的列表顺序不同，因此脚本通过比较 ID 进行选取，而不能直接取列表中的第一项。

代码中有四处依赖这个选取结果。

1. 限制本地写入。`OnClicked` 和 `OnResetClicked` 会在 `IsAuthority()` 不成立时提前返回，因此在其他任何客户端上点击按钮都没有效果。
2. 校验收到的消息。`HandleMessage` 会丢弃 `sender` 与 `GetAuthority()` 返回的玩家不一致的消息。`sender` 由游戏填写，因此客户端无法冒充其他玩家。
3. 向新加入的玩家同步计数。有玩家加入时，各客户端都会调用 `OnPlayerJoined`（本地玩家加入时，其客户端上也会调用），权威端会发送当前计数，让新加入的玩家取得该值。
4. 在权威端交接时重新同步。`OnPlayerLeft` 调用 `IsAuthority(player)`，将正在离开的玩家作为 `ignore` 传入，因为事件执行时该玩家可能还在列表中。接任权威端的客户端会立即发送自身的计数，使各端统一为该值。

## 消息打包 [#packing-the-message]

消息以一个标签字节开头，随后是计数值。

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` 将基本类型的值写入从共享池租用的字节缓冲区，采用 `using var` 声明可在消息发出后归还缓冲区。`Networking.SendMessage(BufferWriter, ...)` 仅发送已经写入的字节。接收端的 `BufferReader` 从消息处理方法收到的 `Span<byte>` 中按相同顺序读回各值。读取超出末尾时会抛出 `IndexOutOfRangeException`。格式详见 [BufferReader 与 BufferWriter](../api/buffer-reader-writer.md)。

标签字节使协议可以在保持旧代码正常运行的同时进行扩展。后续的消息可以使用 `MSG_RESET = 2`、`MSG_SNAPSHOT = 3` 等标签，处理方法会忽略无法识别的标签。

## 发送类型的选择 [#choosing-a-send-type]

按钮点击是离散事件，因此脚本传入 `SendType.Reliable`，确保各客户端按顺序收到每一次更新。省略该参数时，`SendMessage` 默认使用 `SendType.Unreliable`。对于逐帧发送位置等连续数据流，适合使用 `Unreliable` 或 `UnreliableSequenced`。

## 限制 [#limits]

同一世界或同一个已生成道具副本中的所有脚本共用一份发送预算，持续发送速率约为每秒 8 KB，突发上限为 32 KB。超过 8113 字节的消息会被直接丢弃，不会报告错误。只有传入 `loopback: true`，发送端才会收到自己发送的消息。[网络通信](../networking.md) 列出了具体限额和寻址规则。

## 适用范围 [#where-it-works]

世界和道具均可使用 `Networking`。在道具中，同一个已生成道具的各客户端副本可以相互通信。当前游戏版本中，avatar 佩戴者发出的消息始终无法到达其他玩家（见 [avatar 上下文示例](avatar/index.md)）。

## 测试 [#test-it]

Build & Test 只在本地客户端加载世界，因此需要上传世界，再从两个客户端（另一位玩家或第二个账号）加入同一个实例。

1. 在两个客户端上分别点击按钮。只有作为权威端的客户端能改变数字，两个文本标签显示的数值相同。
2. 让第三位玩家加入，或让第二个客户端重新加入。新加入的客户端上的文本标签会立即显示当前计数。
3. 让权威端离开。剩下的客户端会接任权威端，保留当前计数，此时点击其按钮即可生效。

如果各端标签显示的数值不一致，查看各客户端的游戏日志（见[游戏日志](/logs/)），确认 `HandleMessage` 是否抛出了异常。

## 扩展示例 [#extending-it]

为每位玩家分别计数时无需选取权威端。改用以 `Player.GetNetworkId()` 为键的 `Dictionary<short, int>`，让每位玩家发送各自的计数即可。

有玩家加入时，脚本会向所有玩家发送消息。仅发送一个整数时，开销很小。如果状态数据较大，可以让权威端在 `OnPlayerJoined(Player player)` 中只向 `new short[] { player.GetNetworkId() }` 指定的收件人发送 `MSG_COUNT`。此时新加入玩家的客户端可能还在加载世界，因此更可靠的做法是让新加入的客户端在自身的 `Start` 中主动请求计数。

如果玩家点击得很快，可以利用 `Time.time` 做防抖处理，将多次快速点击合并为较少的消息。若要让所有玩家都能点击计数，可以由其他客户端向权威端发送表示点击的请求，由权威端应用该操作并发送结果。

[事件](../events.md) 介绍了 `OnPlayerJoined`、`OnPlayerLeft` 和 `Networking.OnReceiveMessage` 委托，[网络通信](../networking.md) 详细介绍了权威端的选取与同步。
