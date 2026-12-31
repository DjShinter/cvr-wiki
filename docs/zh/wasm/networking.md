---
title: 网络通信
description: 在其他玩家客户端上的世界、道具或 avatar 脚本副本之间发送字节消息，包括接收者、可靠与不可靠投递、大小和速率限制、权威端的选取、后加入的玩家及接收数据的校验。
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "435f8db0950c"
---

实例中的每个玩家都运行各自的脚本副本，脚本修改的状态不会自动同步。`Networking.SendMessage` 可以将本地副本中的字节数据发送给其他玩家客户端上的同一脚本，`Networking.OnReceiveMessage` 则将其他副本发来的消息交给本地副本处理。发送哪些数据、各部分状态由谁管理，以及如何向后加入的玩家同步状态，都由脚本自行决定。这套机制在世界、道具和 avatar 中的用法相同，无须额外权限，但 avatar 存在一个特殊问题，见 [avatar 脚本](#avatar-scripts)。

## API [#the-api]

游戏中的网络通信成员是 `CVR.Networking` 的静态成员，`SendType` 也位于 `CVR` 命名空间中。而 Unity 编译脚本时使用的 CCK API 副本将这两个类型都放在 `WasmScripting` 中。因此，在联网脚本开头加入 `using CVR;` 和 `using WasmScripting;`，引用这两个类型时避免写出完整的命名空间。

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
public static Player GetInstanceOwner();

public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

| 成员 | 作用 |
| --- | --- |
| `SendMessage` | 将发往其他副本的字节数据加入队列。`BufferWriter` 重载会发送目前已经写入的数据。该方法没有返回值，消息被丢弃时也不会抛出异常。 |
| `OnReceiveMessage` | 每收到一条消息就调用一次，同时传入发送消息的玩家。 |
| `WillMessageBeDropped(size)` | 大小为 `size` 字节的消息超出单条大小限制，或此时入队会导致队列溢出时，返回 `true`。 |
| `NetworkCloggedPercentage()` | 突发发送预算的已使用比例，取值为 0 到 1。 |
| `Ping` | 本地客户端与游戏服务器之间的延迟（毫秒）。 |
| `GetServerStartTime()` | 当前游戏版本中返回 0。 |
| `GetServerUptime()` | 当前游戏版本中返回各玩家本地时钟上的 Unix 时间（毫秒），因此各端并不共用同一个时钟。 |
| `GetInstanceOwner()` | 当前游戏版本中为占位实现，返回的对象不对应实际玩家。见[权威端的选取与同步](#authority-patterns)。 |

使用 [BufferWriter 和 BufferReader](api/buffer-reader-writer.md) 打包和读取消息载荷。`BufferWriter.Position` 表示已写入的字节数，`Length` 则表示底层缓冲区的大小，通常比实际写入的字节数大。因此，应使用 `Position` 获取消息的大小。

## 消息收发 [#sending-and-receiving]

在 `Start` 中订阅事件，在 `OnDestroy` 中取消订阅。每条消息都以一个标签字节开头，方便接收方判断后续数据的含义。

```csharp
const byte MsgScore = 1;

void Start()  { Networking.OnReceiveMessage += OnMessage; }
void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

void SendScore(int score)
{
    using var w = new BufferWriter(8);
    w.Write(MsgScore);
    w.Write(score);
    Networking.SendMessage(w, null, SendType.Reliable);
}

void OnMessage(Player sender, Span<byte> message)
{
    var r = new BufferReader(message);
    if (r.Remaining < 5) return;
    r.Read(out byte tag);
    if (tag != MsgScore) return;
    r.Read(out int score);
    Debug.Log("[Score] " + sender.GetUsername() + " sent " + score);
}
```

`OnReceiveMessage` 是整个内容共用的消息通道。世界中订阅该事件的每个脚本行为都会收到发往该世界的所有消息，这也是需要标签字节的另一个原因。道具或 avatar 各自拥有独立于世界的消息通道。

`message` 所引用的内存会在处理方法返回时释放，因此只在该方法执行期间有效。当场读取所需数据，或通过 `message.ToArray()` 保留副本。如果处理方法抛出异常，游戏会捕获并记录异常，跳过该条消息的其他处理方法。若本地客户端尚未识别发送者，该玩家发来的消息会在交给脚本之前被丢弃。

## 消息接收者 [#who-receives-a-message]

消息发往实例中其他客户端上的同一内容。世界脚本的消息发往其他客户端上的世界脚本，道具脚本的消息则发往同一次生成的道具的各个副本。同一种道具生成两次后，两者彼此独立，无法收到对方的消息。

| `playerIds` | 接收者 |
| --- | --- |
| `null` 或空数组 | 实例中已加载该内容且正在运行其脚本的其他所有玩家。 |
| 通过 `Player.GetNetworkId()` 获取的网络 ID | 仅发给指定玩家。游戏会先移除本地玩家的 ID 和不在实例中的玩家的 ID，若列表为空则丢弃消息。超过 28 个 ID 时，消息会拆成多个副本发送，每个副本都计入发送预算。 |

如果某个客户端的 Scripts 内容过滤器移除了 avatar 或道具上的脚本，该端便没有对应的脚本副本，因而收不到消息（见[脚本的执行者](runtime-lifecycle.md#who-runs-your-code)）。制作道具或 avatar 时，应确保即使没有脚本，外观和功能也能保持在可接受的程度。

本地副本只有在传入 `loopback: true` 时才会收到自己发出的消息。启用回环投递后，`SendMessage` 会直接调用本地的消息处理方法，发送者为 `LocalPlayer.PlayerObject`。即使消息对所有其他接收者都被丢弃，本地仍会收到。

## 可靠与不可靠投递 [#reliable-or-unreliable]

| `SendType` | 当前游戏版本中的投递方式 |
| --- | --- |
| `Reliable` | 采用游戏的可靠投递机制。适用于必须送达的事件和状态，如按下按钮、回合结果以及需要同步给新加入玩家的状态。 |
| `Unreliable` | 采用不可靠投递，消息可能丢失。适用于频繁更新且新值会替代旧值的数据，如每秒发送多次的位置信息。 |
| `UnreliableSequenced` | 发送方式与 `Unreliable` 完全相同，游戏不会保证消息顺序。 |

如果不可靠投递的数据有顺序要求，在每条消息中加入一个计数值作为序号，收到早于已有数据的消息时直接忽略。

## 消息大小与速率限制 [#size-and-rate-limits]

每个已加载的内容副本都有独立的发送预算，世界、每个生成的道具和每个 avatar 均是如此。

| 限制项 | 值 | 超限后的表现 |
| --- | --- | --- |
| 消息大小 | 载荷为 8113 字节 | 调用 `SendMessage` 时丢弃消息，不报错，也不记录日志。 |
| 持续发送速率 | 每秒 8 KB | 消息在队列中等待，直到重新获得发送额度。 |
| 突发发送预算 | 32 KB | 同样暂停发送，直到额度得到补充。 |
| 队列容量 | 256 KB | 调用 `SendMessage` 时直接丢弃新消息，不作提示。 |

等待发送的消息会保留原有顺序，因此频繁更新的消息积压后，也会延误排在后面的可靠事件。`WillMessageBeDropped(size)` 可以提前判断表中第一项和最后一项是否超限，但无法判断突发发送预算是否用完。此时可查看 `NetworkCloggedPercentage()`，返回值较高时跳过非必要的更新。断开连接或内容卸载时，队列也会被清空。

频繁发送的消息应尽量小，并采用不可靠投递。只在状态发生变化时发送，避免每帧发送。超过约 8 KB 的数据应拆成带编号的数据块，由接收端重新组装。

## 消息打包与批量发送 [#batching-and-flushing]

`SendMessage` 只负责将消息加入队列。游戏在每个网络更新周期（通常每秒 40 次，除非实例采用其他频率）发送队列中的消息。投递方式和接收者相同的连续消息会被打包成最大约 8 KB 的批次。每条消息增加 4 字节额外开销，每个批次增加 11 字节，也计入发送预算。

每个批次都发往其他客户端上的同一内容，游戏根据内容根对象的名称进行匹配。世界和道具在各客户端上的根对象名称一致，因此各副本能够互相通信。

### avatar 脚本 [#avatar-scripts]

当前游戏版本中，avatar 的各副本无法通过这种方式正确匹配。avatar 位于佩戴者的玩家对象之下，其他客户端以佩戴者的用户 ID 命名该对象，而佩戴者客户端将其命名为 `_PLAYERLOCAL`。因此，佩戴者客户端上的副本与其他所有副本的通信地址都不同。佩戴者的 avatar 发出的消息始终无法送达该 avatar 的其他副本，发往佩戴者副本的消息也无法到达。两个观看者客户端上的副本则共用同一个地址，可以互相通信。

各客户端都以相同的名称命名自己的本地玩家对象，因此佩戴者副本发出的消息实际上会在其他客户端上送达接收者自己佩戴的 avatar（前提是该 avatar 含有脚本），即使双方使用的是不同的 avatar。因此，订阅了 `OnReceiveMessage` 的 avatar 脚本可能收到其他玩家的 avatar 发来的消息。每条 avatar 消息都应以该 avatar 专用的标签开头，检查消息长度，并忽略无法识别的消息。如果 avatar 功能需要联网，可以把相关逻辑放在由该 avatar 生成的道具中，具体做法见 [avatar 配饰切换](/wasm/examples/avatar/accessory-toggle/)示例。

## 权威端的选取与同步 [#authority-patterns]

对于共享状态，最容易实现的方式是由一个权威端负责写入，其余各端只读取。世界中通常会考虑让实例所有者担任权威端，但当前游戏版本的 `Networking.GetInstanceOwner()` 返回的对象不对应实际玩家，因此 `GetInstanceOwner() == LocalPlayer.PlayerObject` 在所有客户端上都为 false。`OnInstanceOwnerChange` 也无法解决这一问题，因为此事件仅在所有者变化时触发，变化之前脚本无法获知所有者是谁。

可行的方式是让各客户端独立选出同一权威端。`Player.GetAllPlayers()` 会列出所有远端玩家和本地玩家，而网络 ID 由服务器分配，在各客户端上取值一致。选择网络 ID 最小的玩家，即可让所有客户端达成一致，无须发送任何消息。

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

public void OnPlayerJoined(Player player) { if (IsAuthority()) SendState(new short[] { player.GetNetworkId() }); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) SendState(null); }
```

每次写入状态前都应通过 `IsAuthority()` 检查是否有权写入，接收端则仅在 `sender == GetAuthority()` 时接受状态。在 `OnPlayerLeft` 中，即将离开的玩家可能还在列表内，因此需将该玩家作为 `ignore` 传入。如果离开的是权威端，网络 ID 次小的玩家会立即通过检查，并发送已有状态，从而让各端继续保持一致。`GetAllPlayers()` 返回的列表在各客户端上的顺序不同，因此分配队伍、确定回合顺序等角色时，不能依据玩家在列表中的位置，应按网络 ID 排序或比较。

| 内容 | 权威端的选择 | 检查方法 |
| --- | --- | --- |
| 世界 | 网络 ID 最小的玩家 | 使用上面的辅助方法。 |
| 道具 | 道具的生成者 | 在生成者客户端上检查 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`，收到消息时比较 `sender` 与 `Prop.GetCurrentProp().GetSpawner()`。 |
| avatar | 佩戴者，但需注意上文提到的 avatar 通信问题 | 当前游戏版本中，avatar 的 `WasmUtils.GetOwnerContext()` 返回 `None`，因此应比较 `Avatar.GetCurrentAvatar().GetWearer()` 与 `LocalPlayer.PlayerObject`。 |

另外两种方式更适合部分状态。如果每位玩家只写入自己的数据项（例如自己的分数或座位），就无须设置权威端。每位玩家发送各自的值，接收端只接受由数据项所属玩家发来的更新。如果玩家发送的是离散操作（如「加一分」），则通过可靠投递将操作发给权威端，由权威端按到达顺序执行，再将结果发回。页面末尾的示例采用了这一方式。

## 后加入的玩家 [#late-joiners]

历史消息不会重放。后加入的客户端或较晚加载的道具副本只能收到加载完成后发出的消息，发往接收端尚未加载的内容的消息会被丢弃。因此，有新玩家加入时，需要有一端负责发送当前状态。

在世界中，权威端可在 `OnPlayerJoined` 中发送状态。有玩家加入时，实例中已有的所有客户端都会执行该事件，具体做法见上面的辅助方法。新玩家客户端上的道具副本往往在加入实例后过一会儿才加载，此时已错过该事件。因此，可让较晚加载的副本主动请求状态，在 `Start` 中向生成者发送请求，再由生成者向请求方回复。下方的道具示例采用了这种方式。

## 接收数据的校验 [#checking-what-you-receive]

实例中任何已加载该内容的玩家都可以向其发送任意字节数据，因此必须校验每条收到的消息。

| 检查项 | 原因 |
| --- | --- |
| 发送者 | 只接受权威端或生成者发来的共享状态。对于玩家自己的数据项，只接受对应玩家发来的更新。 |
| 消息长度和标签 | 消息长度不足时，`BufferReader` 会抛出 `IndexOutOfRangeException`（"Cannot read 4 byte(s) at position 1; only 0 byte(s) remain."）。读取前检查 `Remaining`，或用 `try`/`catch (Exception)` 包裹读取操作。 |
| 每个数据值 | 将数值限制在实际使用的范围内，拒绝越过数组范围的索引。根据消息中的数量分配数组或字符串时，务必设置上限。 |
| 消息允许执行的操作 | 不要让消息给发送者赋予任何其原本无权获得的东西。 |

## 测试 [#testing]

通过 Build & Test 运行的世界处于离线状态。游戏会在加载世界前断开连接，将玩家放入本地测试实例（实例详情显示 "You are currently in a local test instance."）。其他玩家无法加入，发出的消息也不会离开本地客户端。因此，应在上传后的世界中测试网络通信。

使用两个客户端加入同一实例，第二个客户端使用另一个账号。每次收发消息时都在日志中记录发送者的网络 ID（`sender.GetNetworkId()`），然后测试容易导致联网脚本出问题的情况，包括状态变化后有玩家加入、权威端离开、第二个客户端加入前已生成道具，以及 avatar 脚本能否与佩戴者客户端上的副本通信。

## 示例 [#examples]

这个世界脚本维护一个共享分数。任何玩家都可以按下按钮，由权威端处理变化并将新分数发送给所有玩家，为新加入的玩家同步状态，并在离开时完成权威端交接。

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// World script. One authority (the player with the lowest network ID) owns the score.
// Anyone can ask it to add a point; it applies the change and sends the new score to everyone.
public partial class SharedScore : WasmBehaviour
{
    const byte MsgScore = 1;      // authority -> everyone: the current score
    const byte MsgAddPoint = 2;   // anyone -> authority: please add a point

    int score;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a button.
    [ExternallyVisible]
    public void AddPoint()
    {
        if (IsAuthority())
        {
            score++;
            SendScore(null);
            return;
        }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgAddPoint);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // The authority catches newcomers up. In OnPlayerLeft the leaving player can
    // still be listed, so ignore them: if they were the authority, the next one
    // takes over and sends what it has.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) SendScore(new short[] { player.GetNetworkId() });
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) SendScore(null);
    }

    void SendScore(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgScore);
        w.Write(score);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MsgScore:
                // Only the authority may set the score, and the message must be complete.
                if (sender != GetAuthority() || r.Remaining != 4) return;
                r.Read(out int value);
                if (value >= 0) score = value;
                break;
            case MsgAddPoint:
                if (!IsAuthority() || r.Remaining != 0) return;
                score++;
                SendScore(null);
                break;
        }
    }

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
}
```

这个道具脚本让生成者在多个子对象之间切换。只有生成者客户端上的副本会修改状态，较晚加载的副本则主动向生成者请求状态。

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// Prop script. The spawner decides which variant (a child object) is shown. A copy
// that loads late asks the spawner, because nothing sent before it loaded is replayed.
public partial class PropVariant : WasmBehaviour
{
    const byte MsgState = 1;    // spawner -> others: the variant index
    const byte MsgRequest = 2;  // late copy -> spawner: please send the state

    public GameObject[] variants; // children of this prop

    int index;
    bool isSpawner;

    void Start()
    {
        isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += OnMessage;
        Apply();
        if (!isSpawner) AskSpawner();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a CVRInteractable on the prop. Only the spawner's click changes it.
    [ExternallyVisible]
    public void NextVariant()
    {
        if (!isSpawner || variants == null || variants.Length == 0) return;
        index = (index + 1) % variants.Length;
        Apply();
        SendState(null);
    }

    void AskSpawner()
    {
        Player spawner = Prop.GetCurrentProp().GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgRequest);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    void SendState(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgState);
        w.Write(index);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag == MsgRequest && isSpawner && sender != null)
        {
            SendState(new short[] { sender.GetNetworkId() });
        }
        else if (tag == MsgState && !isSpawner && r.Remaining == 4)
        {
            Player spawner = Prop.GetCurrentProp().GetSpawner();
            if (spawner == null || sender != spawner) return;
            r.Read(out int value);
            if (variants != null && value >= 0 && value < variants.Length)
            {
                index = value;
                Apply();
            }
        }
    }

    void Apply()
    {
        if (variants == null) return;
        for (int i = 0; i < variants.Length; i++)
            if (variants[i] != null) variants[i].SetActive(i == index);
    }
}
```

[联网计数器](examples/06-networked-counter.md)、[回合制游戏](examples/world/turn-based.md)、[联网角色扮演游戏](examples/world/networked-rpg.md)和[掷骰子](examples/prop/dice-roller.md)示例在规模更大的脚本中采用了相同的方式。

## 相关页面 [#related]

[BufferWriter 和 BufferReader](api/buffer-reader-writer.md)介绍数据打包，[事件](events.md)列出 `OnPlayerJoined` 和 `OnPlayerLeft`，[道具脚本指南](prop-scripting.md)说明生成者和道具其他副本的关系，[限制](limits.md)集中列出各项预算。
