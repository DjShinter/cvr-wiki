---
title: RPG na naka-sync sa network
description: Sa multiplayer na RPG na ito para sa mga world, ang manlalarong may pinakamababang network ID ang namamahala sa party. Nakakakuha ng XP at nagle-level up ang mga miyembro, at nakikita nila ang mga stat ng isa't isa sa naka-sync na snapshot.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

Sa multiplayer na bersiyon ng [RPG](rpg.md), hanggang 64 na manlalaro sa isang world ang puwedeng bumuo ng iisang party. Hawak ng manlalarong may awtoridad ang opisyal na state ng party (`List<PartyMember>`) at siya ang nagpoproseso ng bawat aksiyon. Kapag nagpadala ang ibang manlalaro ng kahilingang `MSG_ATTACK`, `MSG_REST` o `MSG_JOIN_REQUEST`, sinusuri at inilalapat ng may awtoridad ang kahilingan bago i-broadcast ang buong snapshot. Ginagamit ng bawat client ang `Player.GetAllPlayers()` upang matukoy kung sino ang may pinakamababang network ID at, dahil dito, may awtoridad. Sa memory lamang nakaimbak ang state, kaya nananatili ito habang may manlalaro pa sa instance na may hawak ng huling snapshot at nawawala kapag nakalabas na ang lahat. Gamitin ang `FileStorage` kung kailangang mapanatili ang state nang mas matagal. Gumagamit ang script ng `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` at `Networking`.

## Pag-set up ng scene [#scene-setup]

Magdagdag ng dalawang TMP label. Sa `partyLabel` ilista ang mga stat ng bawat miyembro, at sa `statusLabel` ipakita ang resulta ng aksiyon. Ikabit ang mga button na Attack at Rest sa mga method na may `[ExternallyVisible]`, ang `OnAttackClicked` at `OnRestClicked`, ayon sa pagkakasunod. Sa root ng world, idagdag ang component na `NetworkedRpg`.

## Pagtatalaga ng awtoridad [#authority-model]

Karaniwang sa may-ari ng instance mapupunta ang awtoridad, pero placeholder ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro at wala itong ibinabalik na aktuwal na manlalaro. Dahil dito, laging false ang kondisyong gaya ng `GetInstanceOwner() == LocalPlayer.PlayerObject` sa lahat ng client. Kaya ang script mismo ang pumipili sa pamamagitan ng `GetAuthority()`, na nagbabalik ng manlalarong may pinakamababang network ID sa listahan ng `Player.GetAllPlayers()`. Pareho ang napipili ng lahat ng client dahil iisa ang nakikita nilang mga network ID na itinalaga ng server. Nagkakaiba naman sa bawat client ang pagkakasunod-sunod ng listahan mula sa `GetAllPlayers()`, kaya huwag ibatay roon ang pagpili.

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

## Protocol ng mga mensahe [#message-protocol]

| Tag | Pangalan | Nagpadala → Tatanggap | Payload |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | Sinumang manlalaro → may awtoridad | Wala |
| 2 | `MSG_STATE` | May awtoridad → lahat | Bilang ng mga miyembro ng party (`int`) at 18 byte para sa bawat miyembro |
| 3 | `MSG_ATTACK` | Sinumang manlalaro → may awtoridad | Wala |
| 4 | `MSG_REST` | Sinumang manlalaro → may awtoridad | Wala |

Ganito hinahati ang 18 byte na kailangan para sa bawat miyembro.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Sa party na may apat na manlalaro, 77 byte ang kabuuang laki ng snapshot. Isang byte ang para sa tag, 4 byte ang para sa bilang ng miyembro, at 4 × 18 byte ang para sa data ng mga miyembro. Eksakto ang panimulang kapasidad ng `BufferWriter` (`5 + party.Count * 18`), at lumalaki ito kung kailangan.

## Mga tala sa disenyo [#design-notes]

Itago ang state ng party sa isang maliit na struct (`PartyMember`) at isama lamang ang mga field na kailangang i-sync. Huwag isama sa sini-sync na state ang mga handle ng Unity gaya ng `Player` o `Transform`. Ipadala ang `netId` upang mahanap sa lokal na client ang katumbas na manlalaro gamit ang `Player.GetAllPlayers()` kapag kailangan. Para matukoy ang manlalaro, gamitin ang `GetNetworkId()` kung sa loob lamang ng session kailangan ang ID, o ang `GetUserId()` kung kailangan ng ID na nananatili sa iba't ibang session (kailangan ang pahintulot na `AccessUserIdentity`). Huwag gamitin ang `GetUsername()` dahil maaaring magbago ang username.

Nananatili ang party kahit sa ibang manlalaro mapunta ang awtoridad. Kapag may umalis, tinatawag ng `OnPlayerLeft` ang `IsAuthority(player)` at ipinapasa rito ang umalis na manlalaro upang hindi siya maisama sa pagsusuri, dahil maaaring nasa listahan pa siya habang tumatakbo ang event. Kung ang may awtoridad ang umalis, papasa na sa pagsusuri ang manlalarong may kasunod na pinakamababang network ID. Hawak na ng papalit na manlalaro ang huling snapshot na natanggap niya, kaya isinasama niya ang sarili kung wala pa siya sa party at inaalis ang umalis na miyembro bago muling i-broadcast ang snapshot. Maaaring palitan ng isang snapshot ang nauna. Kapag nagkasalubong sa network ang `MSG_JOIN_REQUEST` ng manlalarong sumali kalaunan at ang `MSG_STATE` na naipadala na, dalawang snapshot ang magkasunod na matatanggap ng manlalaro sa maikling pagitan at papalitan ng pangalawa ang una.

Tanggapin lamang ang `MSG_STATE` mula sa kasalukuyang may awtoridad. Tiyaking totoo ang `sender == GetAuthority()` bago magbago ng anumang data at suriin ang mga hangganan ng array sa pagtanggap ng mensahe. Maaaring magsaad ang nagpadala ng huwad na `count = 2147483647`, kaya limitahan ang bilang sa makatwirang halaga (64 sa halimbawang ito) bago maglaan ng memory.

Mag-broadcast lamang kapag nagbago ang state, gaya ng kapag tumama ang isang atake, may sumali o umalis na manlalaro, o lumipat ang awtoridad. Huwag mag-broadcast sa bawat frame. Sa ganitong laki ng party, maliit pa ang isang buong snapshot at mas simple itong gamitin kaysa magpadala ng hiwalay na delta para sa bawat stat. Nagiging kapaki-pakinabang ang protocol na gumagamit ng mga delta kapag daan-daan na ang miyembro o kapag mas detalyado ang state ng mga posisyon.

Bago i-save ang `party` sa `FileStorage`, pag-isipan kung paano gagamitin ang naka-save na data kapag umalis ang may awtoridad at kailangang ilipat ang state. Kung kailangan ang pag-save sa disenyo ng laro, planuhin muna ang paglipat bago idagdag ang pag-save.

## Validator ng Script [#validator]

I-paste ang `NetworkedRpg.cs` sa [Validator ng Script](../../validator.mdx) sa context na **World**. Nakadeklara sa script ang mga event sa laro na `OnPlayerJoined` at `OnPlayerLeft`.

Puro primitive na type ang mga field ng `PartyMember`, isang struct na may `[Serializable]`. Dahil dito, maaaring ideklara ang `List<PartyMember>` na may `[WasmSerialized]`. Gaya ng iba pang custom na type na puwedeng i-serialize, idinedeklara itong `partial` upang madagdagan ito ng CCK source generator.

## Mga posibleng dagdag [#extending-it]

| Dagdag | Ideya |
| --- | --- |
| Pagpapanatili ng party sa pagitan ng mga session | Sa bawat broadcast, isinusulat ng may awtoridad ang `party` sa `FileStorage`. Tinatawag naman ng susunod na may awtoridad ang `Load()` sa paglipat ng pamamahala sa kaniya. Pagpasiyahan kung sa world o sa mga partikular na user nakaugnay ang state. |
| Mga kalabang NPC | Patakbuhin ang simulation ng mga NPC sa client na may awtoridad. Kabilang ang mga NPC sa `party` at minamarkahan sila gamit ang sign bit ng negatibong `netId`. Walang aksiyon mula sa client na maaaring tumarget sa kanila. |
| Inventory at mga loot drop | Ilagay ang mga item ng bawat miyembro sa hiwalay na array, dahil hindi na magiging simpleng struct ang `PartyMember` kung may array itong field. Magpadala ng delta kapag may nalaglag na loot. |
| Chat ng party | Gumamit ng tag na `MSG_CHAT` na may kalakip na string at isulat ang string gamit ang `BufferWriter.Write(string)`. Sa muling pag-broadcast ng mensahe, maaaring salain ng may awtoridad ang spam. |

## Buong source code [#full-source]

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

## Mga kaugnay na pahina [#related]

Saklaw ng [Networking](../../networking.md) ang SendType, pagtukoy sa tatanggap ng mensahe, at MTU. Nakalista sa [Mga event sa networking](../../events.md#networking-events) ang `OnPlayerJoined` at `OnPlayerLeft`, na ginagamit sa paglipat ng awtoridad. Nasa [Larong turn-based](turn-based.md) ang mas simpleng halimbawa ng state machine na iisa ang may awtoridad.
