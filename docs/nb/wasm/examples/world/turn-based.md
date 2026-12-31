---
title: Turbasert spill
description: "Tre på rad for to spillere i verdener: spilleren med lavest nettverks-ID har styringsrett, kontrollerer alle trekk og sender brettets tilstand til alle."
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "3803cce71134"
---

Dette er et brett med 3 × 3 ruter for tre på rad. De to spillerne med lavest nettverks-ID får henholdsvis X og O. Spilleren med lavest nettverks-ID har styringsrett og godkjenner alle trekk (altså X så lenge X er i instansen). Når en spiller klikker på en rute, sender klienten en `MSG_MOVE`-melding til spilleren med styringsrett, som utfører trekket hvis det er lovlig og sender den nye tilstanden til alle. Eksemplet viser et lite, komplett turbasert spill med én spiller som har styringsrett. Det er laget for verdener. Skriptet bruker bare kall som også er tilgjengelige for propper, men et felles spillebrett hører hjemme i verdenen.

## Sceneoppsett [#scene-setup]

Opprett en Canvas-komponent i verdenen med knapper i et rutenett på 3 × 3. La On Click () på hver knapp kalle `OnCellClicked(int)` på `TurnBasedGame`-komponenten. Skriv inn et fast heltallsargument i hver oppføring, fra `0` for ruten øverst til venstre til `8` for ruten nederst til høyre.

Gi hver rute et underordnet objekt med `TextMeshProUGUI`, legg `TurnBasedGame`-komponenten på et GameObject i verdenen og fyll ut tabellen `Cell Labels` i rekkefølge fra 0 til 8. Legg til et tekstfelt, `statusLabel` (TMP), som viser hvem som har tur og hvem som vinner, samt en Reset-knapp koblet til `OnResetClicked`. Begge metodene knappene kaller, er `public` og har attributtet `[ExternallyVisible]`.

## Meldingsprotokoll [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Alle meldinger bruker `SendType.Reliable`. Meldinger om trekk og tilbakestilling fra andre spillere går bare til spilleren med styringsrett (`new short[] { owner.GetNetworkId() }`, der `owner` er resultatet av `GetAuthority()`), mens øyeblikksbildene fra denne spilleren går til alle (`playerIds: null`). Skriptet bygger hver melding med en `BufferWriter` og leser den med en `BufferReader`.

## Trekkbehandling [#the-authority-loop]

```mermaid
sequenceDiagram
  participant P as Player who is not the authority
  participant O as Authority (lowest network id)
  participant A as All players
  P->>O: clicks a cell, MSG_MOVE
  Note over O: Validate: correct turn, empty cell, no winner yet
  O->>A: apply, then broadcast MSG_STATE
  Note over O: The authority's own click is applied directly, then MSG_STATE goes out
```

Spillerne skriver aldri direkte til brettet på sin egen klient når de klikker. Brettet endres bare av spilleren med styringsrett eller gjennom en innkommende `MSG_STATE`-melding fra denne spilleren. Slik forblir spilltilstanden konsistent selv om visningen hos en annen spiller ligger ett bilde etter.

## Hensyn ved utformingen [#design-notes]

Bare spilleren med styringsrett kan skrive til den delte tilstanden. `Networking.GetInstanceOwner()` kan ikke brukes til å utpeke denne spilleren, fordi metoden i gjeldende spillbuild er en plassholder som ikke returnerer noen reell spiller. Derfor kjører hver klient `GetAuthority()`, som velger spilleren med lavest nettverks-ID blant dem `Player.GetAllPlayers()` returnerer. Nettverks-ID-ene kommer fra serveren og er like på alle klienter, slik at alle velger samme spiller. Metodene som endrer brettet (`ApplyMove`, `ResetLocal`), kalles bare i en gren der `IsAuthority()` er oppfylt eller i en meldingsbehandler for en melding spilleren med styringsrett har mottatt. `OnCellClicked` endrer bare `board[]` direkte når spilleren som klikker, har styringsrett. Denne kodeveien er beregnet på spillerens egne klikk, så ikke la andre spillere bruke den.

Kontroller avsenderen av alle innkommende meldinger. Avvis `MSG_STATE` fra enhver avsender som ikke er spilleren `GetAuthority()` returnerer, slik at en annen klient ikke kan forfalske meldingen og skrive over brettet. Ved `MSG_MOVE` bestemmes symbolet (X eller O) ut fra avsenderens Player-identitet, aldri ut fra det klienten selv oppgir.

Skriptet sender `MSG_STATE` én gang per lovlige trekk i stedet for hvert bilde. To spillere som klikker i vanlig tempo, genererer dermed bare noen få meldinger i minuttet. Spilleren med styringsrett sender også tilstanden til alle fra `OnPlayerJoined`, slik at spillere som kommer inn senere, får gjeldende tilstand med en gang. Når en spiller forlater instansen, sender `OnPlayerLeft` spilleren til `IsAuthority(player)` som den som skal ignoreres (spilleren kan fortsatt stå i listen mens hendelsen behandles). Hvis spilleren hadde styringsrett, overtar dermed spilleren med nest lavest nettverks-ID og sender straks brettets tilstand til alle på nytt. Trekk sendes med `SendType.Reliable` i stedet for `SendType.Unreliable`, fordi en mistet melding betyr et tapt trekk og en frustrert spiller.

Ikke prøv å sortere samtidige trekk etter tidsstempel. Det er rekkefølgen på klienten med styringsrett som gjelder, og trekk som kommer sent fram, kontrolleres mot brettets tilstand på mottakstidspunktet. `Player.GetAllPlayers()` returnerer spillerne i ulik rekkefølge på hver klient, så bruk aldri plasseringen i listen til å tildele roller. `BindPlayers()` sorterer i stedet etter nettverks-ID og kjører på nytt ved `OnPlayerJoined` og `OnPlayerLeft`.

Unity viser ikke private felt med `[WasmSerialized]`, så brettet er tomt ved hver innlasting. Hvis du vil sette opp en teststilling i Inspector, deklarerer du feltet som `[SerializeField] private byte[] board = new byte[9];`.

## Testing [#test-it]

Spillet krever to spillere. Last derfor opp verdenen og gå inn i samme instans fra to klienter (med en annen spiller eller en konto til). Build & Test laster bare verdenen på din egen klient.

1. Kontroller at statusfeltet viser «X's turn». Klikk på en rute fra klienten som har X. Det skal vises en X på begge klienter.
2. Gjør neste trekk fra den andre klienten, som har O. Klikk utenfor egen tur eller på en opptatt rute skal ikke ha noen virkning.
3. Få tre på rad slik at vinnerbeskjeden vises, og trykk deretter på Reset.
4. La en annen klient komme inn midt i spillet. Brettet på den klienten viser gjeldende tilstand så snart klientens kopi av verdenen er klar.

## Validering [#validator]

Lim inn `TurnBasedGame.cs` i [validatoren](../../validator.mdx) med konteksten **World**. Skriptet definerer spillhendelsene `OnPlayerJoined` og `OnPlayerLeft`.

## Mulige utvidelser [#extending-it]

| Utvidelse | Idé |
| --- | --- |
| Mer enn to spillere | Sett tilskuerne i en lobbykø med `Queue<Player>`, slik at de kan overta X eller O når en plass blir ledig. |
| Omkamp | Vis en knapp med teksten «Spille igjen?» etter en seier. La knappen sende `MSG_RESET`. |
| Tilskuervisning | Spillere som ikke deltar, kan bare se brettet. `MyMarker` returnerer 0, og klikkene deres har ingen virkning. |
| Håndtering av frakobling | Hvis X forlater spillet midt i en runde, lar du neste spiller i køen overta og sender tilstanden til alle. |
| Tidsgrense per trekk | La spilleren med styringsrett håndheve en tidsgrense på 30 sekunder per tur. Spilleren som har tur, taper hvis trekket ikke gjøres innen fristen. |

## Fullstendig kildekode [#full-source]

Du kan også laste ned skriptet fra [/assets/examples/world/TurnBasedGame.cs](/assets/examples/world/TurnBasedGame.cs).

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class TurnBasedGame : WasmBehaviour
{
    public TextMeshProUGUI[] cellLabels = new TextMeshProUGUI[9];
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private byte[] board = new byte[9];
    [WasmSerialized] private byte currentTurn = 1;
    [WasmSerialized] private byte winner;

    private Player _playerX;
    private Player _playerO;

    private const byte MSG_MOVE  = 1;
    private const byte MSG_STATE = 2;
    private const byte MSG_RESET = 3;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        BindPlayers();
        RefreshCells();
        RefreshStatus();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    public void OnPlayerJoined(Player player) { BindPlayers(); if (IsAuthority()) BroadcastState(); }
    public void OnPlayerLeft(Player player)
    {
        BindPlayers(player);
        RefreshStatus();
        if (IsAuthority(player)) BroadcastState(); // the next authority takes over
    }

    // Bind each cell's Button.onClick here with a static int argument 0..8.
    [ExternallyVisible]
    public void OnCellClicked(int idx)
    {
        if (winner != 0) return;
        if (idx < 0 || idx >= 9 || board[idx] != 0) return;

        byte me = MyMarker();
        if (me == 0 || me != currentTurn) return;

        if (IsAuthority())
        {
            ApplyMove(idx, me);
            BroadcastState();
        }
        else
        {
            SendMove(idx);
        }
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        if (!IsAuthority()) { SendReset(); return; }
        ResetLocal();
        BroadcastState();
    }

    // --- logic ---

    private void ApplyMove(int idx, byte marker)
    {
        if (idx < 0 || idx >= 9 || board[idx] != 0 || marker == 0) return;
        board[idx] = marker;
        byte w = CheckWinner();
        if (w != 0) { winner = w; }
        else { currentTurn = (byte)(3 - marker); }
        RefreshCells();
        RefreshStatus();
    }

    private void ResetLocal()
    {
        for (int i = 0; i < 9; i++) board[i] = 0;
        currentTurn = 1; winner = 0;
        RefreshCells(); RefreshStatus();
    }

    private byte CheckWinner()
    {
        int[,] lines = new int[,] { {0,1,2},{3,4,5},{6,7,8},{0,3,6},{1,4,7},{2,5,8},{0,4,8},{2,4,6} };
        for (int i = 0; i < lines.GetLength(0); i++)
        {
            byte a = board[lines[i, 0]], b = board[lines[i, 1]], c = board[lines[i, 2]];
            if (a != 0 && a == b && b == c) return a;
        }
        return 0;
    }

    // --- networking ---

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MSG_MOVE:
                r.Read(out int moveIdx);
                if (!IsAuthority()) return;
                if (sender == null) return;
                byte marker = (sender == _playerX) ? (byte)1 : (sender == _playerO ? (byte)2 : (byte)0);
                if (marker != currentTurn || winner != 0) return;
                ApplyMove(moveIdx, marker);
                BroadcastState();
                break;

            case MSG_STATE:
                if (IsAuthority()) return;
                Player owner = GetAuthority();
                if (owner == null || sender == null || sender != owner) return;
                for (int i = 0; i < 9; i++) { r.Read(out byte v); board[i] = v; }
                r.Read(out byte turnByte);
                r.Read(out byte winByte);
                currentTurn = turnByte; winner = winByte;
                RefreshCells(); RefreshStatus();
                break;

            case MSG_RESET:
                if (!IsAuthority()) return;
                if (sender != _playerX && sender != _playerO) return;
                ResetLocal();
                BroadcastState();
                break;
        }
    }

    private void SendMove(int idx)
    {
        Player owner = GetAuthority();
        if (owner == null) return;
        using var w = new BufferWriter(8);
        w.Write(MSG_MOVE);
        w.Write(idx);
        Networking.SendMessage(w,
            new short[] { owner.GetNetworkId() }, SendType.Reliable);
    }

    private void SendReset()
    {
        Player owner = GetAuthority();
        if (owner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_RESET);
        Networking.SendMessage(w,
            new short[] { owner.GetNetworkId() }, SendType.Reliable);
    }

    private void BroadcastState()
    {
        using var w = new BufferWriter(20);
        w.Write(MSG_STATE);
        for (int i = 0; i < 9; i++) w.Write(board[i]);
        w.Write(currentTurn);
        w.Write(winner);
        Networking.SendMessage(w, null, SendType.Reliable);
    }

    // --- players ---

    // X and O are the two players with the lowest network ids, so every client agrees.
    // GetAllPlayers lists players in a different order on each client.
    private void BindPlayers(Player ignore = null)
    {
        _playerX = null; _playerO = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            short id = p.GetNetworkId();
            if (_playerX == null || id < _playerX.GetNetworkId()) { _playerO = _playerX; _playerX = p; }
            else if (_playerO == null || id < _playerO.GetNetworkId()) _playerO = p;
        }
    }

    private byte MyMarker()
    {
        Player me = LocalPlayer.PlayerObject;
        if (me == null) return 0;
        if (_playerX == me) return 1;
        if (_playerO == me) return 2;
        return 0;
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

    private void RefreshCells()
    {
        if (cellLabels == null) return;
        for (int i = 0; i < 9 && i < cellLabels.Length; i++)
        {
            if (cellLabels[i] == null) continue;
            cellLabels[i].text = board[i] == 1 ? "X" : board[i] == 2 ? "O" : "";
        }
    }

    private void RefreshStatus()
    {
        if (statusLabel == null) return;
        if (winner == 1) { statusLabel.text = "X wins!"; return; }
        if (winner == 2) { statusLabel.text = "O wins!"; return; }
        bool full = true;
        for (int i = 0; i < 9; i++) if (board[i] == 0) { full = false; break; }
        if (full) { statusLabel.text = "Draw."; return; }
        statusLabel.text = currentTurn == 1 ? "X's turn" : "O's turn";
    }
}
```

## Videre lesing [#related]

[Nettverk](../../networking.md) forklarer mønsteret der spilleren med lavest nettverks-ID får styringsrett. I avsnittet om [spillerhendelser](../../events.md#player-events) finner du `OnPlayerJoined` og `OnPlayerLeft`. Et enklere nettverkssynkronisert eksempel med én verdi finner du i [Eksempel 06: Nettverkssynkronisert teller](../06-networked-counter.md).
