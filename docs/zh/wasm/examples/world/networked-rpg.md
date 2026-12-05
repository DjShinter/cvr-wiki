---
title: 联网角色扮演游戏
description: 在这个可放在世界里的多人 RPG 中，网络 ID 最小的玩家负责管理队伍。队员可以获取经验值、升级，并通过同步的状态快照查看彼此的属性。
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

这是[单人角色扮演游戏](rpg.md)的多人版，同一世界实例中的玩家可以组成一支最多 64 人的队伍。一名玩家担任权威端，维护权威状态（`List<PartyMember>`），并处理所有操作。其他玩家发送 `MSG_ATTACK`、`MSG_REST` 或 `MSG_JOIN_REQUEST` 请求，由权威端校验并执行，再广播完整快照。各客户端都根据 `Player.GetAllPlayers()` 选出网络 ID 最小的玩家作为权威端。状态仅保存在内存中。只要还有持有最新快照的玩家留在实例里，状态就能保留，所有人离开后便会丢失。如果你想保留得更久，可以用 `FileStorage` 做持久化存储。脚本用到了 `LocalPlayer.PlayerObject`、`Player.GetAllPlayers()` 和 `Networking`。

## 场景设置

添加两个 TMP 文本标签。`partyLabel` 用于列出所有队员的属性，`statusLabel` 用于显示操作反馈。再添加 Attack 和 Rest 两个按钮，分别接到带 `[ExternallyVisible]` 特性的方法 `OnAttackClicked` 和 `OnRestClicked`。在世界根对象上挂载 `NetworkedRpg` 组件。

## 权威端选取方式

`Networking.GetInstanceOwner()` 原本可以用来选定权威端，但它在当前游戏版本中只是占位实现，无法返回有效的玩家。因此，`GetInstanceOwner() == LocalPlayer.PlayerObject` 这样的判断在任何客户端上都不会成立。脚本自行选定权威端。`GetAuthority()` 从 `Player.GetAllPlayers()` 中返回网络 ID 最小的玩家。网络 ID 由服务器分配，各客户端看到的 ID 相同，因此都会选中同一名玩家。`GetAllPlayers()` 返回的列表顺序因客户端而异，选取时不要依赖这个顺序。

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

## 消息协议

| 消息标签 | 名称 | 发送方 → 接收方 | 载荷 |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | 任意玩家 → 权威端 | （无） |
| 2 | `MSG_STATE` | 权威端 → 所有玩家 | `int` 类型的队伍人数，随后每位队员占 18 字节 |
| 3 | `MSG_ATTACK` | 任意玩家 → 权威端 | （无） |
| 4 | `MSG_REST` | 任意玩家 → 权威端 | （无） |

每位队员占 18 字节。

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

4 人队伍的快照共 77 字节，包括 1 字节的消息标签、4 字节的队伍人数，以及 4 × 18 字节的队员数据。创建 `BufferWriter` 时，初始容量正好设为所需大小（`5 + party.Count * 18`），必要时它会自动扩容。

## 设计说明

用紧凑的结构体（`PartyMember`）保存队伍状态，只放需要同步的字段。`Player` 或 `Transform` 等 Unity 句柄应留在本地。只发送 `netId`，需要玩家对象时再通过 `Player.GetAllPlayers()` 在本地查找。标识玩家时，用 `GetNetworkId()` 区分同一会话中的玩家，或用 `GetUserId()` 获取可跨会话使用的 ID（需要 `AccessUserIdentity`）。用户名会变，请避免用 `GetUsername()` 做身份标识。

权威端交接后，队伍状态仍会保留。有玩家离开时，`OnPlayerLeft` 调用 `IsAuthority(player)`，把正在离开的玩家作为要忽略的人传入，因为事件执行期间其条目可能还在列表里。如果离开的是权威端，网络 ID 次小的玩家现在就能通过这项检查。新权威端手里已有最近收到的快照，它会在快照缺少自己的条目时补上，移除离开的队员，再重新广播。快照可以相互覆盖。如果新玩家的 `MSG_JOIN_REQUEST` 与正在传输的 `MSG_STATE` 交错，新玩家会接连收到两份状态，以较晚收到的那份为准。

只接受当前权威端发送的 `MSG_STATE`。改动状态前，先检查 `sender == GetAuthority()`，并在接收时校验数组边界。恶意发送者可能声称 `count = 2147483647`，所以请在分配内存前给人数设一个合理上限，本示例取 64。

只在状态确实变化时广播，例如攻击命中、玩家加入或离开、权威端交接，避免每帧广播。这个规模下，一份完整快照足够小，处理起来也比为每项属性分别发送增量简单。队员达到数百人，或需要同步更精细的位置状态时，增量协议才开始划算。

如果玩法需要将 `party` 保存到 `FileStorage`，先设计好权威端离开时如何迁移状态，再加入持久化存储。这两件事会相互影响。

## 验证器

将 `NetworkedRpg.cs` 粘贴到[验证器](../../validator.mdx)中，选择 **World** 上下文。脚本定义了 `OnPlayerJoined` 和 `OnPlayerLeft` 两个游戏事件。

`PartyMember` 是带 `[Serializable]` 特性的结构体，字段都是基本类型，因此可以给 `List<PartyMember>` 加上 `[WasmSerialized]`。和其他自定义可序列化类型一样，将它声明为 `partial`，以便 CCK 源代码生成器补上代码。

## 扩展玩法

| 扩展 | 思路 |
| --- | --- |
| 跨会话保留队伍 | 权威端每次广播时都把 `party` 写入 `FileStorage`，之后接任的权威端用 `Load()` 读取。先决定状态归世界所有，还是归特定用户所有。 |
| 敌对 NPC | 在权威端模拟 NPC。把 NPC 加入 `party`，用 `netId` 的符号位区分 NPC，令它们的 ID 为负数，并禁止客户端操作以它们为目标。 |
| 物品栏和掉落 | 为每位队员另设一份数组来存放物品。如果直接加数组字段，`PartyMember` 就无法继续用作简单的结构体。有掉落时发送增量。 |
| 队伍聊天 | 添加 `MSG_CHAT` 消息标签，通过 `BufferWriter.Write(string)` 写入聊天内容。由权威端转发，便于过滤刷屏消息。 |

## 完整源码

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

## 相关文档

[网络通信](../../networking.md)介绍了 SendType、寻址方式和 MTU。[网络通信事件](../../events.md#networking-events)一节列出了用于处理权威端交接的 `OnPlayerJoined` 和 `OnPlayerLeft`。想看更简单的单权威端状态机，可以参阅[回合制游戏](turn-based.md)。
