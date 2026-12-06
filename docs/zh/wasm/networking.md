---
title: 网络通信
description: CVR WASM 脚本向其他玩家发送字节数据的方式，以及游戏批量投递消息、限制发送量和丢弃消息的规则。
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

脚本可通过 `Networking.SendMessage` 与同一脚本在其他客户端上的副本通信。字节载荷会先进入发送队列，可发给其他所有玩家，也可按网络 ID 列表指定接收者。每个网络更新周期，CVR 都会将各虚拟机队列中的消息打包成模组网络消息。每个虚拟机的持续发送速率上限为 8 KB/s，可突发发送 32 KB，队列最多容纳 256 KB，单条消息的载荷不得超过 8113 字节。

世界和道具链接器均提供这套 API，因此世界、道具和 avatar 脚本都能调用。不过在当前游戏版本中，佩戴者客户端上的 avatar 副本发出的消息无法送达该 avatar 的其他副本，原因见[消息打包与批量发送](#batching-and-flushing)。

## 模块 API [#guest-api]

模块通过 `WasmScripting.Networking` 收发消息并查询网络状态。`WasmScripting.Networking` 的接口如下。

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

载荷通常通过 [BufferWriter 和 BufferReader](api/buffer-reader-writer.md) 打包和读取。

## 宿主导入项 [#host-imports]

以下导入项均位于 `CVR` 模块，由 `NetworkingBindings` 提供，调用时均跳过 `CheckAccess`。

| 导入项 | 签名 | 说明 |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` 存放 `short` 类型的网络 ID，数组长度为 0 时广播消息。 |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | 丢弃条件见[消息大小与发送预算](#size-budget)。 |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | 当前游戏版本仅有占位实现，返回的原始句柄为 `0`，因此模块得到的 `Player` 包装对象不对应实际玩家。可用的替代方案见[权威端的选取与同步](#authority-patterns)。 |
| `Networking_get_Ping_1` | `() -> i32` | 与游戏服务器之间的连接延迟，以毫秒为单位。 |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | 在当前游戏版本中返回 0。 |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | 当前 Unix 时间戳（毫秒）减去服务器启动时间。当前游戏版本以 0 作为启动时间，因此返回的就是当前时间戳。 |

`loopback` 标志只在 WASM 模块内处理，宿主收不到该标志。

## 投递方式 [#delivery-modes]

`SendType` 枚举定义了以下投递方式。

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

宿主只区分可靠投递和不可靠投递，`Reliable` 采用可靠投递，另外两个枚举值均采用不可靠投递。完成一圈或按下按钮这类离散事件适合用 `Reliable`，频繁更新且只需保留最新值的状态适合用 `Unreliable`。如果不可靠投递的数据需要按序处理，则由脚本自行添加序号。

## 消息入队 [#sending]

`WasmNetworkManager.SendMessage` 在四种情况下会直接丢弃消息，且不会报错。客户端暂时无法发送（`TempNetworkManager.CanSendMessage()` 返回 false），载荷连同 15 字节的头部超过 8128 字节，消息入队后会使虚拟机的队列超过 262144 字节，或者指定了接收者列表，但其中的 ID 均不对应已知的远端玩家。

游戏会从接收者列表中移除发送端的客户端 ID。如果列表中的玩家超过 28 名，游戏会将接收者分组，并按组将消息副本加入队列。

## 消息打包与批量发送 [#batching-and-flushing]

`FlushMessages` 在 Unity Player Loop 的 `Initialization` 阶段运行，并按以下顺序处理每个虚拟机的发送队列。

1. 按每秒 8192 字节的速率递减已发送字节计数。
2. 等待距上次发送满 `1 / MetaPort.SystemTickRate` 秒，再处理下一批消息。
3. 检查客户端能否发送。若无法发送，则清空整个队列。
4. 将队列中相邻、投递可靠性和接收者均相同的消息打包成批次，总大小不得超过 8128 字节，其中批次头占 11 字节，每条消息的消息头各占 4 字节。
5. 检查计入本批次后的已发送字节计数。若会超过 32768 字节，则暂缓发送该批次，并停止处理本周期的队列。

游戏将虚拟机的 `NetworkId` 随批次一同发送，因此其他客户端上只有 ID 相同的虚拟机能收到该批次。`ABI_RC.Systems.WasmScripting.WasmScriptingBridge`（`Assembly-CSharp.dll`）对内容根对象的名称计算哈希值，并以此作为 ID。世界和道具的根对象在各客户端上名称相同，因此各副本的 ID 一致。

当前游戏版本中，avatar 以其所属的玩家对象为根对象。观看者客户端上的玩家对象以佩戴者的用户 ID 命名，佩戴者客户端上的玩家对象则名为 `_PLAYERLOCAL`。在佩戴者客户端上，avatar 加载时玩家对象的标签已从 `Player` 改为 `LocalPlayer`，因此计算 ID 时不会走取用用户 ID 的分支。两端使用的名称不同，导致佩戴者客户端上的副本 ID 与其余副本不同，消息投递也会受影响。

佩戴者客户端上的 avatar 脚本发出的消息会被其他客户端丢弃，也可能送达接收方自己的 avatar 脚本（如果接收方的 avatar 带有脚本）。发往佩戴者客户端上该副本的消息也无法送达。两个观看者客户端上的副本则具有相同的 ID，可以互相通信。若 avatar 功能需要联网，可将相关逻辑放在附着于 avatar 的道具中，具体做法见 [avatar 配饰切换](/wasm/examples/avatar/accessory-toggle/)示例。

## 消息接收 [#receiving]

收到批次后，接收端按 `NetworkId` 找到对应的虚拟机，将发送者解析为 `Player`，再为每条消息调用一次模块导出项 `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)`，从而在模块中触发 `Networking.OnReceiveMessage`。

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

如果接收端尚未识别发送者，就会忽略该玩家发来的消息。

## 消息大小与发送预算 [#size-budget]

`WasmNetworkManager` 使用以下常量限制发送速率、队列容量和批次大小。

| 常量 | 数值 | 用途 |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | 每个虚拟机每秒可持续发送的字节数 |
| `MaxBytesSendSpike` | 32768 | 突发发送时已发送字节计数所能达到的上限 |
| `MaxBytesQueued` | 262144 | 每个虚拟机的队列容量上限（字节） |
| `MaxBatchBytes` | 8128 | 单个批次的大小上限（字节），其中单条消息的载荷最多占 8113 字节 |

`WillMessageBeDropped(size)` 会在消息入队将导致队列溢出或 `size + 15 > 8128` 时返回 true，但不检查已发送字节计数。可通过 `NetworkCloggedPercentage()` 查看拥塞程度。该值可能超过 1，持续偏高时应减少发送。

对频繁发送的消息，尽量缩小载荷并采用不可靠投递。数据超过约 8 KB 时，将其拆成带标记的数据块，由接收端重组。若 `NetworkCloggedPercentage()` 的返回值不断上升，则跳过非必要的更新。

## 接收者列表 [#addressing]

用 `Player.GetNetworkId()` 返回的 `short` 类型网络 ID 指定接收者，玩家列表可通过 `Player.GetAllPlayers()` 或 `Player.GetRemotePlayers()` 获取。ID 列表为空或为 null 时，消息会广播给实例中的其他所有玩家。若发送者也需要收到自己发出的消息，则传入 `loopback: true`。

## 权威端的选取与同步 [#authority-patterns]

同步共享状态时，最简单的做法是由一个权威端负责写入，其余客户端只读取。对于世界，实例所有者看似适合担任权威端，但当前游戏版本的 `Networking.GetInstanceOwner()` 只有占位实现。`WasmScripting.NetworkingBindings`（`Assembly-CSharp.dll`）中的宿主函数返回原始句柄 `0`，因此模块得到的 `Player` 包装对象不对应实际玩家，`GetInstanceOwner() == LocalPlayer.PlayerObject` 在任何客户端上都不会成立。`OnInstanceOwnerChange` 也无法用于确定初始所有者，因为事件只在所有者变更时触发，脚本在首次变更前无从得知实例所有者。

可以让各客户端独立选出同一个权威端。`Player.GetAllPlayers()` 会列出远端玩家和本地玩家，且每个玩家的网络 ID 都由服务器分配，在各端一致。因此，各客户端只需选出网络 ID 最小的玩家，无须交换消息便能确定由同一名玩家担任权威端。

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

每次在本地写入状态前，先通过 `IsAuthority()` 确认当前客户端是权威端，而接收端只有在 `sender == GetAuthority()` 成立时才接受收到的状态。权威端在 `OnPlayerJoined` 中向新加入的玩家发送当前状态。在 `OnPlayerLeft` 中，离开的玩家可能仍出现在 `GetAllPlayers()` 的返回列表中，因此需要通过 `ignore` 参数将其排除。如果离开的是原权威端，网络 ID 次小的玩家就会立即通过检查，并重新广播该客户端持有的状态，使各端保持同步。

由于各客户端上的 `GetAllPlayers()` 返回顺序不同，分队或确定行动顺序时，应依据网络 ID 排序或比较，不能依据玩家在列表中的位置。[联网计数器](examples/06-networked-counter.md)、[回合制游戏](examples/world/turn-based.md)和[联网角色扮演游戏](examples/world/networked-rpg.md)均提供了完整实现。

道具本身有明确的所有者，可直接由生成者担任权威端。发送前检查 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`，接收时则将发送者与 `Prop.GetCurrentProp().GetSpawner()` 的返回值比较。

另一种做法是让玩家各自只写入自己的状态。这种方式开销较小，但容易出现竞态，因此消息应携带时间戳或序号。也可以对每个离散操作使用可靠投递，再由各客户端分别应用收到的操作。

无论采用哪种同步方式，道具和 avatar 脚本都会在加载了相应内容的所有客户端上运行。若道具只允许生成者发送消息，先检查 `WasmUtils.GetOwnerContext()` 的返回值。当前游戏版本中的 avatar 脚本调用该方法会得到 `None`，因此应比较 `Avatar.GetCurrentAvatar().GetWearer()` 和 `LocalPlayer.PlayerObject` 来判断本地玩家是否为佩戴者。

## 道具的网络通信 [#props]

在当前游戏版本中，道具与世界的虚拟机共用 `WasmScripting.WasmNetworkManager` 的通信逻辑和常量，道具没有专用的通信流程。由于导入项均不执行访问检查，生成者和观看者客户端上的每个副本都能发送消息。

| 项目 | 当前游戏版本中的行为 |
| --- | --- |
| 发送预算 | 预算按虚拟机计算，每个已加载的道具实例各有一份。持续发送速率上限为每秒 8192 字节，突发上限为 32768 字节，队列容量上限为 262144 字节，单条消息的载荷最多为 8113 字节。 |
| 消息接收方 | 其他客户端上同一道具实例的副本。批次携带虚拟机的 `NetworkId`，即内容根对象名称的哈希值。 |
| 后加入的玩家 | 宿主不保留或重放历史消息，因此较晚加载的副本只能收到加载后发出的消息。可在 `Start` 中向生成者请求当前状态。 |
| 道具移动 | 游戏内置的道具同步由独立系统处理，不经过 `WasmNetworkManager`，也不消耗上述预算。目前尚未确认仅靠脚本移动根对象时能否同步。有创作者报告，道具同时在生成者客户端上运行 `CVRParameterStream` 时可以同步，依赖这一行为前应先实测。 |
| 消息丢弃 | 客户端无法发送、消息超过 8113 字节、队列将超过 262144 字节，或列表中的玩家 ID 仅包含发送者自己的 ID 或未知 ID 时，`SendMessage` 会直接返回，不报错。连接断开时，游戏会清空队列。 |

由于所有副本都能发送消息，发送由权威端管理的状态前须检查 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`，接收时则须将发送者与 `Prop.GetCurrentProp().GetSpawner()` 的返回值比较。[掷骰子](examples/prop/dice-roller.md)示例演示了这两项检查。

## 源码索引 [#source]

| 源码 | 内容 |
| --- | --- |
| `NetworkingBindings` | 宿主导入项 |
| `WasmNetworkManager` | 发送队列、消息打包、发送预算和接收流程 |
| `SendType` | 投递方式 |
| `WasmScripting.Networking` | 模块 API |

## 相关文档 [#related]

[BufferWriter 和 BufferReader](api/buffer-reader-writer.md)说明如何打包载荷。权威端交接用到的 `OnPlayerJoined` 和 `OnPlayerLeft` 见[事件](events.md)，各项预算汇总见[限制](limits.md)。
