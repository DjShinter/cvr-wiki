---
title: RPG na naka-sync sa network
description: "Multiplayer RPG sa world: may pinakamababang network ID ang namamahala sa party. Ang mga member ay nagkaka-XP, nagle-level up at nakikita ang stats ng iba."
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "24d9ba3af489"
---

Ito ang multiplayer na bersiyon ng [RPG](rpg.md), kung saan hanggang 64 na manlalaro sa isang world ang kabilang sa iisang party. Hawak ng isang manlalarong may awtoridad ang opisyal na state ng party (`List<PartyMember>`) at siya ang nagpoproseso ng bawat aksiyon. Nagpapadala ang ibang manlalaro ng mga kahilingang `MSG_ATTACK`, `MSG_REST` o `MSG_JOIN_REQUEST`, na sinusuri at inilalapat ng may awtoridad bago nito i-broadcast ang buong snapshot. Ang manlalarong may pinakamababang network ID ang may awtoridad, ayon sa sariling pagsusuri ng bawat client sa `Player.GetAllPlayers()`. Sa memory lamang nakaimbak ang state, kaya nananatili ito habang may nasa instance pang may hawak ng huling snapshot, at nawawala ito kapag umalis na ang lahat. Magdagdag ng pagpapanatili ng data sa pagitan ng mga session gamit ang `FileStorage` kung kailangang mas tumagal ang state. Gumagamit ang script ng `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` at `Networking`, at ginawa ito para sa world.

## Pag-set up ng scene [#scene-setup]

Magdagdag ng dalawang TMP label, ang `partyLabel` para ilista ang mga stat ng bawat miyembro at ang `statusLabel` para ipakita ang resulta ng aksiyon. Magdagdag din ng dalawang button, Attack at Rest, na nakakabit sa mga method na may `[ExternallyVisible]` na `OnAttackClicked` at `OnRestClicked`. Ilagay ang component na `NetworkedRpg` sa isang GameObject sa world at i-drag ang dalawang label sa mga field nito.

## Pagtatalaga ng awtoridad [#authority-model]

Ang `Networking.GetInstanceOwner()` sana ang karaniwang batayan sa pagtatalaga ng awtoridad, pero placeholder ito sa kasalukuyang build ng laro at wala itong ibinabalik na aktuwal na manlalaro. Kaya hindi kailanman true ang pagsusuring gaya ng `GetInstanceOwner() == LocalPlayer.PlayerObject` sa anumang client. Ang script mismo ang pumipili ng may awtoridad. Ibinabalik ng `GetAuthority()` ang manlalarong may pinakamababang network ID mula sa `Player.GetAllPlayers()`. Dahil server ang nagtatalaga ng mga network ID at pare-pareho ang nakikita ng bawat client, iisang manlalaro ang napipili ng lahat. Huwag ibatay ang pagpili sa pagkakasunod-sunod ng resulta ng `GetAllPlayers()` dahil nagkakaiba ito sa bawat client.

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
| 1 | `MSG_JOIN_REQUEST` | Sinuman → may awtoridad | (wala) |
| 2 | `MSG_STATE` | May awtoridad → lahat | Bilang ng miyembro ng party na `int` + 18 byte bawat miyembro |
| 3 | `MSG_ATTACK` | Sinuman → may awtoridad | (wala) |
| 4 | `MSG_REST` | Sinuman → may awtoridad | (wala) |

18 byte ang kailangan sa bawat miyembro.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

77 byte ang snapshot para sa apat na manlalaro, na binubuo ng 1 byte para sa tag, 4 byte para sa bilang at 4 × 18 byte para sa mga miyembro. Ginagawa ang `BufferWriter` nang may eksaktong kapasidad na ganoon (`5 + party.Count * 18`), at lumalaki ito kung kinakailangan.

## Mga tala sa disenyo [#design-notes]

Itago ang state ng party sa maliit na struct (`PartyMember`) na naglalaman lamang ng mga field na talagang kailangang i-sync. Huwag isama sa sini-sync na state ang mga reference sa object gaya ng `Player` o `Transform` dahil may kahulugan lamang ang mga ito sa client na may hawak ng mga reference. Ipadala ang `netId` at hanapin ang katumbas na manlalaro sa lokal na client gamit ang `Player.GetAllPlayers()` kapag kailangan. Para sa identity, gamitin ang `GetNetworkId()` (sa bawat session) o `GetUserId()` (nananatili sa pagitan ng mga session, kailangan ng `AccessUserIdentity`). Iwasan ang `GetUsername()` dahil nagbabago ang username.

Nananatili ang party kapag lumipat ang awtoridad. Kapag umalis ang isang manlalaro, tinatawag ng `OnPlayerLeft` ang `IsAuthority(player)` upang hindi isama sa pagsusuri ang umaalis na manlalaro dahil maaaring nasa listahan pa siya habang tumatakbo ang event. Kung ang may awtoridad ang umalis, papasa na sa pagsusuri ang manlalarong may kasunod na pinakamababang network ID. Hawak na ng papalit na manlalaro ang huling natanggap na snapshot, kaya isinasama niya ang sarili kung wala pa, inaalis ang umalis na miyembro at muling nagba-broadcast. Puwedeng patungan ng mga snapshot ang isa't isa. Kung nagkasalubong ang `MSG_JOIN_REQUEST` ng manlalarong sumali kalaunan at ang `MSG_STATE` na kasalukuyang nasa network, dalawang state ang magkasunod na matatanggap ng manlalaro sa maikling pagitan at ang pangalawa ang gagamitin.

Tanggapin lamang ang `MSG_STATE` mula sa kasalukuyang may awtoridad. Suriin ang `sender == GetAuthority()` bago baguhin ang anumang data at tiyaking pasok sa mga hangganan ng array ang mga index sa pagtanggap. Maaaring magpanggap ang isang mapaminsalang nagpadala na `count = 2147483647`, kaya limitahan ang bilang sa makatwirang value (64 dito) bago maglaan ng memory.

Mag-broadcast lamang kapag talagang nagbago ang state (tumama ang atake, may sumali o umalis na manlalaro, o lumipat ang awtoridad). Huwag gawin ito sa bawat frame. Mas simple ang isang buong snapshot kaysa magkakahiwalay na delta para sa bawat stat at sapat ang liit nito sa ganitong dami ng miyembro. Nagiging kapaki-pakinabang ang protocol na gumagamit ng delta kapag daan-daan na ang miyembro o kapag detalyado ang state ng mga posisyon.

Pag-isipang mabuti ang pag-save ng `party` sa `FileStorage`. Nagiging mas komplikado ang pagpapanatili ng data sa pagitan ng mga session kapag umalis ang may awtoridad at kailangang ilipat ang state. Idagdag lamang ito kung kailangan sa disenyo ng laro, at planuhin muna kung paano hahawakan ang ganitong sitwasyon.

## Pagsubok sa script [#test-it]

I-upload ang world at sumali sa iisang instance mula sa dalawa o higit pang client (ibang mga manlalaro o pangalawang account). Sa sariling client lamang nilo-load ng Build & Test ang world.

1. Nakalista sa label ng party sa bawat client ang lahat ng miyembro ayon sa network ID.
2. Pindutin ang Attack sa client na walang awtoridad. Tataas ang XP nito sa bawat client matapos ilapat ng may awtoridad ang aksiyon.
3. Pasalihin ang isang bagong manlalaro. Lalabas siya sa party sa level 1.
4. Paalisin ang manlalarong may awtoridad. Ang may kasunod na pinakamababang network ID ang papalit, pananatilihin ang party at aalisin ang manlalarong umalis.

## Validator ng Script [#validator]

I-paste ang `NetworkedRpg.cs` sa [Validator ng Script](../../validator.mdx) sa context na **World**. Nakadeklara rito ang mga event sa laro na `OnPlayerJoined` at `OnPlayerLeft`.

Ang `PartyMember` ay isang struct na may `[Serializable]` at binubuo ng mga primitive na type, kaya maaaring ideklara ang `List<PartyMember>` na may `[WasmSerialized]`. Gaya ng bawat custom na type na puwedeng i-serialize, idinedeklara ito bilang `partial` para makagawa ang CCK ng code na nagse-save nito.

## Mga posibleng dagdag [#extending-it]

| Dagdag | Ideya |
| --- | --- |
| Pagpapanatili ng party sa pagitan ng mga session | Isinusulat ng may awtoridad ang `party` sa `FileStorage` sa bawat broadcast, at ginagamit ng susunod na may awtoridad ang `Load()` paglipat ng awtoridad sa kaniya. Pagpasiyahan kung sa world o sa mga partikular na user nakaugnay ang state. |
| Mga kalabang NPC | I-simulate ang mga ito sa client na may awtoridad. Bahagi ng `party` ang mga NPC na may flag bit para sa negatibong `netId`, at walang aksiyon mula sa client ang maaaring tumarget sa mga ito. |
| Inventory at mga loot drop | Itago ang mga item sa hiwalay na array para sa bawat miyembro (hindi na magiging plain struct ang `PartyMember` kung may array itong field) at magpadala ng delta kapag may loot na bumagsak. |
| Chat ng party | Gumamit ng tag na `MSG_CHAT` na may string na isinusulat gamit ang `BufferWriter.Write(string)`. Muli itong ibo-broadcast ng may awtoridad, kaya makakapag-filter ito ng spam. |

## Buong source code [#full-source]

Puwede ring i-download ang script bilang [/assets/examples/world/NetworkedRpg.cs](/assets/examples/world/NetworkedRpg.cs).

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

Tinatalakay sa [Networking](../../networking.md) ang SendType, pagtukoy sa tatanggap at mga limitasyon sa laki ng mensahe. Nakalista sa seksiyon ng [mga event ng manlalaro](../../events.md#player-events) ang `OnPlayerJoined` at `OnPlayerLeft`, na ginagamit sa paglipat ng awtoridad. Para sa mas simpleng state machine na may iisang may awtoridad, tingnan ang [Larong turn-based](turn-based.md).
