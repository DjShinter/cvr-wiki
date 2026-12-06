---
title: Rollespill over nettverk
description: Et rollespill for flere spillere i samme verden, der spilleren med lavest nettverks-ID styrer gruppen. Medlemmene får XP, går opp i nivå og ser hverandres figurverdier i et synkronisert øyeblikksbilde.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

I denne flerspillerversjonen av [Rollespill](rpg.md) kan opptil 64 spillere danne én gruppe i en verden. Spilleren med styringsrett har den gjeldende gruppetilstanden (`List<PartyMember>`) og behandler alle handlinger. Når de andre spillerne sender forespørsler i form av `MSG_ATTACK`, `MSG_REST` eller `MSG_JOIN_REQUEST`, kontrollerer spilleren med styringsrett forespørslene, utfører handlingene og sender et fullstendig øyeblikksbilde til alle. Hver klient bruker `Player.GetAllPlayers()` til å finne spilleren med lavest nettverks-ID, som får styringsretten.

Gruppetilstanden ligger bare i minnet, så den varer så lenge minst én spiller med det siste øyeblikksbildet er i instansen. Når alle har forlatt instansen, er tilstanden borte. Bruk `FileStorage` hvis du vil bevare tilstanden lenger. Skriptet bruker `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` og `Networking`.

## Sceneoppsett [#scene-setup]

Legg til to TMP-tekstfelt. Bruk `partyLabel` til figurverdiene for alle medlemmene og `statusLabel` til tilbakemeldinger på handlingene. Legg til knappene Attack og Rest og koble dem til de to metodene merket med `[ExternallyVisible]`, henholdsvis `OnAttackClicked` og `OnRestClicked`. Legg til en `NetworkedRpg`-komponent på verdenens rotobjekt.

## Valg av spiller med styringsrett [#authority-model]

`Networking.GetInstanceOwner()` ville vært det naturlige valget for å finne spilleren som skal ha styringsrett. I gjeldende spillbuild er metoden en plassholder som ikke returnerer en faktisk spiller, så en sammenligning som `GetInstanceOwner() == LocalPlayer.PlayerObject` blir aldri sann på noen klient. Skriptet velger derfor spilleren selv ved å la `GetAuthority()` gå gjennom `Player.GetAllPlayers()` og returnere spilleren med lavest nettverks-ID. Alle klientene får de samme nettverks-ID-ene fra serveren og kommer dermed fram til samme spiller. Rekkefølgen i `GetAllPlayers()` varierer mellom klientene og kan ikke brukes til å velge spilleren.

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
| 1 | `MSG_JOIN_REQUEST` | vilkårlig spiller → spilleren med styringsrett | Tomt |
| 2 | `MSG_STATE` | spilleren med styringsrett → alle | Antall medlemmer som `int`, deretter 18 byte per medlem |
| 3 | `MSG_ATTACK` | vilkårlig spiller → spilleren med styringsrett | Tomt |
| 4 | `MSG_REST` | vilkårlig spiller → spilleren med styringsrett | Tomt |

Dataene for hvert medlem opptar 18 byte.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

For fire spillere blir øyeblikksbildet på 77 byte, fordelt på 1 byte for meldingskoden, 4 byte for antallet og 4 × 18 byte for medlemsdataene. Skriptet oppretter `BufferWriter` med nøyaktig den kapasiteten (`5 + party.Count * 18`), og bufferen kan vokse ved behov.

## Designvalg [#design-notes]

Lagre gruppetilstanden i en kompakt struktur (`PartyMember`) med bare de feltene som skal synkroniseres. Hold Unity-håndtak som `Player` og `Transform` utenfor tilstanden som sendes. Send `netId`, slik at mottakeren kan slå opp spilleren lokalt med `Player.GetAllPlayers()` ved behov. Bruk `GetNetworkId()` til å identifisere en spiller innenfor én økt. På tvers av økter bruker du `GetUserId()`, som krever tillatelsen `AccessUserIdentity`. Bruk aldri `GetUsername()` til å identifisere spilleren, siden brukernavn kan endres.

Gruppen består når styringsretten går over til en annen spiller. Når en spiller forlater instansen, sender `OnPlayerLeft` spilleren som argument til `IsAuthority(player)`. Dermed hopper sjekken over spilleren, som fortsatt kan stå i listen mens hendelsen behandles. Hvis spilleren som forlot instansen, hadde styringsrett, blir sjekken nå sann for spilleren med nest lavest nettverks-ID. På den klienten tar skriptet utgangspunkt i det sist mottatte øyeblikksbildet, legger til den lokale spilleren ved behov, fjerner medlemmet som forlot instansen og sender det oppdaterte øyeblikksbildet til alle.

Øyeblikksbilder kan erstatte hverandre. Hvis `MSG_JOIN_REQUEST` fra en ny spiller krysser en `MSG_STATE` underveis, mottar spilleren to øyeblikksbilder like etter hverandre, og det siste blir gjeldende.

Godta bare `MSG_STATE` fra spilleren som har styringsrett. Kontroller at `sender == GetAuthority()` før du endrer tilstanden, og sjekk tabellgrensene når du leser meldingen. En ondsinnet avsender kan oppgi `count = 2147483647`, så sett en rimelig øvre grense for antallet, her 64, før du tildeler minne.

Send tilstanden til alle bare når den faktisk endres, for eksempel når et angrep treffer, når en spiller blir med eller forlater instansen, eller når styringsretten går over til en annen spiller. Unngå å sende for hvert bilde. For en gruppe av denne størrelsen er et fullstendig øyeblikksbilde lite nok og enklere å håndtere enn separate endringer for hver figurverdi. Det begynner å lønne seg å sende bare endringene når gruppen har flere hundre medlemmer eller tilstanden inneholder detaljerte posisjonsdata.

Avklar hvordan tilstanden skal overføres når spilleren med styringsrett forlater instansen, før du lagrer `party` med `FileStorage`. Varig lagring gjør overføringen mer komplisert og bør bare brukes hvis spilldesignet krever det.

## Kontroll i validatoren [#validator]

Velg konteksten **World** i [validatoren](../../validator.mdx) og lim inn `NetworkedRpg.cs`. Skriptet definerer de to spillhendelsene `OnPlayerJoined` og `OnPlayerLeft`.

Fordi `PartyMember` er en struktur merket med `[Serializable]` og bare har felt av primitive typer, kan `List<PartyMember>` merkes med `[WasmSerialized]`. Som for alle egendefinerte typer som kan serialiseres, gjør deklarasjonen `partial` at CCKs kildekodegenerator kan utvide strukturen.

## Utvidelser [#extending-it]

| Utvidelse | Idé |
| --- | --- |
| Varig lagring av gruppen | La spilleren med styringsrett skrive `party` til `FileStorage` hver gang spilleren sender tilstanden til alle, og la den neste spilleren lese tilstanden med `Load()` når styringsretten overføres. Avgjør om tilstanden skal tilhøre verdenen eller bestemte brukere. |
| Fiendtlige NPC-er | Simuler NPC-ene på klienten til spilleren med styringsrett. Legg dem i `party` med fortegnsbiten satt i `netId`, og sørg for at ingen klienthandlinger kan ha dem som mål. |
| Inventar og bytte | Hold gjenstandene i en egen tabell for hvert medlem, siden et tabellfelt ville gjort at `PartyMember` ikke lenger var en enkel struktur. Send bare endringen når det dukker opp bytte. |
| Gruppechat | Bruk meldingskoden `MSG_CHAT` og skriv teksten som en streng med `BufferWriter.Write(string)`. La spilleren med styringsrett videresende meldingen til alle, slik at klienten kan filtrere bort spam. |

## Fullstendig kildekode [#full-source]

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

## Videre lesing [#related]

[Nettverk](../../networking.md) beskriver SendType, adressering og MTU, mens oversikten over [nettverkshendelser](../../events.md#networking-events) tar for seg `OnPlayerJoined` og `OnPlayerLeft`, som skriptet bruker ved overføring av styringsretten. [Turbasert spill](turn-based.md) viser en enklere tilstandsmaskin der én spiller har styringsrett.
