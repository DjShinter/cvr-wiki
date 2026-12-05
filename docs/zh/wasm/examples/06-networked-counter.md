---
title: "06：联网计数器"
description: 同一实例里的玩家共用一个计数器，由网络 ID 最小的玩家担任权威端，并通过 BufferWriter 和 BufferReader 打包和读取以 Reliable 方式发送的更新。
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

这个示例把点击计数器的数值同步给实例里的所有玩家。担任权威端的玩家修改并广播 `count`，其他客户端收到该玩家发来的 `Reliable` 更新后，就用收到的值更新计数。示例用 `Networking.SendMessage` 和 `Networking.OnReceiveMessage` 收发消息，用 `BufferWriter` 和 `BufferReader` 打包和读取数据，并通过 `OnPlayerLeft` 处理权威端交接。

## 场景设置（世界上下文）

按 [02：点击计数器](02-click-counter.md) 的方式布置场景。准备一个 Canvas、一到两个 Button，以及用于显示计数的 `TextMeshProUGUI`。把按钮接到 `OnClicked` 和 `OnResetClicked`，并添加 `NetworkedCounter` 组件来替代 `ClickCounter`。

## 代码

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

源文件为 `examples/06_NetworkedCounter.cs`。

## 权威端模式

联网脚本里有两类问题尤其难排查。所有客户端都能修改状态时，写入可能冲突，各端的状态可能不一致，也可能因为写入时序不同而由最后一次写入覆盖。没有权威的客户端也可能广播无关消息，被其他客户端当成有效更新。

这个脚本只让一个客户端写入状态。`Networking.GetInstanceOwner()` 看起来可以用来选定权威端，但它在当前游戏版本中只是占位实现，返回的并非有效玩家，所以任何客户端将它的结果与 `LocalPlayer.PlayerObject` 比较，都得不到相等的结果。每个客户端都自行选出权威端。`GetAuthority` 遍历 `Player.GetAllPlayers()`（远端玩家加上你自己），返回网络 ID 最小的玩家。网络 ID 由服务器分配，在各端都一致，因此客户端无需发送消息就能选出同一名玩家。各客户端上的列表顺序可能不同，所以要比较 ID，直接取第一项会选错人。

代码在四处用到权威端判断。

1. 限制本地写入。`OnClicked` 和 `OnResetClicked` 会在 `IsAuthority()` 为假时提前返回，所以在其他客户端上点按钮不会改变计数。
2. 校验收到的消息。如果 `sender` 与 `GetAuthority()` 的结果不同，`HandleMessage` 就丢弃这条消息。
3. 为新加入的玩家同步数值。在 `OnPlayerJoined` 中，权威端广播当前计数，刚加入的玩家就能收到。
4. 交接后重新同步。`OnPlayerLeft` 调用 `IsAuthority(player)`，把正在离开的玩家作为 `ignore` 传入，因为处理事件时该玩家可能还在列表里。接任权威端的客户端会立即重新广播，让各端的数值与它一致。

## 用 BufferWriter 和 BufferReader 序列化

网络传输格式如下。

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` 从共享数组池租用底层数组。用了 `using var` 声明，消息发完后就会归还数组。`Networking.SendMessage(BufferWriter, ...)` 只发送已经写入的字节（`writer.Span`）。接收端的 `BufferReader` 是一个 `ref struct`，直接从宿主传入的 `Span<byte>` 读取，无需复制数据。[BufferReader 与 BufferWriter](../api/buffer-reader-writer.md) 介绍了打包格式。

预留一个字节作消息标签，日后扩展协议时，现有解析器也能继续工作。例如，你可以为新消息定义 `MSG_RESET = 2`、`MSG_SNAPSHOT = 3` 等标签，处理函数会忽略它不认识的标签。

## 选择 SendType

按钮点击是离散事件，因此用 `SendType.Reliable` 确保所有客户端都按顺序收到每次更新。像逐帧发送位置这样的连续数据流，可以用 `SendType.Unreliable` 或 `SendType.UnreliableSequenced`。

## 权限模型

`Networking.SendMessage`、`Networking.OnReceiveMessage`、`Player.GetAllPlayers`、`Player.GetNetworkId` 和 `LocalPlayer.PlayerObject` 均绑定到了世界和道具，也都不会执行访问检查。每个虚拟机的发送流量单独限流。[网络通信](../networking.md) 列出了具体限制、发送类型和寻址方式。

## 扩展用法

如果每位玩家都有自己的计数器，就不需要权威端。改用以 `Player.GetNetworkId()` 为键的 `Dictionary<short, int>`，让每位玩家广播自己的数值即可。

有人加入时，脚本会向所有人广播。只发一个整数时开销很小。如果状态数据较大，可以让权威端在 `OnPlayerJoined(Player player)` 中只向 `new short[] { player.GetNetworkId() }` 发送 `MSG_COUNT`。这时新玩家的世界可能还没加载完，更稳妥的做法是让新玩家从自己的 `Start` 主动请求数值。

如果玩家点得很快，可以用 `Time.time` 做防抖，把短时间内的多次点击合并到更少的消息里。如果你希望界面先响应，再等权威端确认，可以让其他客户端向权威端发出「我点了」的请求，由权威端处理并广播结果。

[事件](../events.md) 介绍了 `OnPlayerJoined`、`OnPlayerLeft` 和 `Networking.OnReceiveMessage` 委托，[网络通信](../networking.md) 进一步说明了权威端模式。
