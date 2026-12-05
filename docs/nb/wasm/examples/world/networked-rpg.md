---
title: Rollespill over nettverk
description: Et rollespill for flere spillere i en verden. Spilleren med lavest nettverks-ID styrer gruppa, og medlemmene får XP, går opp i nivå og ser hverandres figurverdier gjennom et synkronisert øyeblikksbilde.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

Dette er flerspillerversjonen av [Rollespill](rpg.md), med ei felles gruppe på opptil 64 spillere i en verden. Spilleren med autoritet holder den gjeldende gruppetilstanden (`List<PartyMember>`) og behandler alle handlinger. De andre spillerne sender forespørsler med `MSG_ATTACK`, `MSG_REST` eller `MSG_JOIN_REQUEST`. Spilleren med autoritet validerer forespørslene, utfører handlingene og sender et komplett øyeblikksbilde til alle. Hver klient finner selv spilleren med lavest nettverks-ID fra `Player.GetAllPlayers()` og gir den spilleren autoritet. Tilstanden ligger bare i minnet. Den varer så lenge noen som har det siste øyeblikksbildet, fortsatt er i instansen, og forsvinner når alle har gått ut. Bruk `FileStorage` til varig lagring hvis du vil bevare tilstanden lenger. Skriptet bruker `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` og `Networking`.

## Sceneoppsett

Legg til to TMP-tekstfelt, `partyLabel` for figurverdiene til hvert medlem og `statusLabel` for tilbakemelding på handlinger. Legg til knappene Attack og Rest og koble dem til metodene `OnAttackClicked` og `OnRestClicked`, som er merket med `[ExternallyVisible]`. Legg en `NetworkedRpg`-komponent på rotobjektet i verdenen.

## Autoritetsmodell

`Networking.GetInstanceOwner()` ville vært det naturlige valget for å finne spilleren som skal ha autoritet. I gjeldende spillbygg er metoden en plassholder som ikke returnerer noen faktisk spiller. En sjekk som `GetInstanceOwner() == LocalPlayer.PlayerObject` er derfor aldri sann på noen klient. Skriptet velger selv hvem som har autoritet. `GetAuthority()` returnerer spilleren med lavest nettverks-ID fra `Player.GetAllPlayers()`. Serveren tildeler nettverks-ID-ene, og alle klientene ser de samme ID-ene og velger dermed samme spiller. Unngå å bruke rekkefølgen fra `GetAllPlayers()`, som varierer fra klient til klient.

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

## Meldingsprotokoll

| Meldingskode | Navn | Fra → til | Meldingsinnhold |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | hvem som helst → spilleren med autoritet | (tomt) |
| 2 | `MSG_STATE` | spilleren med autoritet → alle | gruppestørrelse som `int` + 18 byte per medlem |
| 3 | `MSG_ATTACK` | hvem som helst → spilleren med autoritet | (tomt) |
| 4 | `MSG_REST` | hvem som helst → spilleren med autoritet | (tomt) |

Hvert medlem tar 18 byte.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Et øyeblikksbilde med fire spillere tar 77 byte. Meldingskoden tar 1 byte, antallet tar 4 byte, og medlemmene tar 4 × 18 byte. Skriptet oppretter `BufferWriter` med akkurat den kapasiteten (`5 + party.Count * 18`), og bufferen vokser ved behov.

## Designvalg

Lagre gruppetilstanden i en kompakt struktur (`PartyMember`) med bare feltene som skal synkroniseres. Hold Unity-håndtak som `Player` og `Transform` utenfor den synkroniserte tilstanden. Send `netId` og slå opp spilleren lokalt med `Player.GetAllPlayers()` når du trenger den. Bruk `GetNetworkId()` for identitet innenfor én økt eller `GetUserId()` for identitet på tvers av økter (krever `AccessUserIdentity`). Unngå `GetUsername()` fordi brukernavn kan endres.

Gruppa består når en annen spiller overtar autoriteten. Når en spiller forlater instansen, sender `OnPlayerLeft` spilleren til `IsAuthority(player)` som den som skal utelates fra sjekken. Spilleren kan fortsatt stå på lista mens hendelsen behandles. Hvis spilleren som gikk ut, hadde autoritet, er det nå spilleren med nest lavest nettverks-ID som består sjekken. Den nye spilleren med autoritet har allerede det siste øyeblikksbildet den mottok, legger seg selv til ved behov, fjerner medlemmet som gikk ut og sender øyeblikksbildet på nytt. Et nytt øyeblikksbilde kan erstatte det forrige. Hvis en ny spillers `MSG_JOIN_REQUEST` krysser en `MSG_STATE` underveis, mottar spilleren to øyeblikksbilder rett etter hverandre, og det siste gjelder.

Godta bare `MSG_STATE` fra spilleren som har autoritet. Sjekk `sender == GetAuthority()` før du endrer noe, og sjekk tabellgrensene når du leser meldingen. En ondsinnet avsender kan oppgi `count = 2147483647`, så sett en rimelig øvre grense (64 her) før du tildeler minne.

Send tilstanden til alle bare når den faktisk endres, for eksempel ved et treff, når en spiller blir med eller går ut, eller når en annen spiller overtar autoriteten. Unngå å sende ved hvert bilde. Et komplett øyeblikksbilde er enkelt å håndtere og lite nok for denne gruppestørrelsen. Det begynner å lønne seg å sende bare endringene når du har flere hundre medlemmer eller synkroniserer detaljerte posisjonsdata.

Tenk gjennom hva som skal skje med `party` før du lagrer den med `FileStorage`. Varig lagring påvirker hvordan tilstanden overføres når spilleren med autoritet går ut. Legg det bare til hvis spillet trenger det, og planlegg først hvordan overføringen skal fungere.

## Validator

Lim inn `NetworkedRpg.cs` i [validatoren](../../validator.mdx) med konteksten **World**. Skriptet definerer spillhendelsene `OnPlayerJoined` og `OnPlayerLeft`.

`PartyMember` er en `[Serializable]`-struktur med primitive typer, slik at `List<PartyMember>` kan merkes med `[WasmSerialized]`. Som andre egendefinerte typer som kan serialiseres, er strukturen deklarert som `partial` slik at CCKs kildekodegenerator kan utvide den.

## Utvidelser

| Utvidelse | Idé |
| --- | --- |
| Gruppe som beholdes mellom økter | Spilleren med autoritet skriver `party` til `FileStorage` hver gang tilstanden sendes til alle. Neste spiller som overtar, leser tilstanden med `Load()`. Avgjør om tilstanden tilhører verdenen eller bestemte brukere. |
| Fiendtlige NPC-er | La spilleren med autoritet simulere dem. NPC-ene ligger i `party` med fortegnsbiten satt i `netId`, og ingen klienthandlinger kan ha dem som mål. |
| Inventar og bytte | Hold gjenstandene i en egen tabell per medlem. Et tabellfelt ville gjort at `PartyMember` ikke lenger var en enkel struktur. Send bare endringen når det dukker opp bytte. |
| Gruppechat | Bruk meldingskoden `MSG_CHAT` med en streng skrevet med `BufferWriter.Write(string)`. Spilleren med autoritet videresender meldingen til alle og kan dermed filtrere bort spam. |

## Fullstendig kildekode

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

## Relatert

[Nettverk](../../networking.md) beskriver SendType, adressering og MTU. Avsnittet om [nettverkshendelser](../../events.md#networking-events) dekker `OnPlayerJoined` og `OnPlayerLeft`, som brukes når en annen spiller overtar autoriteten. Se [Turbasert spill](turn-based.md) for en enklere tilstandsmaskin der én spiller har autoritet.
