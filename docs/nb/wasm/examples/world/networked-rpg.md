---
title: Rollespill over nettverk
description: "Flerspillerrollespill i en verden der spilleren med lavest nettverks-ID styrer gruppen. Medlemmene får XP, går opp i nivå og ser hverandres figurverdier."
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "24d9ba3af489"
---

I flerspillerversjonen av [Rollespill](rpg.md) kan opptil 64 spillere danne en felles gruppe i en verden. Én spiller har styringsrett, holder på gruppens gjeldende tilstand (`List<PartyMember>`) og behandler alle handlinger. De andre spillerne sender forespørsler med `MSG_ATTACK`, `MSG_REST` eller `MSG_JOIN_REQUEST`. Spilleren med styringsrett validerer og utfører handlingene og sender et fullstendig øyeblikksbilde til alle. Hver klient finner selv spilleren med lavest nettverks-ID via `Player.GetAllPlayers()` og gir vedkommende styringsrett. Tilstanden finnes bare i minnet og varer så lenge en spiller med det siste øyeblikksbildet er i instansen. Når alle har forlatt instansen, går den tapt. Bruk varig lagring med `FileStorage` hvis tilstanden skal bevares lenger. Skriptet bruker `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` og `Networking` og er skrevet for bruk i verdener.

## Sceneoppsett [#scene-setup]

Legg til to TMP-tekstfelt, `partyLabel` for figurverdiene til alle medlemmene og `statusLabel` for tilbakemelding på handlinger. Legg også til to knapper, Attack og Rest, og koble dem til metodene med attributtet `[ExternallyVisible]`, henholdsvis `OnAttackClicked` og `OnRestClicked`. Legg en `NetworkedRpg`-komponent på et GameObject i verdenen, og dra inn begge tekstfeltene.

## Modell for styringsrett [#authority-model]

Det naturlige valget for å finne spilleren som skal ha styringsrett, ville vært `Networking.GetInstanceOwner()`. I gjeldende spillbuild er metoden en plassholder som ikke gir noen faktisk spiller, så en sjekk som `GetInstanceOwner() == LocalPlayer.PlayerObject` blir aldri sann på noen klient. Skriptet velger derfor spilleren selv. `GetAuthority()` returnerer spilleren med lavest nettverks-ID fra `Player.GetAllPlayers()`. Serveren tildeler nettverks-ID-ene, og alle klientene ser de samme ID-ene og velger dermed samme spiller. Rekkefølgen i `GetAllPlayers()` varierer mellom klientene og kan ikke brukes til dette.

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

## Meldingsprotokoll [#message-protocol]

| Meldingskode | Navn | Fra → til | Meldingsinnhold |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | hvilken som helst spiller → spilleren med styringsrett | (tomt) |
| 2 | `MSG_STATE` | spilleren med styringsrett → alle | Antall gruppemedlemmer som `int` + 18 byte per medlem |
| 3 | `MSG_ATTACK` | hvilken som helst spiller → spilleren med styringsrett | (tomt) |
| 4 | `MSG_REST` | hvilken som helst spiller → spilleren med styringsrett | (tomt) |

Dataene for hvert medlem opptar 18 byte.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Et øyeblikksbilde for fire spillere tar 77 byte, fordelt på én byte for meldingskoden, fire byte for antallet og 4 × 18 byte for medlemmene. Skriptet oppretter en `BufferWriter` med akkurat den kapasiteten (`5 + party.Count * 18`), og bufferen vokser ved behov.

## Designvalg [#design-notes]

Lagre gruppens tilstand som en kompakt struktur (`PartyMember`) med bare feltene du faktisk synkroniserer. Objektreferanser som `Player` og `Transform` har bare betydning på klienten som holder dem, så utelat dem fra tilstanden som synkroniseres. Send `netId` og slå opp spilleren lokalt med `Player.GetAllPlayers()` når du trenger spilleren. Bruk `GetNetworkId()` til å identifisere en spiller innenfor en økt eller `GetUserId()` på tvers av økter (krever `AccessUserIdentity`). Unngå alltid `GetUsername()` til dette formålet fordi brukernavn kan endres.

Gruppen bevares når styringsretten overføres. Når en spiller forlater instansen, kaller `OnPlayerLeft` metoden `IsAuthority(player)` med spilleren som skal utelates fra sjekken, fordi vedkommende fortsatt kan være oppført mens hendelsen behandles. Hvis spilleren som forlot instansen, hadde styringsrett, blir sjekken nå sann på klienten til spilleren med nest lavest nettverks-ID. Den klienten har allerede det siste øyeblikksbildet den mottok, så den legger til sin egen spiller hvis vedkommende mangler, fjerner medlemmet som forlot instansen, og sender tilstanden på nytt til alle. Øyeblikksbilder kan erstatte hverandre. Hvis en ny spillers `MSG_JOIN_REQUEST` krysser en `MSG_STATE` underveis, mottar spilleren to tilstander like etter hverandre, og den andre blir gjeldende.

Godta bare `MSG_STATE` fra spilleren som har styringsrett. Sjekk `sender == GetAuthority()` før du endrer noe, og kontroller tabellgrensene ved mottak. En ondsinnet avsender kan oppgi `count = 2147483647`, så begrens antallet til en rimelig verdi (her 64) før du tildeler minne.

Send tilstanden til alle bare når den faktisk endres, for eksempel når et angrep treffer, når en spiller blir med eller forlater instansen, eller når styringsretten overføres. Unngå å sende for hvert bilde. For en gruppe av denne størrelsen er et fullstendig øyeblikksbilde lite nok og enklere å håndtere enn separate endringer for hver figurverdi. Protokoller som bare sender endringer, begynner å lønne seg ved flere hundre medlemmer eller når tilstanden inneholder detaljerte posisjonsdata.

Tenk gjennom overføringen av styringsrett før du lagrer `party` med `FileStorage`. Varig lagring påvirker hvordan tilstanden må overføres når spilleren med styringsrett forlater instansen. Bruk derfor varig lagring bare hvis spilldesignet krever det, og avklar først hvordan overføringen skal fungere.

## Testing [#test-it]

Last opp verdenen og bli med i samme instans fra to eller flere klienter (andre spillere eller ekstra kontoer). Build & Test laster bare verdenen på din egen klient.

1. Kontroller at gruppens tekstfelt på hver klient viser alle medlemmene etter nettverks-ID.
2. Trykk på Attack på en klient som ikke har styringsrett. Spillerens XP øker på alle klientene når spilleren med styringsrett har utført handlingen.
3. La en ny spiller bli med. Spilleren dukker opp i gruppen på nivå 1.
4. La spilleren med styringsrett forlate instansen. Spilleren med nest lavest nettverks-ID tar over, beholder gruppen og fjerner spilleren som dro.

## Validering [#validator]

Lim inn `NetworkedRpg.cs` i [validatoren](../../validator.mdx) med konteksten **World**. Skriptet definerer spillhendelsene `OnPlayerJoined` og `OnPlayerLeft`.

`PartyMember` er en struktur med attributtet `[Serializable]` og primitive felt, slik at `List<PartyMember>` kan merkes med `[WasmSerialized]`. Som alle egendefinerte typer som kan serialiseres, er strukturen deklarert som `partial`, slik at CCK kan generere koden som lagrer den.

## Mulige utvidelser [#extending-it]

| Utvidelse | Idé |
| --- | --- |
| Varig lagring av gruppen på tvers av økter | Spilleren med styringsrett skriver `party` til `FileStorage` hver gang tilstanden sendes til alle. En senere spiller med styringsrett leser den med `Load()` ved overtakelse. Avgjør om tilstanden skal tilhøre verdenen eller bestemte brukere. |
| Fiendtlige NPC-er | Simuler dem på klienten til spilleren med styringsrett. NPC-ene inngår i `party` med fortegnsbiten satt i `netId`, og ingen klienthandlinger kan ha dem som mål. |
| Inventar og bytte | Hold gjenstandene i en egen tabell for hvert medlem (med et tabellfelt ville `PartyMember` ikke lenger vært en enkel struktur), og send bare endringen når bytte dukker opp. |
| Gruppechat | Bruk meldingskoden `MSG_CHAT` med en streng som skrives med `BufferWriter.Write(string)`. Spilleren med styringsrett videresender meldingen til alle og kan dermed filtrere bort spam. |

## Fullstendig kildekode [#full-source]

Du kan også laste ned [/assets/examples/world/NetworkedRpg.cs](/assets/examples/world/NetworkedRpg.cs).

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

## Videre lesning [#related]

[Nettverk](../../networking.md) dekker SendType, adressering og grenser for meldingsstørrelsen. Avsnittet om [spillerhendelser](../../events.md#player-events) beskriver `OnPlayerJoined` og `OnPlayerLeft`, som styrer overføringen av styringsrett. [Turbasert spill](turn-based.md) viser en enklere tilstandsmaskin der én spiller har styringsrett.
