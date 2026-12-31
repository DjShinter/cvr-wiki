---
title: Networked RPG
description: A multi-player world RPG where the player with the lowest network id runs the party, and members gain XP, level up and see each other's stats through a synced snapshot.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
---

This is the multi-player version of the [RPG](rpg.md): a shared party of up to 64 players in a world. One player, the authority, holds the authoritative state (`List<PartyMember>`) and processes every action. Other players send `MSG_ATTACK`, `MSG_REST` or `MSG_JOIN_REQUEST` requests, and the authority validates them, applies them and broadcasts a full snapshot. The authority is the player with the lowest network id, which every client works out for itself from `Player.GetAllPlayers()`. State is in memory only, so it lasts while someone who holds the last snapshot is still in the instance and is gone once everyone leaves. Add `FileStorage` persistence if you want state that lasts longer. The script uses `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` and `Networking`, and it is written for a world.

## Scene setup

Add two TMP labels, `partyLabel` to list every member's stats and `statusLabel` for action feedback, and two buttons, Attack and Rest, wired to the `[ExternallyVisible]` methods `OnAttackClicked` and `OnRestClicked`. Put a `NetworkedRpg` component on a GameObject in the world and drag in both labels.

## Authority model

`Networking.GetInstanceOwner()` would be the natural authority, but in the current game build it is a placeholder that returns no real player, so a check like `GetInstanceOwner() == LocalPlayer.PlayerObject` is never true on any client. The script picks the authority itself instead. `GetAuthority()` returns the player with the lowest network id from `Player.GetAllPlayers()`, and since the server assigns network ids and every client sees the same ones, every client agrees on the same player. Don't use the order of `GetAllPlayers()` for this, because it differs from client to client.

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

## Message protocol

| Tag | Name | From → To | Payload |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | any → authority | (none) |
| 2 | `MSG_STATE` | authority → everyone | `int` party count + 18 bytes per member |
| 3 | `MSG_ATTACK` | any → authority | (none) |
| 4 | `MSG_REST` | any → authority | (none) |

Each member takes 18 bytes:

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

A 4-player snapshot is 77 bytes: 1 tag byte, 4 count bytes and 4 × 18 member bytes. The `BufferWriter` is created with exactly that capacity (`5 + party.Count * 18`) and grows if it needs to.

## Design notes

Store party state as a compact struct (`PartyMember`) with only the fields you actually replicate. Keep object references such as `Player` or `Transform` out of the replicated state, since they only mean something on the client that holds them: send `netId` and resolve it locally through `Player.GetAllPlayers()` when you need the player. For identity, use `GetNetworkId()` (per session) or `GetUserId()` (persistent, needs `AccessUserIdentity`), never `GetUsername()`, because usernames change.

The party survives a change of authority. When a player leaves, `OnPlayerLeft` calls `IsAuthority(player)` with the leaving player as the one to ignore, because they can still be listed while the event runs. If the authority was the one who left, the player with the next lowest network id now passes that check. It already holds the last snapshot it received, so it adds itself if missing, removes the leaving member and re-broadcasts. Snapshots are allowed to overwrite each other: if a late joiner's `MSG_JOIN_REQUEST` crosses a `MSG_STATE` in flight, they receive two states in quick succession and the second one wins.

Only accept `MSG_STATE` from the current authority, checking `sender == GetAuthority()` before changing anything, and validate array bounds on receive. A malicious sender could claim `count = 2147483647`, so cap it at something reasonable (64 here) before allocating.

Broadcast only when the state actually changes (an attack lands, a player joins or leaves, the authority hands off), never every frame. One full snapshot is simpler than separate per-stat deltas and small enough at this scale; delta protocols start to pay off at hundreds of members or with fine-grained positional state.

Think before you persist `party` to `FileStorage`. Persistence gets tangled up with what happens when the authority leaves and the state has to migrate, so only add it if the game design calls for it, and design around that question first.

## Test it

Upload the world and join the same instance from two or more clients (other players or second accounts); Build & Test only loads it on your own client.

1. Every client's party label lists all members by network id.
2. Press Attack on a client that is not the authority. Its XP rises on every client after the authority applies it.
3. Have a new player join. They appear in the party with level 1.
4. Have the authority leave. The next lowest network id takes over, keeps the party and removes the player who left.

## Validator

Paste `NetworkedRpg.cs` into the [validator](../../validator.mdx) with the **World** context. It defines the game events `OnPlayerJoined` and `OnPlayerLeft`.

`PartyMember` is a `[Serializable]` struct of primitives, which lets `List<PartyMember>` be `[WasmSerialized]`. Like every custom serializable type, it is declared `partial` so the CCK can generate the code that saves it.

## Extending it

| Extension | Idea |
| --- | --- |
| Persistent party across sessions | The authority writes `party` to `FileStorage` on every broadcast, and a later authority `Load()`s it when it takes over. Decide whether state belongs to the world or to specific users. |
| Enemy NPCs | Simulate them on the authority. NPCs are part of `party` with a negative `netId` flag bit, and no client actions can target them. |
| Inventory and loot drops | Keep items in a separate per-member array (an array field would stop `PartyMember` from being a plain struct) and send a delta when loot lands. |
| Party chat | A `MSG_CHAT` tag carrying a string, written with `BufferWriter.Write(string)`. The authority re-broadcasts it, which lets it filter spam. |

## Full source

You can also download it as [/assets/examples/world/NetworkedRpg.cs](/assets/examples/world/NetworkedRpg.cs).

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

## Related

[Networking](../../networking.md) covers SendType, addressing and message size limits, and the [player events](../../events.md#player-events) section lists `OnPlayerJoined` and `OnPlayerLeft`, which drive the handoff. For a simpler state machine with a single authority, see [Turn-Based](turn-based.md).
