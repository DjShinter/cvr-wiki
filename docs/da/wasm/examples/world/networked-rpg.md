---
title: Rollespil over netværket
description: Et flerspillerrollespil til verdener, hvor spilleren med det laveste netværks-id styrer gruppen, og medlemmerne optjener XP, stiger i niveau og ser hinandens værdier via et synkroniseret øjebliksbillede.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

Dette er flerspillerversionen af [rollespillet](rpg.md), hvor op til 64 spillere i en verden kan spille sammen i én gruppe. Den styrende spiller vedligeholder gruppens fælles tilstand (`List<PartyMember>`) og behandler alle handlinger. De andre spillere sender en anmodning med `MSG_ATTACK`, `MSG_REST` eller `MSG_JOIN_REQUEST`. Den styrende spiller kontrollerer anmodningen, udfører handlingen og sender et komplet øjebliksbillede til alle. Spilleren med det laveste netværks-id styrer gruppen. Hver klient finder selv frem til spilleren med `Player.GetAllPlayers()`. Tilstanden ligger kun i hukommelsen. Den bevares, så længe en spiller med det seneste øjebliksbillede er i instansen, og forsvinder, når alle forlader den. Brug `FileStorage` til vedvarende lagring, hvis du vil bevare tilstanden længere. Scriptet bruger `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` og `Networking`.

## Opsætning af scenen

Tilføj to TMP-tekstfelter, `partyLabel` til at vise alle gruppemedlemmernes værdier og `statusLabel` til at vise resultatet af handlinger. Tilføj knapperne Attack og Rest, og knyt dem til metoderne med `[ExternallyVisible]`, henholdsvis `OnAttackClicked` og `OnRestClicked`. Tilføj en `NetworkedRpg`-komponent til verdens rodobjekt.

## Valg af styrende spiller

`Networking.GetInstanceOwner()` ville være det oplagte valg til at finde den styrende spiller, men i det aktuelle klientbuild er metoden en pladsholder, der ikke returnerer en rigtig spiller. Derfor giver en kontrol som `GetInstanceOwner() == LocalPlayer.PlayerObject` altid falsk på alle klienter. Scriptet vælger selv den styrende spiller. `GetAuthority()` finder spilleren med det laveste netværks-id blandt dem, `Player.GetAllPlayers()` returnerer. Serveren tildeler netværks-id'erne, og alle klienter ser de samme id'er, så de vælger samme spiller. Undgå at bruge rækkefølgen fra `GetAllPlayers()` til valget, da den varierer fra klient til klient.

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

## Beskedprotokol

| Mærke | Navn | Fra → Til | Datapakke |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | enhver spiller → den styrende spiller | (ingen) |
| 2 | `MSG_STATE` | den styrende spiller → alle | Antal gruppemedlemmer som `int` + 18 byte pr. medlem |
| 3 | `MSG_ATTACK` | enhver spiller → den styrende spiller | (ingen) |
| 4 | `MSG_REST` | enhver spiller → den styrende spiller | (ingen) |

Hvert medlem fylder 18 byte.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Et øjebliksbillede med fire spillere fylder 77 byte. Det består af én mærkebyte, fire byte til antallet og 4 × 18 byte til medlemmerne. `BufferWriter` oprettes med præcis den kapacitet (`5 + party.Count * 18`) og vokser efter behov.

## Overvejelser om designet

Gem gruppens tilstand i en kompakt struct (`PartyMember`), der kun indeholder de felter, du synkroniserer. Hold Unity-referencer som `Player` og `Transform` ude af den fælles tilstand. Send `netId`, og slå spilleren op lokalt med `Player.GetAllPlayers()`, når du har brug for referencen. Identificér spilleren med `GetNetworkId()` inden for en session eller `GetUserId()` på tværs af sessioner, hvilket kræver `AccessUserIdentity`. Undgå `GetUsername()`, fordi brugernavne kan ændre sig.

Gruppen fortsætter, når en anden spiller overtager styringen. Når en spiller forlader instansen, sender `OnPlayerLeft` vedkommende med i kaldet til `IsAuthority(player)`, så spilleren udelades fra valget, selv hvis vedkommende stadig står på listen, mens hændelsen behandles. Hvis den styrende spiller er gået, består spilleren med det næstlaveste netværks-id nu kontrollen. Den nye styrende spiller har allerede det senest modtagne øjebliksbillede, tilføjer sig selv, hvis vedkommende mangler, fjerner spilleren, der er gået, og sender øjebliksbilledet til alle igen. Et nyt øjebliksbillede kan overskrive det forrige. Hvis en ny spillers `MSG_JOIN_REQUEST` krydser en `MSG_STATE` undervejs, modtager den nye spiller to opdateringer kort efter hinanden, og den sidste gælder.

Acceptér kun `MSG_STATE` fra den spiller, der styrer gruppen lige nu. Kontrollér `sender == GetAuthority()`, før du ændrer noget, og tjek arraygrænserne ved modtagelse. En afsender kan forsøge at angive `count = 2147483647`, så sæt en rimelig øvre grænse (64 her), før du allokerer hukommelse.

Send tilstanden, når den ændrer sig, f.eks. når et angreb rammer, en spiller kommer eller går, eller en anden overtager styringen. Undgå at sende for hvert billede. Et komplet øjebliksbillede er enklere end en delopdatering pr. værdi og fylder kun lidt med så få spillere. Delopdateringer begynder at kunne betale sig, når du har flere hundrede medlemmer eller detaljerede positionsdata.

Overvej, om du vil gemme `party` i `FileStorage`. Vedvarende lagring gør det mere kompliceret at overdrage tilstanden, når den styrende spiller forlader instansen. Afklar først, hvad spillet kræver, og tilføj kun lagring, hvis du har brug for den.

## Validator

Indsæt `NetworkedRpg.cs` i [validatoren](../../validator.mdx), og vælg konteksten **World**. Scriptet definerer spilhændelserne `OnPlayerJoined` og `OnPlayerLeft`.

`PartyMember` er en struct med `[Serializable]` og felter af primitive typer. Det gør det muligt at bruge `List<PartyMember>` med `[WasmSerialized]`. Som alle brugerdefinerede typer, der kan serialiseres, er den erklæret `partial`, så CCK's kildegenerator kan udvide den.

## Sådan kan du udvide eksemplet

| Udvidelse | Idé |
| --- | --- |
| Bevar gruppen på tværs af sessioner | Lad den styrende spiller skrive `party` til `FileStorage`, hver gang tilstanden sendes til alle. En spiller, der senere overtager styringen, indlæser den med `Load()`. Afgør, om tilstanden tilhører verdenen eller bestemte brugere. |
| Fjendtlige NPC'er | Lad den styrende spiller simulere dem. NPC'erne indgår i `party` og markeres med et fortegnsbit, der gør `netId` negativt. Handlinger fra klienterne kan ikke rettes mod dem. |
| Inventar og bytte | Gem genstandene i et separat array for hvert medlem. Med et arrayfelt ville `PartyMember` ikke længere være en simpel struct. Send en delopdatering, når der dukker bytte op. |
| Gruppechat | Brug mærket `MSG_CHAT` til at sende en streng, du skriver med `BufferWriter.Write(string)`. Lad den styrende spiller sende beskeden videre til alle, så spam kan filtreres fra. |

## Hele kildekoden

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

## Relaterede sider

[Netværk](../../networking.md) gennemgår SendType, adressering og MTU. Afsnittet om [netværkshændelser](../../events.md#networking-events) beskriver `OnPlayerJoined` og `OnPlayerLeft`, der bruges, når en ny spiller overtager styringen. Se [Turbaseret spil](turn-based.md) for en enklere tilstandsmaskine med én styrende spiller.
