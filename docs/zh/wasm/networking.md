---
title: 网络通信
description: 介绍 CVR WASM 脚本如何向其他玩家发送字节消息，以及游戏如何批量发送消息、限制流量和丢弃消息。
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

用 `Networking.SendMessage` 可以和同一脚本在其他客户端上的副本通信。你可以把字节载荷加入发送队列，发给其他所有玩家，也可以按玩家的网络 ID 指定接收者。每个网络更新周期，CVR 都会把各虚拟机队列里的消息打包成模组网络消息。每台虚拟机的持续发送速率为 8 KB/s，突发上限为 32 KB，队列上限为 256 KB，单条消息的载荷最多为 8113 字节。

两个链接器都提供这套 API，世界、道具和角色都能调用。当前游戏版本中，角色佩戴者客户端上的副本发出的消息无法到达同一角色的其他副本。详见[批量发送](#batching-and-flushing)。

## 模块 API

模块端的接口是 `WasmScripting.Networking`（`WasmScripting.Networking`）。

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static Player GetInstanceOwner();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
```

通常用 [BufferWriter 和 BufferReader](api/buffer-reader-writer.md) 打包和读取载荷。

## 宿主导入项

这些导入项都在 `CVR` 模块中，由 `NetworkingBindings` 提供，均不调用 `CheckAccess`。

| 导入项 | 签名 | 说明 |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` 是由 `short` 类型的网络 ID 组成的数组，长度为 0 时广播 |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | 参见[字节数限制](#size-budget) |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | 当前版本中的占位函数。它返回原始句柄 `0`，模块拿到的 `Player` 包装对象不对应任何实际玩家。可用的做法见[权威端的选取与同步](#authority-patterns) |
| `Networking_get_Ping_1` | `() -> i32` | 到游戏服务器的连接延迟，单位为毫秒 |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | 当前版本中返回 0 |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | 当前 Unix 时间戳（毫秒）减去启动时间。当前版本中结果就是当前时间戳 |

`loopback` 标志由 WASM 模块内部处理，不会传给宿主。

## 投递方式

投递方式由 `SendType` 枚举定义。

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

宿主只区分可靠投递和不可靠投递。`Reliable` 使用可靠投递，其余两种方式都使用不可靠投递。跑完一圈、按下按钮这类独立事件用 `Reliable`，频繁更新且只关心最新值的状态用 `Unreliable`。如果不可靠投递的数据有顺序要求，你需要自行添加序号。

## 发送消息

有四种情况下，`WasmNetworkManager.SendMessage` 会直接丢弃消息且不报错。客户端暂时无法发送（`TempNetworkManager.CanSendMessage()` 返回 false），载荷加上 15 字节的头部后超过 8128 字节，加入消息后虚拟机队列会超过 262144 字节，或者你指定了接收者列表，但其中没有任何 ID 对应已知的远程玩家。

游戏会从接收者列表中移除你自己的客户端 ID。如果列表中有超过 28 名玩家，游戏会将接收者分组，并为每组将一份消息副本加入队列。

## 批量发送

`FlushMessages` 在 Unity Player Loop的 `Initialization` 阶段运行，按以下顺序处理各虚拟机的发送队列。

1. 每秒从已发送字节计数中扣除 8192 字节。
2. 等到下一次批量发送时间，即距上一次发送 `1 / MetaPort.SystemTickRate` 秒。
3. 如果客户端无法发送，清空整个队列。
4. 把队列中连续且可靠性设置、接收者都相同的消息打包成一个批次，总大小不超过 8128 字节。批次头占 11 字节，每条消息另有 4 字节的消息头。
5. 如果计入这个批次后，已发送字节计数会超过 32768 字节，就暂缓发送这批消息，并停止处理本周期的队列。

每个批次都带有虚拟机的 `NetworkId`，只会投递给其他客户端上具有相同 ID 的虚拟机。这个 ID 是内容根对象名称的哈希值，由 `ABI_RC.Systems.WasmScripting.WasmScriptingBridge`（`Assembly-CSharp.dll`）计算。世界和道具的根对象在各客户端上同名，因此各副本的 ID 一致。

当前游戏版本中，同一角色的副本不一定有相同的 ID。角色的根对象是它所属的玩家对象。在其他客户端上，这个对象以佩戴者的用户 ID 命名。在佩戴者自己的客户端上，它叫 `_PLAYERLOCAL`。等到角色加载时，它的标签已经从 `Player` 改为 `LocalPlayer`，因此计算 ID 时不会走使用用户 ID 的分支。这样一来，佩戴者客户端上的角色副本就有了一个与其余副本不同的 ID。佩戴者的角色发出的消息会被其他客户端丢弃，也可能被接收者自己的角色脚本收到（如果该角色有脚本）。发给佩戴者客户端上该副本的消息也无法送达。两个观看者客户端上的副本具有相同的 ID，可以互相通信。如果角色功能需要联网，把负责通信的逻辑放到附着在角色上的道具里，做法见[切换配饰](/wasm/examples/avatar/accessory-toggle/)示例。

## 接收消息

在接收端，游戏按 `NetworkId` 查找虚拟机，把发送者解析为 `Player`，再对每条消息调用一次模块导出项 `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)`。该导出项会在模块内触发 `Networking.OnReceiveMessage`。

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

如果接收端还不认识发送消息的玩家，就会忽略这条消息。

## 字节数限制

`WasmNetworkManager` 中定义了以下常量。

| 常量 | 值 | 含义 |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | 每台虚拟机的持续发送速率，单位为字节每秒 |
| `MaxBytesSendSpike` | 32768 | 已发送字节计数的突发上限 |
| `MaxBytesQueued` | 262144 | 每台虚拟机的队列上限 |
| `MaxBatchBytes` | 8128 | 批次大小上限，单条消息的载荷最多为 8113 字节 |

`WillMessageBeDropped(size)` 在队列将溢出或满足 `size + 15 > 8128` 时返回 true。它不检查已发送字节计数。你可以用 `NetworkCloggedPercentage()` 查看拥塞程度，数值持续偏高时就减少发送。返回值可以超过 1。

频繁发送的消息尽量做小，并采用不可靠投递。超过约 8 KB 的数据要拆成带标记的分块，由接收端重组。`NetworkCloggedPercentage()` 的返回值持续上升时，跳过不必要的更新。

## 指定接收者

用 `Player.GetNetworkId()` 返回的 `short` 类型网络 ID 指定玩家。你可以通过 `Player.GetAllPlayers()` 或 `Player.GetRemotePlayers()` 枚举玩家。ID 列表为空或为 null 时，消息会广播给实例中的其他所有玩家。如果你希望发送者也收到自己的消息，传入 `loopback: true`。

## 权威端的选取与同步

最简单的做法是让一个权威端写入共享状态，其他客户端只读取。在世界里，实例所有者看起来是个合适的人选，但 `Networking.GetInstanceOwner()` 在当前游戏版本中只是占位函数。`WasmScripting.NetworkingBindings`（`Assembly-CSharp.dll`）里的宿主函数返回原始句柄 `0`，模块拿到的 `Player` 包装对象不对应实际玩家。因此，`GetInstanceOwner() == LocalPlayer.PlayerObject` 在任何客户端上都不会成立。`OnInstanceOwnerChange` 也无法解决这个问题。它只在所有者发生变化时触发，在此之前脚本无从得知谁是所有者。

你可以让每个客户端独立选出同一个权威端。`Player.GetAllPlayers()` 会列出远程玩家和本地玩家。网络 ID 由服务器分配，在各客户端上都相同。让网络 ID 最小的玩家担任权威端，各客户端无需互发消息就能得出相同的结果。

```csharp
static Player GetAuthority(Player ignore = null)
{
    Player best = null;
    foreach (Player p in Player.GetAllPlayers())
    {
        if (p == null || p == ignore) continue;
        if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
    }
    return best;
}

static bool IsAuthority(Player ignore = null)
{
    Player authority = GetAuthority(ignore);
    Player me = LocalPlayer.PlayerObject;
    return authority != null && me != null && authority == me;
}

public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }
```

在本地写入状态前先检查 `IsAuthority()`，接收端则只在 `sender == GetAuthority()` 成立时接受状态。权威端在 `OnPlayerJoined` 中把当前状态发给新玩家。在 `OnPlayerLeft` 中，离开的玩家可能还在 `GetAllPlayers()` 的返回列表里，所以要通过 `ignore` 参数排除该玩家。如果离开的是原权威端，网络 ID 次小的玩家就能立刻通过检查并重新广播自己持有的状态，让所有客户端保持同步。`GetAllPlayers()` 在各客户端上的返回顺序可能不同。分队或决定行动顺序时，用网络 ID 排序或比较，别用玩家在列表中的位置。[联网计数器](examples/06-networked-counter.md)、[回合制游戏](examples/world/turn-based.md)和[联网角色扮演游戏](examples/world/networked-rpg.md)示例都完整实现了这种做法。

道具可以直接让生成者担任权威端。发送前检查 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`，接收时将发送者与 `Prop.GetCurrentProp().GetSpawner()` 的返回值比较。

第二种做法是让每个玩家只写入自己的状态。这样开销小，但容易出现竞态，所以要带上时间戳或序号。第三种做法是可靠地发送每个独立操作，再由各客户端自行执行。

无论用哪种做法，道具和角色脚本都会在加载了该内容的所有客户端上运行。如果道具只允许生成者发送消息，先检查 `WasmUtils.GetOwnerContext()`。在当前游戏版本中，角色脚本调用它会得到 `None`，所以要比较 `Avatar.GetCurrentAvatar().GetWearer()` 和 `LocalPlayer.PlayerObject`。

## 道具

在当前游戏版本中，道具没有专用的网络通信流程。道具和世界的虚拟机都使用 `WasmScripting.WasmNetworkManager` 的同一套代码和常量。导入项均不做访问检查，所以生成者和每个观看者客户端上的副本都能发送消息。

| 问题 | 当前游戏版本的行为 |
| --- | --- |
| 字节数限制 | 按虚拟机计算，即每个已加载的道具实例各有一份额度。持续发送速率为每秒 8192 字节，突发上限为 32768 字节，队列上限为 262144 字节，单条消息最多 8113 字节 |
| 谁能收到消息 | 其他客户端上同一道具实例的副本。批次中携带虚拟机的 `NetworkId`，它是内容根对象名称的哈希值 |
| 后加入的玩家 | 宿主不保留消息历史，因此后加载的副本只能收到加载后发出的消息。你可以在 `Start` 中向生成者请求当前状态 |
| 移动道具 | 游戏自带的道具同步使用独立系统，不经过 `WasmNetworkManager`，也不占这里的额度。仅用脚本移动根对象时能否同步，目前还未确认。有创作者报告，道具同时在生成者客户端上运行 `CVRParameterStream` 时可以同步。依赖这一行为前请先实测 |
| 丢弃消息时不报错 | 客户端无法发送、消息超过 8113 字节、队列将超过 262144 字节，或列表中所有玩家 ID 都是你自己的或未知的，`SendMessage` 都会直接返回且不报错。断开连接时会清空队列 |

所有副本都能发送，因此发送权威状态前要检查 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`，接收时也要将发送者与 `Prop.GetCurrentProp().GetSpawner()` 的返回值比较。[掷骰子](examples/prop/dice-roller.md)示例用了这两项检查。

## 源码

| 来源 | 内容 |
| --- | --- |
| `NetworkingBindings` | 宿主导入项 |
| `WasmNetworkManager` | 队列、批处理、字节数限制和接收流程 |
| `SendType` | 投递方式 |
| `WasmScripting.Networking` | 模块 API |

## 相关页面

[BufferWriter 和 BufferReader](api/buffer-reader-writer.md)介绍怎样打包载荷。[事件](events.md)列出了权威端交接所用的 `OnPlayerJoined` 和 `OnPlayerLeft`。[限制](limits.md)汇总了各项额度。
