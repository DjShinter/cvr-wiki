---
title: 联网角色扮演游戏
description: 在世界中运行的多人 RPG，由网络 ID 最小的玩家管理队伍。队员可获取经验值、升级，并通过同步的状态快照查看彼此的属性。
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

这个示例把[单人角色扮演游戏](rpg.md)扩展为多人玩法，同一世界实例中的玩家可组成一支最多 64 人的队伍。队伍以一名玩家的客户端为权威端，由它维护各端同步所依据的队伍状态（`List<PartyMember>`），并处理所有操作。其他玩家通过 `MSG_ATTACK`、`MSG_REST` 或 `MSG_JOIN_REQUEST` 提交请求，由权威端校验并执行，再广播完整的状态快照。各客户端都根据 `Player.GetAllPlayers()` 独立选出网络 ID 最小的玩家，由其担任权威端。状态只保存在内存中，实例中只要还有玩家持有最后一份快照，队伍状态就能保留，所有玩家离开后则会丢失。若需长期保留状态，可用 `FileStorage` 实现持久化存储。脚本使用 `LocalPlayer.PlayerObject`、`Player.GetAllPlayers()` 和 `Networking`。

## 场景设置 [#scene-setup]

添加两个 TMP 文本标签，用 `partyLabel` 列出所有队员的属性，用 `statusLabel` 显示操作反馈。再添加 Attack 和 Rest 两个按钮，分别绑定到带有 `[ExternallyVisible]` 特性的 `OnAttackClicked` 和 `OnRestClicked` 方法。在世界根对象上添加 `NetworkedRpg` 组件。

## 权威端的选取 [#authority-model]

实例所有者本可担任权威端，但 `Networking.GetInstanceOwner()` 在当前游戏版本中只是占位实现，无法返回实际玩家，因此 `GetInstanceOwner() == LocalPlayer.PlayerObject` 在任何客户端上都不会成立。脚本改由 `GetAuthority()` 从 `Player.GetAllPlayers()` 返回的列表中选出网络 ID 最小的玩家。网络 ID 由服务器分配，在各客户端上都相同，因此各端都会选中同一名玩家。`GetAllPlayers()` 的返回顺序则因客户端而异，不能作为选取依据。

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
| 2 | `MSG_STATE` | 权威端 → 所有玩家 | 队伍人数（`int`），后接每位队员各 18 字节的数据 |
| 3 | `MSG_ATTACK` | 任意玩家 → 权威端 | （无） |
| 4 | `MSG_REST` | 任意玩家 → 权威端 | （无） |

每位队员的数据占 18 字节。

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

4 人队伍的一份快照共 77 字节，其中消息标签占 1 字节，队伍人数占 4 字节，队员数据占 4 × 18 字节。`BufferWriter` 的初始容量按实际需要设为 `5 + party.Count * 18`，空间不足时会自动扩容。

## 设计说明 [#design-notes]

用紧凑的结构体（`PartyMember`）保存队伍状态，只保留需要同步的字段。`Player` 和 `Transform` 等 Unity 句柄留在本地，同步时只发送 `netId`，需要玩家对象时再通过 `Player.GetAllPlayers()` 在本地查找。会话内可用 `GetNetworkId()` 标识玩家，需要跨会话使用的 ID 时则用 `GetUserId()`（需要 `AccessUserIdentity` 权限）。`GetUsername()` 返回的用户名可能变化，不能用来标识玩家。

权威端交接时会保留队伍状态。处理 `OnPlayerLeft` 时，离开的玩家可能仍在列表中，所以脚本调用 `IsAuthority(player)` 时会排除这名玩家。如果离开的是权威端，剩余玩家中网络 ID 最小的一位便能通过检查。接任的客户端已有最近收到的快照，如果其中缺少接任玩家的条目，就先补上，再移除离开的队员并重新广播。快照以最后收到的一份为准。例如，若新玩家发出 `MSG_JOIN_REQUEST` 时已有一条 `MSG_STATE` 正在传输，新玩家就会接连收到两份状态，第二份会覆盖第一份。

接收 `MSG_STATE` 时，只接受当前权威端发来的消息，先确认 `sender == GetAuthority()` 并校验数组边界，再修改状态。由于恶意发送者可能在消息中填入 `count = 2147483647`，应在分配内存前给人数设定合理的上限，本示例设为 64。

仅在攻击命中、玩家加入或离开、权威端交接等确有状态变化的情况下广播，无需逐帧发送。在这个规模下，完整快照的数据量不大，实现起来也比分别发送各项属性的增量更简单。队员多达数百人，或需要同步更细粒度的位置状态时，增量协议才开始体现优势。

只有玩法确实需要持久化存储时，才考虑把 `party` 写入 `FileStorage`。持久化存储会影响原权威端离开后的状态迁移，因此应先确定状态如何交接。

## 验证器 [#validator]

在[验证器](../../validator.mdx)中粘贴 `NetworkedRpg.cs`，并选择 **World** 上下文。此脚本定义的游戏事件为 `OnPlayerJoined` 和 `OnPlayerLeft`。

`PartyMember` 是带有 `[Serializable]` 特性的结构体，所有字段均为基本类型，因此可以为 `List<PartyMember>` 标注 `[WasmSerialized]`。与其他自定义可序列化类型一样，`partial` 声明使 CCK 源代码生成器可以扩展该类型。

## 扩展思路 [#extending-it]

| 扩展方向 | 做法 |
| --- | --- |
| 跨会话保留队伍 | 权威端每次广播时都将 `party` 写入 `FileStorage`，新权威端接管时用 `Load()` 读取。先确定状态属于世界还是特定用户。 |
| 敌对 NPC | 由权威端模拟 NPC，并将其纳入 `party`。用 `netId` 的符号位标记 NPC，使其网络 ID 为负数，同时禁止客户端操作将 NPC 作为目标。 |
| 物品栏与掉落 | 将每位队员的物品放在单独的数组中，有掉落时发送增量。直接添加数组字段会使 `PartyMember` 无法保持为简单结构体。 |
| 队伍聊天 | 添加 `MSG_CHAT` 消息标签，用 `BufferWriter.Write(string)` 写入聊天文本，再由权威端广播，以便过滤刷屏消息。 |

## 完整源码 [#full-source]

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

[网络通信](../../networking.md)介绍 SendType、寻址方式和 MTU，[网络通信事件](../../events.md#networking-events)一节则列出了处理权威端交接所用的 `OnPlayerJoined` 和 `OnPlayerLeft`。[回合制游戏](turn-based.md)展示了更简单的状态机，同样由一个权威端负责。
