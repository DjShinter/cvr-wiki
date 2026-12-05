---
title: RPG met netwerksynchronisatie
description: Een RPG voor meerdere spelers in een wereld. De speler met het laagste netwerk-ID beheert de groep. Groepsleden verdienen XP, stijgen in niveau en zien elkaars statistieken dankzij een gesynchroniseerde momentopname.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

Dit is de multiplayerversie van de [RPG](rpg.md), met één groep van maximaal 64 spelers in een wereld. Eén speler is de beheerder. Die bewaart de leidende versie van de speltoestand (`List<PartyMember>`) en verwerkt elke actie. Andere spelers sturen verzoeken met `MSG_ATTACK`, `MSG_REST` of `MSG_JOIN_REQUEST`. De beheerder controleert de verzoeken, voert ze uit en stuurt een volledige momentopname naar iedereen. Elke client bepaalt met `Player.GetAllPlayers()` wie het laagste netwerk-ID heeft en dus de beheerder is. De toestand staat alleen in het geheugen en blijft beschikbaar zolang er iemand met de laatste momentopname in de instantie zit. De toestand verdwijnt zodra iedereen vertrekt. Wil je die langer bewaren, gebruik dan `FileStorage`. Het script gebruikt `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` en `Networking`.

## De scène instellen

Voeg twee TMP-labels toe, `partyLabel` voor de statistieken van alle groepsleden en `statusLabel` voor het resultaat van acties. Voeg de knoppen Attack en Rest toe en koppel ze aan de methoden met `[ExternallyVisible]`, respectievelijk `OnAttackClicked` en `OnRestClicked`. Zet een `NetworkedRpg`-component op het hoofdobject van de wereld.

## Hoe het beheer werkt

`Networking.GetInstanceOwner()` ligt voor de hand om de beheerder te bepalen. In de huidige build is het een stub die geen echte speler teruggeeft. Een controle als `GetInstanceOwner() == LocalPlayer.PlayerObject` levert daardoor op elke client false op. Het script kiest zelf een beheerder. `GetAuthority()` haalt met `Player.GetAllPlayers()` de speler met het laagste netwerk-ID op. De server deelt de netwerk-ID's uit en elke client ziet dezelfde ID's, dus alle clients kiezen dezelfde speler. De volgorde van `GetAllPlayers()` verschilt per client. Gebruik die volgorde daarom niet om de beheerder te kiezen.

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

## Berichtprotocol

| Tag | Naam | Van → naar | Payload |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | elke speler → beheerder | (geen) |
| 2 | `MSG_STATE` | beheerder → iedereen | aantal groepsleden als `int` + 18 bytes per groepslid |
| 3 | `MSG_ATTACK` | elke speler → beheerder | (geen) |
| 4 | `MSG_REST` | elke speler → beheerder | (geen) |

Elk groepslid neemt 18 bytes in beslag.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Een momentopname met vier spelers is 77 bytes. De tag neemt 1 byte in, het aantal groepsleden 4 bytes en de groepsleden samen 4 × 18 bytes. De `BufferWriter` begint met precies die capaciteit (`5 + party.Count * 18`) en groeit zo nodig.

## Ontwerpkeuzes

Sla de groepstoestand op in een compacte struct (`PartyMember`) met alleen de velden die je echt synchroniseert. Houd Unity-referenties zoals `Player` en `Transform` buiten de gesynchroniseerde toestand. Verstuur `netId` en zoek de speler zo nodig lokaal op via `Player.GetAllPlayers()`. Gebruik voor de identiteit `GetNetworkId()` (per sessie) of `GetUserId()` (blijvend, vereist `AccessUserIdentity`). Gebruikersnamen kunnen veranderen, dus gebruik daarvoor nooit `GetUsername()`.

De groep blijft bestaan als het beheer overgaat naar een andere speler. Als iemand vertrekt, geeft `OnPlayerLeft` de vertrekkende speler mee aan `IsAuthority(player)` om die speler buiten beschouwing te laten. Tijdens de gebeurtenis kan die namelijk nog in de spelerslijst staan. Als de beheerder vertrekt, komt de speler die daarna het laagste netwerk-ID heeft door die controle. Die speler heeft de laatst ontvangen momentopname al, voegt zichzelf toe als die nog ontbreekt, verwijdert het vertrekkende groepslid en stuurt de bijgewerkte toestand rond. Momentopnamen mogen elkaar overschrijven. Als het `MSG_JOIN_REQUEST` van een speler die later aansluit onderweg een `MSG_STATE` kruist, krijgt die speler kort na elkaar twee momentopnamen en geldt de tweede.

Accepteer `MSG_STATE` alleen van de huidige beheerder. Controleer `sender == GetAuthority()` voordat je de toestand wijzigt en controleer bij ontvangst of de gegevens binnen de grenzen van de array vallen. Een kwaadwillende afzender kan `count = 2147483647` opgeven. Stel daarom een redelijke bovengrens in (hier 64) voordat je geheugen reserveert.

Stuur alleen een bericht naar iedereen als de toestand echt verandert, bijvoorbeeld als een aanval raakt, als iemand aansluit of vertrekt of als het beheer wordt overgedragen. Verstuur dus geen bericht per frame. Op deze schaal is één volledige momentopname klein genoeg en eenvoudiger dan losse wijzigingen per statistiek. Alleen wijzigingen versturen loont vanaf honderden groepsleden of als je posities nauwkeurig bijhoudt.

Bedenk eerst of je `party` in `FileStorage` wilt bewaren. Opslag maakt de overdracht van de speltoestand ingewikkelder wanneer de beheerder vertrekt. Werk eerst uit hoe die overdracht moet verlopen en voeg opslag alleen toe als je spel die nodig heeft.

## Scriptvalidator

Plak `NetworkedRpg.cs` in de [scriptvalidator](../../validator.mdx) en kies **World** als context. Het script definieert de spelgebeurtenissen `OnPlayerJoined` en `OnPlayerLeft`.

`PartyMember` is een struct met `[Serializable]` die alleen primitieve waarden bevat. Daardoor kun je `List<PartyMember>` markeren met `[WasmSerialized]`. Net als elk eigen serialiseerbaar type is de struct `partial`, zodat de brongenerator van de CCK hem kan uitbreiden.

## Uitbreidingen

| Uitbreiding | Idee |
| --- | --- |
| De groep bewaren tussen sessies | De beheerder schrijft `party` bij elke verzending naar `FileStorage`. De volgende beheerder laadt de groep met `Load()` zodra die het overneemt. Bepaal of de toestand bij de wereld of bij bepaalde gebruikers hoort. |
| Vijandelijke NPC's | Laat de client van de beheerder de NPC's simuleren. Ze staan in `party` met een vlagbit waardoor `netId` negatief is. Clients kunnen hun acties niet op deze NPC's richten. |
| Inventaris en buit | Bewaar voor elk groepslid de voorwerpen in een aparte array. Met een array als veld zou `PartyMember` geen eenvoudige struct meer zijn. Verstuur alleen de wijziging als er buit valt. |
| Groepschat | Gebruik een tag `MSG_CHAT` en schrijf de tekenreeks met `BufferWriter.Write(string)`. De beheerder stuurt het bericht door naar iedereen en kan zo spam tegenhouden. |

## Volledige broncode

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

## Zie ook

[Netwerkcommunicatie](../../networking.md) behandelt SendType, adressering en de MTU. De sectie [netwerkgebeurtenissen](../../events.md#networking-events) beschrijft `OnPlayerJoined` en `OnPlayerLeft`, die de overdracht van het beheer regelen. Zie [Beurtspel](turn-based.md) voor een eenvoudigere toestandsmachine met één beheerder.
