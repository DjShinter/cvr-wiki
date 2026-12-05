---
title: RPG na Naka-sync sa Network
description: Multiplayer na RPG sa world kung saan pinamamahalaan ng manlalarong may pinakamababang network ID ang party. Nagtatamo ng XP at nagle-level up ang mga miyembro, at nakikita nila ang stats ng isa't isa sa naka-sync na snapshot.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

Ito ang multiplayer na bersyon ng [RPG](rpg.md), na may iisang party para sa hanggang 64 na manlalaro sa world. Ang manlalarong may awtoridad ang may hawak ng opisyal na state (`List<PartyMember>`) at siya ang nagpoproseso ng bawat aksiyon. Nagpapadala ang ibang manlalaro ng mga request na `MSG_ATTACK`, `MSG_REST` o `MSG_JOIN_REQUEST`. Vina-validate at ina-apply ng may awtoridad ang mga iyon, saka niya bino-broadcast ang buong snapshot. Ang manlalarong may pinakamababang network ID ang may awtoridad. Tinutukoy ito ng bawat client gamit ang `Player.GetAllPlayers()`. Nasa memory lang ang state. Tatagal ito habang may nasa instance pang may hawak ng huling snapshot at mawawala kapag umalis na ang lahat. Gamitin ang `FileStorage` kung gusto mong mapanatili ang data sa pagitan ng mga session. Gumagamit ang script ng `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` at `Networking`.

## Pag-set up ng scene

Magdagdag ng dalawang TMP label, ang `partyLabel` para sa stats ng bawat miyembro at ang `statusLabel` para ipakita ang resulta ng aksiyon. Ikabit ang dalawang button na Attack at Rest sa mga method na may `[ExternallyVisible]`, na `OnAttackClicked` at `OnRestClicked`. Idagdag ang `NetworkedRpg` component sa root ng world.

## Pagtatalaga ng awtoridad

Ang karaniwang pagpipilian para sa awtoridad ay `Networking.GetInstanceOwner()`, pero placeholder ito sa kasalukuyang build ng laro at wala itong ibinabalik na totoong manlalaro. Kaya laging false ang pagsusuring gaya ng `GetInstanceOwner() == LocalPlayer.PlayerObject` sa lahat ng client. Ang script mismo ang pumipili ng may awtoridad. Ibinabalik ng `GetAuthority()` ang manlalarong may pinakamababang network ID mula sa `Player.GetAllPlayers()`. Dahil ang server ang nagtatalaga ng mga network ID at pareho ang nakikita ng bawat client, iisang manlalaro ang napipili ng lahat. Nag-iiba sa bawat client ang pagkakasunod-sunod ng `GetAllPlayers()`, kaya huwag iyong gawing batayan.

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

## Protocol ng mga mensahe

| Tag | Pangalan | Mula → Tungo sa | Payload |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | sinuman → may awtoridad | (wala) |
| 2 | `MSG_STATE` | may awtoridad → lahat | `int` na bilang ng miyembro ng party + 18 byte bawat miyembro |
| 3 | `MSG_ATTACK` | sinuman → may awtoridad | (wala) |
| 4 | `MSG_REST` | sinuman → may awtoridad | (wala) |

Gumagamit ng 18 byte ang bawat miyembro.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

77 byte ang snapshot para sa apat na manlalaro. May 1 byte para sa tag, 4 byte para sa bilang ng miyembro at 4 × 18 byte para sa data ng mga miyembro. Ginagawa ang `BufferWriter` na may eksaktong kapasidad na iyon (`5 + party.Count * 18`) at lumalaki ito kung kailangan.

## Mga tala sa disenyo

Itago ang state ng party sa isang maliit na struct (`PartyMember`) na may mga field lang na kailangan mong i-sync sa ibang client. Iwan sa lokal na client ang mga handle ng Unity gaya ng `Player` o `Transform`. Ipadala ang `netId` at gamitin ang `Player.GetAllPlayers()` para hanapin ang katumbas na manlalaro kapag kailangan mo siya. Para matukoy kung sino ang manlalaro, gamitin ang `GetNetworkId()` (bawat session) o `GetUserId()` (pareho sa pagitan ng mga session at kailangan ang `AccessUserIdentity`). Huwag gamitin ang `GetUsername()` dahil puwedeng magbago ang username.

Nananatili ang party kahit lumipat ang awtoridad. Kapag may umalis na manlalaro, tinatawag ng `OnPlayerLeft` ang `IsAuthority(player)` at ipinapasa rito ang umalis para hindi siya isama sa pagsusuri. Puwede pa kasi siyang nasa listahan habang tumatakbo ang event. Kung ang may awtoridad ang umalis, papasa na sa pagsusuri ang manlalarong may kasunod na pinakamababang network ID. Hawak na niya ang huling snapshot na natanggap niya, kaya idinaragdag niya ang sarili niya kung wala pa siya sa party, saka niya inaalis ang umalis na miyembro at muling bino-broadcast ang snapshot. Puwedeng palitan ng isang snapshot ang nauna. Kung magkasabay ang `MSG_JOIN_REQUEST` ng bagong sali at ang ipinapadalang `MSG_STATE`, dalawang magkasunod na state ang matatanggap niya at ang pangalawa ang gagamitin.

Tanggapin lang ang `MSG_STATE` mula sa kasalukuyang may awtoridad. Suriin ang `sender == GetAuthority()` bago magbago ng kahit ano at tiyaking pasok sa limitasyon ng array ang mga index kapag tumatanggap ng mensahe. Puwedeng magpadala ang isang client ng huwad na `count = 2147483647`, kaya magtakda ng makatwirang limitasyon (64 sa halimbawang ito) bago maglaan ng memory.

Mag-broadcast lang kapag may nagbago sa state. Halimbawa, mag-broadcast kapag may tumamang atake, may sumali o umalis na manlalaro, o lumipat ang awtoridad. Iwasang mag-broadcast bawat frame. Sapat na ang isang buong snapshot para sa ganitong laki ng party, at mas simple ito kaysa magkakahiwalay na delta para sa bawat stat. Mas sulit ang protocol na gumagamit ng mga delta kapag daan-daan na ang miyembro o mas detalyado ang state ng mga posisyon.

Pag-isipan muna kung kailangan mong i-save ang `party` sa `FileStorage`. Kapag umalis ang may awtoridad, kailangan mong ilipat ang state at isaalang-alang ang naka-save na data. Planuhin kung paano gagana ang paglipat bago magdagdag ng save, at idagdag lang ito kung kailangan ng laro mo.

## Validator

I-paste ang `NetworkedRpg.cs` sa [validator](../../validator.mdx) gamit ang context na **World**. Dinedefine nito ang mga event sa laro na `OnPlayerJoined` at `OnPlayerLeft`.

Ang `PartyMember` ay isang `[Serializable]` na struct na puro primitive na type ang laman. Dahil dito, puwedeng ideklara ang `List<PartyMember>` gamit ang `[WasmSerialized]`. Gaya ng ibang custom na type na puwedeng i-serialize, kailangan itong ideklara bilang `partial` para madagdagan ito ng CCK source generator.

## Mga puwedeng idagdag

| Puwedeng idagdag | Ideya |
| --- | --- |
| Party na naka-save sa pagitan ng mga session | Isinusulat ng may awtoridad ang `party` sa `FileStorage` sa bawat broadcast, at tinatawag ng susunod na may awtoridad ang `Load()` kapag siya na ang namamahala. Pagpasiyahan kung para sa buong world ang state o para lang sa mga partikular na user. |
| Mga kalabang NPC | Patakbuhin ang simulation nila sa client na may awtoridad. Kasama ang mga NPC sa `party` at minamarkahan sila gamit ang sign bit ng negatibong `netId`. Hindi sila puwedeng i-target ng mga aksiyong galing sa client. |
| Inventory at loot drops | Itago ang mga item sa hiwalay na array para sa bawat miyembro. Kapag nilagyan mo ng array field ang `PartyMember`, hindi na ito magiging simpleng struct. Magpadala ng delta kapag may nakuhang loot. |
| Party chat | Gumamit ng tag na `MSG_CHAT` na may dalang string na isinusulat gamit ang `BufferWriter.Write(string)`. Muli itong bino-broadcast ng may awtoridad, kaya puwede niyang i-filter ang spam. |

## Buong source code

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

## Kaugnay na mga page

Tinalakay sa [Networking](../../networking.md) ang SendType, addressing at MTU. Nakalista naman sa seksiyong [Mga event ng networking](../../events.md#networking-events) ang `OnPlayerJoined` at `OnPlayerLeft` na ginagamit sa paglipat ng awtoridad. Para sa mas simpleng state machine na iisa ang may awtoridad, tingnan ang [Larong Turn-Based](turn-based.md).
