---
title: RPG met netwerksynchronisatie
description: In deze RPG voor meerdere spelers in een wereld beheert de speler met het laagste netwerk-ID de groep. Groepsleden verdienen XP, stijgen in niveau en zien elkaars statistieken doordat de clients die met een momentopname synchroniseren.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

In deze multiplayerversie van de [RPG](rpg.md) vormen maximaal 64 spelers samen een groep in een wereld. De client van één speler bepaalt de gedeelde speltoestand, houdt die bij in een `List<PartyMember>` en verwerkt alle acties. De andere spelers sturen verzoeken met `MSG_ATTACK`, `MSG_REST` of `MSG_JOIN_REQUEST`. De beslissende client controleert die verzoeken, voert ze uit en deelt daarna een volledige momentopname met alle spelers. Elke client gebruikt `Player.GetAllPlayers()` om zelfstandig vast te stellen wie het laagste netwerk-ID heeft en daarmee de speltoestand bepaalt. De speltoestand staat alleen in het geheugen en blijft beschikbaar zolang er een speler met de laatste momentopname in de instantie aanwezig is. Zodra de laatste speler vertrekt, gaat de speltoestand verloren. Gebruik `FileStorage` als de toestand langer bewaard moet blijven. Het script maakt gebruik van `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` en `Networking`.

## Scèneconfiguratie [#scene-setup]

Maak twee TMP-labels aan. Laat `partyLabel` de statistieken van alle groepsleden tonen en `statusLabel` het resultaat van acties. Voeg de knoppen Attack en Rest toe en koppel ze in die volgorde aan de methoden met het attribuut `[ExternallyVisible]`, `OnAttackClicked` en `OnRestClicked`. Voeg de component `NetworkedRpg` toe aan het hoofdobject van de wereld.

## Toewijzing van het spelbeheer [#authority-model]

`Networking.GetInstanceOwner()` ligt voor de hand om te bepalen wie de speltoestand beheert, maar deze methode is in de huidige build van het spel een stub die geen echte speler teruggeeft. Daardoor is een vergelijking als `GetInstanceOwner() == LocalPlayer.PlayerObject` op geen enkele client waar en moet het script zelf een speler aanwijzen. Daarvoor selecteert `GetAuthority()` uit de resultaten van `Player.GetAllPlayers()` de speler met het laagste netwerk-ID. Omdat de server de netwerk-ID's toewijst en alle clients dezelfde ID's zien, komen ze allemaal bij dezelfde speler uit. Baseer de keuze nooit op de volgorde die `GetAllPlayers()` teruggeeft, want die verschilt per client.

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
| 2 | `MSG_STATE` | beslissende client → alle clients | aantal groepsleden als `int`, gevolgd door 18 bytes per groepslid |
| 3 | `MSG_ATTACK` | elke client → beslissende client | (geen) |
| 4 | `MSG_REST` | elke client → beslissende client | (geen) |

De gegevens van een groepslid beslaan 18 bytes volgens de onderstaande indeling.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Een momentopname van vier spelers beslaat 77 bytes, waarvan 1 byte voor de tag, 4 bytes voor het aantal groepsleden en 4 × 18 bytes voor hun gegevens. De `BufferWriter` krijgt bij het aanmaken precies de benodigde capaciteit (`5 + party.Count * 18`) en kan zo nodig groeien.

## Ontwerpkeuzes [#design-notes]

Gebruik voor de speltoestand van de groep een compacte struct (`PartyMember`) met alleen de velden die de clients synchroniseren. Laat Unity-referenties zoals `Player` en `Transform` weg uit de gesynchroniseerde gegevens. Verstuur `netId`, zodat clients de bijbehorende speler zo nodig lokaal kunnen opzoeken via `Player.GetAllPlayers()`. Identificeer spelers met `GetNetworkId()` binnen een sessie of met `GetUserId()` voor een blijvend ID, waarvoor het recht `AccessUserIdentity` nodig is. Gebruik daarvoor nooit `GetUsername()`, omdat gebruikersnamen kunnen veranderen.

Ook als een andere speler de speltoestand gaat bepalen, blijft de groep bestaan. Bij vertrek geeft `OnPlayerLeft` de vertrekkende speler mee aan `IsAuthority(player)`, zodat de controle die speler overslaat als die tijdens de afhandeling van de gebeurtenis nog in de spelerslijst staat. Vertrekt de speler die de speltoestand bepaalt, dan slaagt de controle op de client met het laagste resterende netwerk-ID. Die client werkt verder met de laatst ontvangen momentopname, voegt de eigen speler toe als die nog ontbreekt, verwijdert het vertrekkende groepslid en stuurt de bijgewerkte momentopname naar iedereen. Een nieuw ontvangen momentopname mag de vorige overschrijven. Kruist het `MSG_JOIN_REQUEST` van een speler die later aansluit onderweg een `MSG_STATE`, dan ontvangt die speler kort na elkaar twee momentopnamen en geldt de tweede.

Accepteer `MSG_STATE` alleen van de speler die op dat moment de speltoestand bepaalt. Verifieer de afzender met `sender == GetAuthority()` voordat de speltoestand verandert en controleer bij ontvangst of de gegevens binnen de grenzen van de array vallen. Omdat een kwaadwillende afzender `count = 2147483647` kan opgeven, moet de code het aantal vóór de geheugenallocatie begrenzen tot een redelijke waarde, in dit voorbeeld 64.

Stuur alleen een bericht naar alle spelers wanneer de speltoestand daadwerkelijk verandert, dus nooit elk frame. Dat is bijvoorbeeld het geval bij een rake aanval, bij vertrek of aankomst van een speler of bij overdracht van het beheer. Op deze schaal is een volledige momentopname klein genoeg en eenvoudiger dan afzonderlijke wijzigingen per statistiek. Alleen wijzigingen doorgeven wordt aantrekkelijk zodra de groep honderden leden telt of het spel gedetailleerde positiegegevens bijhoudt.

Weeg af of het de moeite waard is om `party` via `FileStorage` te bewaren. Permanente opslag maakt de overdracht van de speltoestand ingewikkelder wanneer de speler vertrekt die de speltoestand bepaalt. Werk eerst uit hoe die overdracht met opslag verloopt en voeg opslag alleen toe als het spelontwerp daarom vraagt.

## Scriptvalidator [#validator]

Plak `NetworkedRpg.cs` voor validatie in de [scriptvalidator](../../validator.mdx) en stel de context in op **World**. In het script zijn de spelgebeurtenissen `OnPlayerJoined` en `OnPlayerLeft` gedefinieerd.

Doordat de struct `PartyMember` het attribuut `[Serializable]` heeft en alleen primitieve waarden bevat, kan `List<PartyMember>` het attribuut `[WasmSerialized]` krijgen. Zoals bij elk zelfgedefinieerd serialiseerbaar type is de struct gedeclareerd als `partial`, zodat de brongenerator van de CCK het type kan uitbreiden.

## Uitbreidingen [#extending-it]

| Uitbreiding | Idee |
| --- | --- |
| Behoud van de groep tussen sessies | Laat de beslissende client bij elke verzending van de momentopname `party` wegschrijven naar `FileStorage` en laat de opvolgende client de groep met `Load()` laden zodra die het overneemt. Bepaal of de speltoestand bij de wereld of bij specifieke gebruikers hoort. |
| Vijandelijke NPC's | Simuleer de NPC's op de beslissende client en neem ze op in `party`, waarbij een vlagbit `netId` negatief maakt. Zorg dat geen enkele client een actie op een van die NPC's kan richten. |
| Inventaris en buit | Houd de voorwerpen van elk groepslid bij in een aparte array, want met een array als veld zou `PartyMember` geen eenvoudige struct meer zijn. Geef alleen de wijziging door als er buit valt. |
| Groepschat | Voorzie het chatbericht van de tag `MSG_CHAT` en schrijf de tekenreeks met `BufferWriter.Write(string)`. Laat de beslissende client het bericht doorsturen, zodat die spam kan filteren. |

## Volledige broncode [#full-source]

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

De pagina [Netwerkcommunicatie](../../networking.md) behandelt SendType, de adressering en de MTU. Bij de [netwerkgebeurtenissen](../../events.md#networking-events) staan `OnPlayerJoined` en `OnPlayerLeft`, waarop de overdracht van het beheer berust. [Beurtspel](turn-based.md) laat een eenvoudigere toestandsmachine zien waarin één speler de speltoestand bepaalt.
