---
title: 联网角色扮演游戏
description: 在世界中运行的多人 RPG，由网络 ID 最小的玩家管理队伍，队员可以获得经验值、升级并通过同步的快照查看彼此的属性。
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "597ec4b47e64"
---

这是[角色扮演游戏](rpg.md)的多人版本，同一世界中最多可有 64 名玩家组成一支队伍。一名玩家担任权威端，维护作为同步依据的状态（`List<PartyMember>`）并处理所有操作。其他玩家发送 `MSG_ATTACK`、`MSG_REST` 或 `MSG_JOIN_REQUEST` 请求，由权威端验证并执行，然后广播完整的状态快照。网络 ID 最小的玩家担任权威端，各客户端均通过 `Player.GetAllPlayers()` 自行选取。状态只保存在内存中，只要实例中仍有玩家持有最近的快照就能保留，所有人离开后便会丢失。如需长期保留状态，可使用 `FileStorage` 实现持久化存储。脚本使用 `LocalPlayer.PlayerObject`、`Player.GetAllPlayers()` 和 `Networking`，适用于世界。

## 场景设置 [#scene-setup]

添加两个 TMP 文本标签，`partyLabel` 用于列出每位队员的属性，`statusLabel` 用于显示操作反馈。再添加 Attack 和 Rest 两个按钮，分别绑定到带有 `[ExternallyVisible]` 特性的 `OnAttackClicked` 和 `OnRestClicked` 方法。在世界中的一个 GameObject 上添加 `NetworkedRpg` 组件，然后将两个标签拖入对应字段。

## 权威端的选取 [#authority-model]

通常会考虑让实例所有者担任权威端，但在当前游戏版本中，`Networking.GetInstanceOwner()` 只是占位实现，无法返回实际玩家，因此 `GetInstanceOwner() == LocalPlayer.PlayerObject` 这样的判断在任何客户端上都不会成立。本示例由脚本自行选取权威端。`GetAuthority()` 从 `Player.GetAllPlayers()` 的结果中返回网络 ID 最小的玩家。网络 ID 由服务器分配，各客户端看到的值相同，因此都能选出同一名玩家。不要按 `GetAllPlayers()` 的返回顺序选取，因为各客户端的顺序可能不同。

```mermaid
sequenceDiagram
  participant P as Player who is not the authority
  participant O as Authority (lowest network id)
  participant E as Everyone else
  P->>O: MSG_ATTACK or MSG_REST
  Note over O: DoAttackLocally(sender) or DoRestLocally(sender)
  O->>E: BroadcastState()
  Note over O: The authority's own actions run DoAttackLocally(me), then BroadcastState()
  Note over E: Check sender == GetAuthority(),<br/>replace party[] with the payload, refresh the UI
```

## 消息协议 [#message-protocol]

| 消息标签 | 名称 | 发送方 → 接收方 | 载荷 |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | 任意玩家 → 权威端 | （无） |
| 2 | `MSG_STATE` | 权威端 → 所有玩家 | 队伍人数（`int`），加上每位队员 18 字节的数据 |
| 3 | `MSG_ATTACK` | 任意玩家 → 权威端 | （无） |
| 4 | `MSG_REST` | 任意玩家 → 权威端 | （无） |

每位队员占用 18 字节：

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

4 人队伍的一份快照占 77 字节，包括 1 字节的消息标签、4 字节的队伍人数和 4 × 18 字节的队员数据。创建 `BufferWriter` 时将容量设为实际需要的大小（`5 + party.Count * 18`），不足时会自动扩容。

## 设计说明 [#design-notes]

用紧凑的结构体（`PartyMember`）保存队伍状态，只包含实际需要同步的字段。`Player` 或 `Transform` 等对象引用只在持有引用的客户端上有意义，因此不要将其放入同步状态中。发送 `netId` 即可，需要玩家对象时再通过 `Player.GetAllPlayers()` 在本地查找。标识玩家时，使用 `GetNetworkId()`（限当前会话）或 `GetUserId()`（长期有效，需要 `AccessUserIdentity` 权限），切勿使用 `GetUsername()`，因为用户名会变化。

权威端交接后，队伍仍会保留。玩家离开时，`OnPlayerLeft` 调用 `IsAuthority(player)`，将正在离开的玩家作为要排除的对象，因为该玩家在事件执行期间可能仍在列表中。如果离开的是权威端，剩余玩家中网络 ID 最小的一位就会通过检查。接任者已经持有最近收到的快照，如果队伍中没有自己的条目，就将自己加入队伍，再移除离开的队员并重新广播。快照之间可以相互覆盖。例如，后加入的玩家发出的 `MSG_JOIN_REQUEST` 与正在传输的 `MSG_STATE` 交错时，该玩家会接连收到两份状态，以第二份为准。

只接受当前权威端发来的 `MSG_STATE`，修改任何状态前先确认 `sender == GetAuthority()`，并在接收时检查数组边界。恶意发送者可能声称 `count = 2147483647`，因此在分配内存之前，应将人数限制在合理范围内，本示例的上限为 64 人。

只在状态确实变化时广播，例如攻击命中、玩家加入或离开、权威端交接，切勿每帧广播。在这个规模下，完整快照比分别发送各项属性的增量更容易实现，而且数据量足够小。队员多达数百人或需要更细粒度的位置状态时，增量协议才开始体现优势。

将 `party` 持久化到 `FileStorage` 前应慎重考虑。持久化存储涉及权威端离开、状态需要迁移时的处理，因此只有游戏设计确实需要时才引入，并优先设计相应的交接方案。

## 测试 [#test-it]

上传世界，从两个或更多客户端（其他玩家或其他账号）加入同一实例。Build & Test 只会在本地客户端加载世界。

1. 确认各客户端的队伍标签均列出了所有队员，并以网络 ID 表示。
2. 在非权威端的客户端按下 Attack。权威端执行操作后，所有客户端上该玩家的经验值都会增加。
3. 让一名新玩家加入。队伍中应出现这位等级为 1 的玩家。
4. 让权威端玩家离开。剩余玩家中网络 ID 最小的一位会接管权威端，保留队伍并移除已离开的玩家。

## 脚本验证 [#validator]

将 `NetworkedRpg.cs` 粘贴到[脚本验证器](../../validator.mdx)中，选择 **World** 上下文。脚本定义了 `OnPlayerJoined` 和 `OnPlayerLeft` 两个游戏事件。

`PartyMember` 是带有 `[Serializable]` 特性的结构体，字段均为基本类型，因此可以为 `List<PartyMember>` 标注 `[WasmSerialized]`。和所有自定义可序列化类型一样，该结构体声明为 `partial`，使 CCK 能够生成保存它所需的代码。

## 玩法扩展 [#extending-it]

| 扩展方向 | 实现思路 |
| --- | --- |
| 跨会话保留队伍 | 权威端每次广播时都将 `party` 写入 `FileStorage`，之后的权威端接管时通过 `Load()` 加载。先确定状态属于世界还是特定用户。 |
| 敌对 NPC | 在权威端模拟 NPC，将其加入 `party`，用 `netId` 的符号位标记负数 ID，客户端的操作均不能以这些 NPC 为目标。 |
| 物品栏和掉落 | 将每位队员的物品放在独立的数组中（添加数组字段会使 `PartyMember` 无法保持为简单结构体），有掉落时发送增量。 |
| 队伍聊天 | 增加携带字符串的 `MSG_CHAT` 消息标签，用 `BufferWriter.Write(string)` 写入字符串，由权威端转发，以便过滤刷屏消息。 |

## 完整源码 [#full-source]

也可直接下载 [/assets/examples/world/NetworkedRpg.cs](/assets/examples/world/NetworkedRpg.cs)。

```csharp
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class NetworkedRpg : WasmBehaviour
{
    [Serializable]
    public partial struct PartyMember
    {
        public short netId;
        public int hp;
        public int maxHp;
        public int level;
        public int xp;
    }

    public TextMeshProUGUI partyLabel;
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private List<PartyMember> party = new();

    private const byte MSG_JOIN_REQUEST = 1;
    private const byte MSG_STATE        = 2;
    private const byte MSG_ATTACK       = 3;
    private const byte MSG_REST         = 4;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        if (IsAuthority()) EnsureSelfInParty();
        else SendJoinRequest();
        Refresh();
    }
    void OnDestroy() { Networking.OnReceiveMessage -= HandleMessage; }

    public void OnPlayerJoined(Player player)
    {
        if (!IsAuthority()) return;
        BroadcastState();
    }
    public void OnPlayerLeft(Player player)
    {
        // If the authority left, the next lowest network id takes over here.
        if (player == null || !IsAuthority(player)) return;
        EnsureSelfInParty();
        RemoveMember(player.GetNetworkId());
        BroadcastState();
    }

    [ExternallyVisible]
    public void OnAttackClicked()
    {
        if (IsAuthority())
        {
            DoAttackLocally(LocalPlayer.PlayerObject);
            BroadcastState();
        }
        else
        {
            SendTag(MSG_ATTACK);
        }
    }

    [ExternallyVisible]
    public void OnRestClicked()
    {
        if (IsAuthority())
        {
            DoRestLocally(LocalPlayer.PlayerObject);
            BroadcastState();
        }
        else
        {
            SendTag(MSG_REST);
        }
    }

    // --- owner-side logic ---

    private void DoAttackLocally(Player actor)
    {
        if (actor == null) return;
        int idx = FindIndex(actor.GetNetworkId());
        if (idx < 0) return;
        PartyMember pm = party[idx];
        int xpGain = UnityEngine.Random.Range(10, 26);
        pm.xp += xpGain;
        while (pm.xp >= 100 + (pm.level - 1) * 50)
        {
            pm.xp -= 100 + (pm.level - 1) * 50;
            pm.level++;
            pm.maxHp += 10;
            pm.hp = pm.maxHp;
        }
        party[idx] = pm;
        SetStatus($"{actor.GetUsername()} +{xpGain} xp");
    }

    private void DoRestLocally(Player actor)
    {
        if (actor == null) return;
        int idx = FindIndex(actor.GetNetworkId());
        if (idx < 0) return;
        PartyMember pm = party[idx];
        pm.hp = pm.maxHp;
        party[idx] = pm;
        SetStatus($"{actor.GetUsername()} rested");
    }

    private void EnsureSelfInParty()
    {
        Player me = LocalPlayer.PlayerObject;
        if (me == null) return;
        EnsureMember(me.GetNetworkId());
    }

    private void EnsureMember(short netId)
    {
        if (FindIndex(netId) >= 0) return;
        party.Add(new PartyMember { netId = netId, hp = 100, maxHp = 100, level = 1, xp = 0 });
    }

    private void RemoveMember(short netId)
    {
        int idx = FindIndex(netId);
        if (idx >= 0) party.RemoveAt(idx);
    }

    private int FindIndex(short netId)
    {
        for (int i = 0; i < party.Count; i++) if (party[i].netId == netId) return i;
        return -1;
    }

    // --- networking ---

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MSG_JOIN_REQUEST:
                if (!IsAuthority()) return;
                EnsureMember(sender.GetNetworkId());
                BroadcastState();
                break;

            case MSG_ATTACK:
                if (!IsAuthority()) return;
                DoAttackLocally(sender);
                BroadcastState();
                break;

            case MSG_REST:
                if (!IsAuthority()) return;
                DoRestLocally(sender);
                BroadcastState();
                break;

            case MSG_STATE:
                if (IsAuthority()) return;
                Player owner = GetAuthority();
                if (owner == null || sender != owner) return;
                r.Read(out int count);
                if (count < 0 || count > 64) return;
                party.Clear();
                for (int i = 0; i < count; i++)
                {
                    r.Read(out short nid);
                    r.Read(out int hp);
                    r.Read(out int maxHp);
                    r.Read(out int lvl);
                    r.Read(out int xp);
                    party.Add(new PartyMember { netId = nid, hp = hp, maxHp = maxHp, level = lvl, xp = xp });
                }
                Refresh();
                break;
        }
    }

    private void SendTag(byte tag)
    {
        Player owner = GetAuthority();
        if (owner == null) return;
        using var w = new BufferWriter(4);
        w.Write(tag);
        Networking.SendMessage(w,
            new short[] { owner.GetNetworkId() }, SendType.Reliable);
    }

    private void SendJoinRequest() => SendTag(MSG_JOIN_REQUEST);

    private void BroadcastState()
    {
        using var w = new BufferWriter(5 + party.Count * 18);
        w.Write(MSG_STATE);
        w.Write(party.Count);
        for (int i = 0; i < party.Count; i++)
        {
            PartyMember pm = party[i];
            w.Write(pm.netId);
            w.Write(pm.hp);
            w.Write(pm.maxHp);
            w.Write(pm.level);
            w.Write(pm.xp);
        }
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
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

    // --- UI ---

    private void Refresh()
    {
        if (partyLabel == null) return;
        var sb = new System.Text.StringBuilder(party.Count * 48);
        for (int i = 0; i < party.Count; i++)
        {
            PartyMember pm = party[i];
            sb.Append('#').Append(pm.netId)
              .Append("  Lvl ").Append(pm.level)
              .Append("  HP ").Append(pm.hp).Append('/').Append(pm.maxHp)
              .Append("  XP ").Append(pm.xp)
              .Append('\n');
        }
        partyLabel.text = sb.ToString();
    }

    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## 相关文档 [#related]

[网络通信](../../networking.md)介绍 SendType、寻址方式和消息大小限制，[玩家事件](../../events.md#player-events)一节列出了用于权威端交接的 `OnPlayerJoined` 和 `OnPlayerLeft`。更简单的单权威端状态机见[回合制游戏](turn-based.md)。
