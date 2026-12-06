---
title: Netværksbaseret rollespil
description: Et rollespil for flere spillere i en verden. Spilleren med det laveste netværks-id styrer gruppen, hvor medlemmerne optjener XP, stiger i niveau og kan se hinandens spilværdier via et synkroniseret øjebliksbillede.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

I denne version af [rollespillet](rpg.md) kan op til 64 spillere danne en gruppe i en verden. Den styrende spiller har den gældende gruppetilstand (`List<PartyMember>`) og behandler alle handlinger. De øvrige spillere sender anmodninger med `MSG_ATTACK`, `MSG_REST` eller `MSG_JOIN_REQUEST`. Den styrende spiller kontrollerer anmodningerne, udfører de godkendte handlinger og sender et komplet øjebliksbillede til alle. Gruppen styres af spilleren med det laveste netværks-id, som hver klient selv finder med `Player.GetAllPlayers()`. Tilstanden ligger kun i hukommelsen, så den bevares, så længe en spiller med det seneste øjebliksbillede er i instansen, og går tabt, når alle har forladt den. Hvis du vil bevare tilstanden længere, kan du gemme den med `FileStorage`. Scriptet benytter `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` og `Networking`.

## Sceneopsætning [#scene-setup]

Tilføj to TMP-tekstfelter, så `partyLabel` viser alle gruppemedlemmernes spilværdier, og `statusLabel` viser resultatet af en handling. Opret knapperne Attack og Rest, og tilknyt de to metoder med attributten `[ExternallyVisible]`, henholdsvis `OnAttackClicked` og `OnRestClicked`. Sæt komponenten `NetworkedRpg` på verdenens rodobjekt.

## Valg af styrende spiller [#authority-model]

Instansejeren ville være det oplagte valg til at styre gruppen. I det aktuelle klientbuild er `Networking.GetInstanceOwner()` dog en pladsholder uden en reel spiller som returværdi. Derfor er en kontrol som `GetInstanceOwner() == LocalPlayer.PlayerObject` aldrig sand på nogen klient. Scriptet vælger selv den styrende spiller med `GetAuthority()`, som returnerer spilleren med det laveste netværks-id fra `Player.GetAllPlayers()`. Da serveren tildeler id'erne, og alle klienter ser de samme id'er, finder de frem til samme spiller. Brug id'erne som grundlag for valget, da rækkefølgen fra `GetAllPlayers()` varierer mellem klienterne.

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
| 2 | `MSG_STATE` | den styrende spiller → alle | Gruppens størrelse som `int` efterfulgt af 18 byte pr. medlem |
| 3 | `MSG_ATTACK` | enhver spiller → den styrende spiller | (ingen) |
| 4 | `MSG_REST` | enhver spiller → den styrende spiller | (ingen) |

Oplysningerne om et gruppemedlem fylder 18 byte.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Med fire spillere fylder øjebliksbilledet 77 byte, fordelt på én mærkebyte, fire byte til antallet af medlemmer og 4 × 18 byte til medlemmernes data. Scriptet opretter `BufferWriter` med netop den kapacitet (`5 + party.Count * 18`), og bufferen kan vokse efter behov.

## Designvalg [#design-notes]

Saml gruppens tilstand i en kompakt struct (`PartyMember`) med netop de felter, der skal synkroniseres. Hold Unity-referencer som `Player` og `Transform` ude af de synkroniserede data ved at sende `netId` og slå spilleren op lokalt med `Player.GetAllPlayers()`, når scriptet skal bruge referencen. Til identifikation inden for den enkelte session bruges `GetNetworkId()`, mens `GetUserId()` giver et id på tværs af sessioner og kræver `AccessUserIdentity`. Undgå `GetUsername()` til identifikation, da et brugernavn kan ændre sig.

Gruppen bevares, selv om styringen skifter. Når en spiller forlader instansen, kalder `OnPlayerLeft` metoden `IsAuthority(player)` med den pågældende spiller som argument. Dermed udelades spilleren fra valget, selv om vedkommende stadig kan stå på listen, mens hændelsen behandles. Forlader den styrende spiller instansen, overtager spilleren med det næstlaveste netværks-id. Den nye styrende spiller tager udgangspunkt i sit senest modtagne øjebliksbillede, føjer sig selv til gruppen, hvis vedkommende mangler, fjerner den spiller, der har forladt instansen, og sender det opdaterede øjebliksbillede til alle. Øjebliksbilleder kan overskrive hinanden, så hvis en ny spillers `MSG_JOIN_REQUEST` krydser en `MSG_STATE` på netværket, modtager spilleren to øjebliksbilleder kort efter hinanden, og det sidste gælder.

Acceptér kun `MSG_STATE` fra den aktuelle styrende spiller ved at kontrollere `sender == GetAuthority()`, før tilstanden ændres. Kontrollér også arrayets grænser, når beskeden modtages. En ondsindet afsender kan angive `count = 2147483647`, så sæt en rimelig øvre grænse for antallet (her 64), før scriptet allokerer hukommelse.

Send kun tilstanden til alle ved en reel ændring, f.eks. når et angreb rammer, en spiller træder ind i eller forlader instansen, eller styringen skifter. Undgå at sende for hvert billede. Med en gruppe af denne størrelse fylder et komplet øjebliksbillede stadig lidt og er enklere at håndtere end særskilte delopdateringer for hver værdi. Delopdateringer begynder at betale sig, når gruppen har flere hundrede medlemmer, eller når tilstanden indeholder detaljerede positionsdata.

Tag stilling til, hvordan tilstanden skal overdrages, når den styrende spiller forlader instansen, før du gemmer `party` i `FileStorage`. Vedvarende lagring gør overdragelsen mere kompleks og bør kun indføres, hvis spillet kræver det.

## Validator [#validator]

Indsæt `NetworkedRpg.cs` i [validatoren](../../validator.mdx) med **World** som kontekst. Scriptet har metoder til spilhændelserne `OnPlayerJoined` og `OnPlayerLeft`.

`PartyMember` er en struct med attributten `[Serializable]` og felter af primitive typer, så `List<PartyMember>` kan markeres med `[WasmSerialized]`. Ligesom andre brugerdefinerede typer, der skal kunne serialiseres, er den erklæret `partial`, så CCK's kildegenerator kan udvide typen.

## Mulige udvidelser [#extending-it]

| Udvidelse | Idé |
| --- | --- |
| Gruppen på tværs af sessioner | Lad den styrende spiller skrive `party` til `FileStorage`, hver gang et øjebliksbillede sendes til alle, og lad den næste styrende spiller indlæse tilstanden med `Load()` ved overdragelsen. Beslut, om tilstanden skal tilhøre verdenen eller bestemte brugere. |
| Fjendtlige NPC'er | Lad den styrende spillers klient simulere NPC'erne. Tilføj dem til `party`, og markér dem med fortegnsbitten i `netId`, så deres id bliver negativt. Handlinger fra klienterne kan ikke rettes mod NPC'erne. |
| Inventar og bytte | Brug et separat array til hvert medlems genstande, så `PartyMember` fortsat kan være en simpel struct uden arrayfelter. Send en delopdatering, når der falder bytte. |
| Gruppechat | Brug mærket `MSG_CHAT` til en besked med en streng skrevet med `BufferWriter.Write(string)`. Lad den styrende spiller sende beskeden videre til alle for at kunne filtrere spam fra. |

## Hele kildekoden [#full-source]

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

Under [Netværk](../../networking.md) står der mere om SendType, adressering og MTU. Afsnittet om [netværkshændelser](../../events.md#networking-events) gennemgår `OnPlayerJoined` og `OnPlayerLeft`, som scriptet bruger til at overdrage styringen. [Turbaseret spil](turn-based.md) viser en enklere tilstandsmaskine med én styrende spiller.
