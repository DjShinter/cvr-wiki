---
title: RPG met netwerksynchronisatie
description: "Multiplayer-RPG voor werelden: de speler met het laagste netwerk-ID leidt de groep. Leden verdienen XP, stijgen in niveau en zien elkaars statistieken."
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "24d9ba3af489"
---

Dit is de multiplayerversie van de [RPG](rpg.md), waarin maximaal 64 spelers samen een groep vormen in een wereld. Eén speler beheert de gedeelde speltoestand (`List<PartyMember>`) en verwerkt elke actie. De overige spelers sturen verzoeken met `MSG_ATTACK`, `MSG_REST` of `MSG_JOIN_REQUEST`. De beslissende client controleert de verzoeken, voert de acties uit en verstuurt een volledige momentopname naar iedereen. De speler met het laagste netwerk-ID bepaalt de speltoestand. Elke client zoekt die speler zelf op via `Player.GetAllPlayers()`. De toestand blijft alleen in het geheugen bewaard zolang iemand met de laatste momentopname in de instantie aanwezig is. Zodra iedereen vertrekt, gaat die toestand verloren. Voeg permanente opslag via `FileStorage` toe als de speltoestand langer bewaard moet blijven. Het script gebruikt `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` en `Networking` en is bedoeld voor een wereld.

## Scèneconfiguratie [#scene-setup]

Voeg twee TMP-labels toe, `partyLabel` met de statistieken van alle groepsleden en `statusLabel` voor het resultaat van acties. Voeg ook de knoppen Attack en Rest toe en koppel ze in die volgorde aan de met `[ExternallyVisible]` gemarkeerde methoden `OnAttackClicked` en `OnRestClicked`. Plaats de component `NetworkedRpg` op een GameObject in de wereld en sleep beide labels naar de component.

## Toewijzing van het spelbeheer [#authority-model]

`Networking.GetInstanceOwner()` lijkt geschikt om te bepalen welke speler de speltoestand beheert, maar in de huidige build is deze methode een tijdelijke implementatie die geen echte speler teruggeeft. Een controle als `GetInstanceOwner() == LocalPlayer.PlayerObject` is daardoor op geen enkele client waar. Het script wijst zelf de beslissende client aan. `GetAuthority()` geeft de speler met het laagste netwerk-ID uit `Player.GetAllPlayers()` terug. Omdat de server de netwerk-ID's toewijst en alle clients dezelfde ID's zien, komen ze allemaal bij dezelfde speler uit. Gebruik hiervoor niet de volgorde van `GetAllPlayers()`, want die verschilt per client.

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

## Berichtprotocol [#message-protocol]

| Tag | Berichtnaam | Afzender → ontvanger | Payload |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | elke client → beslissende client | (geen) |
| 2 | `MSG_STATE` | beslissende client → alle clients | aantal groepsleden als `int` + 18 bytes per groepslid |
| 3 | `MSG_ATTACK` | elke client → beslissende client | (geen) |
| 4 | `MSG_REST` | elke client → beslissende client | (geen) |

Per groepslid zijn 18 bytes nodig.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Een momentopname van vier spelers beslaat 77 bytes, met 1 byte voor de tag, 4 bytes voor het aantal groepsleden en 4 × 18 bytes voor hun gegevens. De `BufferWriter` krijgt bij het aanmaken precies die capaciteit (`5 + party.Count * 18`) en groeit zo nodig verder.

## Ontwerpkeuzes [#design-notes]

Bewaar de groepstoestand in een compacte struct (`PartyMember`) met alleen de velden die gesynchroniseerd worden. Laat objectreferenties zoals `Player` en `Transform` buiten de gesynchroniseerde gegevens, omdat ze alleen betekenis hebben op de client die ze bewaart. Verstuur `netId` en zoek zo nodig de bijbehorende speler lokaal op via `Player.GetAllPlayers()`. Identificeer spelers met `GetNetworkId()` (per sessie) of `GetUserId()` (blijvend, vereist `AccessUserIdentity`). Gebruik nooit `GetUsername()`, omdat gebruikersnamen kunnen veranderen.

De groep blijft bestaan bij overdracht van het spelbeheer. Zodra een speler vertrekt, roept `OnPlayerLeft` de methode `IsAuthority(player)` aan met de vertrekkende speler als uitzondering, omdat die tijdens de gebeurtenis nog in de lijst kan staan. Als de speler die de toestand bepaalt is vertrokken, slaagt de controle nu op de client van de speler met het laagste resterende netwerk-ID. Die client beschikt al over de laatst ontvangen momentopname, voegt de eigen speler toe als die ontbreekt, verwijdert het vertrekkende groepslid en verstuurt de bijgewerkte toestand naar iedereen. Momentopnamen mogen elkaar overschrijven. Kruist een `MSG_JOIN_REQUEST` van een speler die later aansluit onderweg een `MSG_STATE`, dan krijgt die speler twee momentopnamen kort na elkaar en geldt de tweede.

Accepteer `MSG_STATE` alleen van de huidige beslissende client. Controleer vóór elke wijziging met `sender == GetAuthority()` of de afzender klopt en controleer bij ontvangst de arraygrenzen. Een kwaadwillende afzender kan bijvoorbeeld `count = 2147483647` opgeven. Begrens dat aantal vóór de geheugenallocatie tot een redelijke waarde (hier 64).

Verstuur alleen een momentopname naar iedereen bij een daadwerkelijke wijziging van de toestand (een rake aanval, een aankomende of vertrekkende speler of een overdracht van het spelbeheer). Doe dit nooit elk frame. Op deze schaal is een volledige momentopname klein genoeg en eenvoudiger dan afzonderlijke wijzigingen per statistiek. Protocollen die alleen wijzigingen versturen, worden interessant bij honderden groepsleden of bij gedetailleerde positiegegevens.

Bepaal zorgvuldig of `party` via `FileStorage` bewaard moet blijven. Permanente opslag maakt de overdracht van de speltoestand bij vertrek van de beslissende speler ingewikkelder. Voeg opslag daarom alleen toe als het spelontwerp daar om vraagt en werk eerst uit hoe de overdracht zal verlopen.

## Testprocedure [#test-it]

Upload de wereld en betreed dezelfde instantie vanaf minstens twee clients (andere spelers of tweede accounts). Build & Test laadt de wereld alleen op de eigen client.

1. Controleer of het groepslabel op elke client alle groepsleden vermeldt op basis van hun netwerk-ID.
2. Druk op Attack op een client die de speltoestand niet bepaalt. De XP van die speler stijgt op alle clients zodra de beslissende client de actie verwerkt.
3. Laat een nieuwe speler aansluiten. Die verschijnt in de groep met niveau 1.
4. Laat de speler die de toestand bepaalt vertrekken. De speler met het laagste resterende netwerk-ID neemt het beheer over, behoudt de groep en verwijdert het vertrokken groepslid.

## Scriptvalidator [#validator]

Plak `NetworkedRpg.cs` in de [scriptvalidator](../../validator.mdx) met de context **World**. Het script definieert de spelgebeurtenissen `OnPlayerJoined` en `OnPlayerLeft`.

`PartyMember` is een struct met het attribuut `[Serializable]` en bevat primitieve waarden, zodat `List<PartyMember>` het attribuut `[WasmSerialized]` kan krijgen. Net als elk eigen serialiseerbaar type is de struct gedeclareerd als `partial`, zodat de CCK de benodigde code voor de opslag kan genereren.

## Uitbreidingen [#extending-it]

| Uitbreiding | Idee |
| --- | --- |
| Behoud van de groep tussen sessies | Laat de beslissende client bij elke verzending van een momentopname `party` wegschrijven naar `FileStorage` en laat een opvolger de groep bij de overdracht laden via `Load()`. Bepaal of de toestand bij de wereld hoort of bij specifieke gebruikers. |
| Vijandelijke NPC's | Simuleer deze op de beslissende client. Neem de NPC's op in `party` met een vlagbit dat `netId` negatief maakt. Geen enkele clientactie kan op een van deze NPC's gericht worden. |
| Inventaris en buit | Bewaar voorwerpen in een aparte array per groepslid (een arrayveld zou betekenen dat `PartyMember` geen eenvoudige struct meer is) en verstuur de wijziging zodra er buit valt. |
| Groepschat | Gebruik een tag `MSG_CHAT` met een tekenreeks die via `BufferWriter.Write(string)` wordt geschreven. De beslissende client stuurt het bericht door naar iedereen en kan zo spam filteren. |

## Volledige broncode [#full-source]

Het script is ook te downloaden via [/assets/examples/world/NetworkedRpg.cs](/assets/examples/world/NetworkedRpg.cs).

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

## Verwante onderwerpen [#related]

[Netwerkcommunicatie](../../networking.md) behandelt SendType, adressering en limieten voor berichtgroottes. Bij de [spelergebeurtenissen](../../events.md#player-events) staan `OnPlayerJoined` en `OnPlayerLeft`, die de overdracht van het beheer aansturen. [Beurtspel](turn-based.md) toont een eenvoudigere toestandsmachine waarin één speler de toestand bepaalt.
