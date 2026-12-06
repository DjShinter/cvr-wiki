---
title: "06：联网计数器"
description: 同一实例中的玩家共用一个计数器，由网络 ID 最小的玩家担任权威端，以 Reliable 方式发送更新，并用 BufferWriter 和 BufferReader 编解码消息。
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

此示例在点击计数器的基础上加入了网络同步，让同一实例中的所有玩家共用一个计数值。只有权威端负责修改并广播 `count`，其余客户端则应用该玩家通过 `Reliable` 发来的更新。脚本使用 `Networking.SendMessage` 和 `Networking.OnReceiveMessage` 收发消息，通过 `BufferWriter` 和 `BufferReader` 打包和读取数据，并在 `OnPlayerLeft` 中处理权威端交接。

## 场景设置（世界上下文） [#scene-setup-world-context]

参照 [02：点击计数器](02-click-counter.md) 搭建场景，放置一个 Canvas、一到两个 Button，以及用于显示计数的 `TextMeshProUGUI`。将按钮绑定到 `OnClicked` 和 `OnResetClicked`，并用 `NetworkedCounter` 组件替换 `ClickCounter`。

## 代码 [#code]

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

此示例对应的源文件是 `examples/06_NetworkedCounter.cs`。

## 权威端的选取与同步 [#the-authority-pattern]

联网脚本中有两类问题尤其棘手。一是所有客户端都能修改状态，写入可能相互冲突，导致各端状态不一致，或让结果取决于哪次写入最后发生。二是非权威端发出无关的广播，其他客户端却将其当作有效更新。

为避免这两类问题，脚本只允许一个客户端写入状态。`Networking.GetInstanceOwner()` 看起来适合用来确定权威端，但它在当前游戏版本中仍是占位实现，返回的并非有效玩家，因此在任何客户端上，返回值都不会等于 `LocalPlayer.PlayerObject`。脚本改为让各客户端独立选取权威端：`GetAuthority` 遍历 `Player.GetAllPlayers()` 返回的玩家列表，其中既有远端玩家，也有本地玩家，并选出网络 ID 最小的一位。网络 ID 由服务器分配，在各端一致，因此无需交换消息，各端也能选出同一位玩家。各端的列表顺序可能不同，所以脚本按 ID 比较。

脚本在以下四处依赖权威端判断。

1. 限制本地写入：`OnClicked` 和 `OnResetClicked` 只有在 `IsAuthority()` 为真时才继续执行，因此其他客户端上的按钮点击不会生效。
2. 校验收到的消息：如果 `sender` 与 `GetAuthority()` 返回的玩家不是同一位，`HandleMessage` 就会丢弃该消息。
3. 向新加入的玩家同步计数：权威端在 `OnPlayerJoined` 中广播当前计数，让刚加入的玩家取得该值。
4. 在权威端交接时重新同步：处理 `OnPlayerLeft` 时，离开的玩家可能仍在列表中，因此调用 `IsAuthority(player)` 时将该玩家作为 `ignore` 传入。接任的客户端会立即重新广播，使各端与新权威端的计数一致。

## BufferWriter 与 BufferReader 序列化 [#serialization-with-bufferwriter-and-bufferreader]

消息采用以下传输格式。

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` 从共享数组池租用底层数组，并通过 `using var` 声明在消息发出后归还数组。`Networking.SendMessage(BufferWriter, ...)` 只发送已写入的字节，也就是 `writer.Span` 中的数据。接收端的 `BufferReader` 是 `ref struct`，可直接读取宿主传入的 `Span<byte>`，无需复制数据。打包格式详见 [BufferReader 与 BufferWriter](../api/buffer-reader-writer.md)。

消息标签占一个字节，便于扩展协议，同时保持与现有解析器兼容。以后可以为新消息定义 `MSG_RESET = 2`、`MSG_SNAPSHOT = 3` 等标签，处理函数会忽略未识别的标签。

## SendType 的选择 [#sendtype-choice]

每次点击按钮都是独立的事件，因此使用 `SendType.Reliable`，确保各客户端按顺序收到每一次更新。对于逐帧发送位置等连续数据流，则使用 `SendType.Unreliable` 或 `SendType.UnreliableSequenced`。

## 权限模型 [#permission-model]

世界脚本和道具脚本均可调用 `Networking.SendMessage`、`Networking.OnReceiveMessage`、`Player.GetAllPlayers`、`Player.GetNetworkId` 和 `LocalPlayer.PlayerObject`，这些成员都不执行访问检查。发送流量按虚拟机分别限流，具体限额、发送类型和寻址方式见 [网络通信](../networking.md)。

## 扩展用法 [#extending-it]

如果要为每位玩家分别计数，可以用 `Player.GetNetworkId()` 作为 `Dictionary<short, int>` 的键，让各玩家广播各自的计数，无需选取权威端。

新玩家加入时，脚本会向所有玩家广播，仅发送一个整数时开销很小。如果要同步的状态数据较大，可以让权威端在 `OnPlayerJoined(Player player)` 中将 `new short[] { player.GetNetworkId() }` 作为收件人列表，只向新玩家发送 `MSG_COUNT`。此时新玩家客户端上的世界可能仍在加载，因此更可靠的做法是由该客户端在自身的 `Start` 中主动请求计数。

如果玩家连续快速点击，可以利用 `Time.time` 做防抖，将多次点击合并发送，减少消息数量。要让界面在权威端确认之前先响应，可让其他客户端向权威端发送点击请求，由权威端应用该操作后广播结果。

`OnPlayerJoined`、`OnPlayerLeft` 和 `Networking.OnReceiveMessage` 委托的用法见 [事件](../events.md)，权威端的选取与同步机制详见 [网络通信](../networking.md)。
