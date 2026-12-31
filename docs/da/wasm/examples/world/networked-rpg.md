---
title: Netværksbaseret rollespil
description: Et rollespil for flere spillere i en verden, hvor spilleren med det laveste netværks-id styrer gruppen, og medlemmerne optjener XP, stiger i niveau og ser hinandens spilværdier via et synkroniseret øjebliksbillede.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "597ec4b47e64"
---

I denne flerspillerversion af [rollespillet](rpg.md) kan op til 64 spillere danne en fælles gruppe i en verden. Én styrende spiller har den gældende tilstand (`List<PartyMember>`) og behandler alle handlinger. De øvrige spillere sender anmodninger med `MSG_ATTACK`, `MSG_REST` eller `MSG_JOIN_REQUEST`. Den styrende spiller kontrollerer og udfører dem og sender et komplet øjebliksbillede til alle. Hver klient finder selv den styrende spiller, som er spilleren med det laveste netværks-id fra `Player.GetAllPlayers()`. Tilstanden findes kun i hukommelsen og bevares, så længe en spiller med det seneste øjebliksbillede stadig er i instansen. Når alle har forladt den, går tilstanden tabt. Tilføj vedvarende lagring med `FileStorage`, hvis du vil bevare tilstanden i længere tid. Scriptet er beregnet til en verden og bruger `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` og `Networking`.

## Sceneopsætning [#scene-setup]

Tilføj to TMP-tekstfelter, `partyLabel` til visning af alle gruppemedlemmernes spilværdier og `statusLabel` til visning af handlingernes resultat. Tilføj også to knapper, Attack og Rest, og knyt dem til metoderne med attributten `[ExternallyVisible]`, henholdsvis `OnAttackClicked` og `OnRestClicked`. Placér komponenten `NetworkedRpg` på et GameObject i verdenen, og træk begge tekstfelter ind i komponentens felter.

## Valg af styrende spiller [#authority-model]

`Networking.GetInstanceOwner()` ville være det oplagte valg til at finde den styrende spiller. I det aktuelle klientbuild er metoden dog en pladsholder, som ikke returnerer en reel spiller. En kontrol som `GetInstanceOwner() == LocalPlayer.PlayerObject` er derfor aldrig sand på nogen klient. Scriptet vælger selv den styrende spiller. `GetAuthority()` returnerer spilleren med det laveste netværks-id fra `Player.GetAllPlayers()`. Da serveren tildeler id'erne, og alle klienter ser de samme id'er, når alle frem til samme spiller. Undgå at bruge rækkefølgen fra `GetAllPlayers()`, da den varierer fra klient til klient.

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

## Beskedprotokol [#message-protocol]

| Mærke | Navn | Afsender → modtager | Nyttedata |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | enhver spiller → den styrende spiller | (ingen) |
| 2 | `MSG_STATE` | den styrende spiller → alle | Gruppens størrelse som `int` + 18 byte pr. medlem |
| 3 | `MSG_ATTACK` | enhver spiller → den styrende spiller | (ingen) |
| 4 | `MSG_REST` | enhver spiller → den styrende spiller | (ingen) |

Dataene for hvert medlem fylder 18 byte.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Et øjebliksbillede for fire spillere fylder 77 byte, fordelt på én mærkebyte, fire byte til antallet af medlemmer og 4 × 18 byte til medlemsdata. Scriptet opretter `BufferWriter` med netop den kapacitet (`5 + party.Count * 18`), og bufferen vokser efter behov.

## Designvalg [#design-notes]

Gem gruppens tilstand i en kompakt struct (`PartyMember`), der kun indeholder de felter, som skal synkroniseres. Objektreferencer som `Player` og `Transform` skal holdes ude af de synkroniserede data, da de kun har betydning på den klient, der har dem. Send `netId`, og slå spilleren op lokalt med `Player.GetAllPlayers()`, når der er brug for referencen. Identificér spilleren med `GetNetworkId()` (pr. session) eller `GetUserId()` (på tværs af sessioner, kræver `AccessUserIdentity`). Brug aldrig `GetUsername()` til identifikation, da brugernavne kan ændre sig.

Gruppen består, når styringen skifter. Når en spiller forlader instansen, kalder `OnPlayerLeft` metoden `IsAuthority(player)`, så den spiller, der forlader instansen, udelades fra valget. Spilleren kan nemlig stadig stå på listen, mens hændelsen behandles. Hvis det var den styrende spiller, der forlod instansen, opfylder spilleren med det næstlaveste netværks-id nu betingelsen. Den nye styrende spiller har allerede det senest modtagne øjebliksbillede, føjer sig selv til gruppen, hvis det er nødvendigt, fjerner den spiller, der forlod instansen, og sender tilstanden til alle igen. Øjebliksbilleder må overskrive hinanden. Hvis en ny spillers `MSG_JOIN_REQUEST` krydser en `MSG_STATE` på netværket, modtager spilleren to tilstande kort efter hinanden, og den sidste gælder.

Acceptér kun `MSG_STATE` fra den aktuelle styrende spiller, og kontrollér `sender == GetAuthority()`, før noget ændres. Kontrollér også arrayets grænser ved modtagelse. En ondsindet afsender kan angive `count = 2147483647`, så sæt en rimelig øvre grænse (her 64), før der allokeres hukommelse.

Send kun tilstanden til alle, når den faktisk ændrer sig (et angreb rammer, en spiller kommer ind i eller forlader instansen, eller styringen overdrages), og aldrig for hvert billede. Et komplet øjebliksbillede er enklere end særskilte delopdateringer af hver spilværdi og fylder stadig lidt med denne gruppestørrelse. Protokoller med delopdateringer begynder at betale sig ved flere hundrede medlemmer eller detaljerede positionsdata.

Overvej nøje, om `party` skal gemmes med `FileStorage`. Vedvarende lagring gør det mere kompliceret at overdrage tilstanden, når den styrende spiller forlader instansen. Tilføj kun lagring, hvis spillets design kræver det, og planlæg først, hvordan overdragelsen skal foregå.

## Test af spillet [#test-it]

Upload verdenen, og tilslut to eller flere klienter til samme instans (andre spillere eller ekstra konti). Build & Test indlæser kun verdenen på din egen klient.

1. Kontrollér, at tekstfeltet for gruppen på hver klient viser alle medlemmer med deres netværks-id.
2. Tryk på Attack på en klient, der ikke styrer gruppen. Spillerens XP stiger på alle klienter, når den styrende spiller har udført handlingen.
3. Lad en ny spiller træde ind i instansen. Spilleren vises i gruppen på niveau 1.
4. Lad den styrende spiller forlade instansen. Spilleren med det næstlaveste netværks-id overtager styringen, bevarer gruppen og fjerner den spiller, der forlod instansen.

## Validering [#validator]

Indsæt `NetworkedRpg.cs` i [validatoren](../../validator.mdx), og vælg konteksten **World**. Scriptet definerer metoder til spilhændelserne `OnPlayerJoined` og `OnPlayerLeft`.

`PartyMember` er en struct med attributten `[Serializable]` og felter af primitive typer, så `List<PartyMember>` kan markeres med `[WasmSerialized]`. Ligesom alle brugerdefinerede serialiserbare typer er den erklæret `partial`, så CCK kan generere koden til at gemme den.

## Udvidelser [#extending-it]

| Udvidelse | Idé |
| --- | --- |
| Bevarelse af gruppen på tværs af sessioner | Lad den styrende spiller skrive `party` til `FileStorage`, hver gang tilstanden sendes til alle, og lad en senere styrende spiller indlæse den med `Load()` ved overtagelsen. Beslut, om tilstanden tilhører verdenen eller bestemte brugere. |
| Fjendtlige NPC'er | Simulér dem på den styrende spillers klient. NPC'erne indgår i `party` med fortegnsbitten i `netId` sat, så deres id er negativt. Ingen handlinger fra klienterne kan rettes mod dem. |
| Inventar og bytte | Gem genstandene i et separat array pr. medlem (et arrayfelt ville forhindre `PartyMember` i at være en simpel struct), og send en delopdatering, når der uddeles bytte. |
| Gruppechat | Brug mærket `MSG_CHAT` til en streng skrevet med `BufferWriter.Write(string)`. Den styrende spiller sender den videre til alle og kan dermed filtrere spam fra. |

## Komplet kildekode [#full-source]

Kildekoden kan også hentes som [/assets/examples/world/NetworkedRpg.cs](/assets/examples/world/NetworkedRpg.cs).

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

## Relaterede sider [#related]

Siden om [netværk](../../networking.md) gennemgår SendType, adressering og grænser for beskedstørrelser. Afsnittet om [spillerhændelser](../../events.md#player-events) beskriver `OnPlayerJoined` og `OnPlayerLeft`, som bruges ved overdragelse af styringen. Se [Turbaseret spil](turn-based.md) for en enklere tilstandsmaskine med én styrende spiller.
