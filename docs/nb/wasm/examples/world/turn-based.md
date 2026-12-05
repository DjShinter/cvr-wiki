---
title: Turbasert spill
description: Tre på rad for to spillere i en verden. Spilleren med lavest nettverks-ID har autoritet, validerer hvert trekk og sender brettet til alle.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

Dette er et tre på rad-brett med 3 × 3 ruter. De to spillerne med lavest nettverks-ID får henholdsvis X og O. Spilleren med lavest nettverks-ID har autoritet og validerer hvert trekk. Det er X så lenge X er i instansen. Når en spiller trykker på en rute, sender klienten `MSG_MOVE` til spilleren med autoritet. Hvis trekket er lovlig, utfører spilleren med autoritet trekket og sender den nye tilstanden til alle. Det er et lite, komplett eksempel på turbasert spill med én spiller som har autoritet. Skriptet bruker bare kall som også er tilgjengelige for rekvisitter, men et felles spillebrett hører hjemme i verdenen.

## Sceneoppsett

Lag et Canvas i verdenen med et rutenett på 3 × 3 knapper. For hver knapp kaller `onClick` metoden `OnCellClicked(int)` på `TurnBasedGame`-komponenten med et fast heltallsargument, fra `0` øverst til venstre til `8` nederst til høyre. Byggeprosessen kobler om kallet til `TriggerScriptEventInt`.

Legg et underordnet objekt med `TextMeshProUGUI` i hver rute, og fyll ut tabellen `cellLabels[]` i rekkefølge fra 0 til 8. Legg til et `statusLabel` (TMP) som viser hvem sin tur det er og hvem som vant, og koble en Reset-knapp til `OnResetClicked`. Begge metodene som knappene kaller, er `public` og merket med `[ExternallyVisible]`.

## Meldingsprotokoll

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Alle meldinger bruker `SendType.Reliable`. Trekk og tilbakestillinger fra andre spillere går bare til spilleren med autoritet (`new short[] { owner.GetNetworkId() }`, der `owner` er resultatet fra `GetAuthority()`). Øyeblikksbilder fra spilleren med autoritet går til alle (`playerIds: null`). Bygg hver melding med en `BufferWriter` og les den med en `BufferReader`.

## Slik behandles et trekk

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

Et klikk fra en annen spiller endrer aldri brettet direkte på den spillerens klient. Brettet endres bare av spilleren med autoritet eller når klienten mottar `MSG_STATE` fra den spilleren. Dermed holder spillet seg konsistent selv om visningen til en annen spiller ligger ett bilde etter.

## Designvalg

Bare spilleren med autoritet kan skrive til den felles tilstanden. `Networking.GetInstanceOwner()` kan ikke brukes til å finne den spilleren fordi metoden er en plassholder som ikke returnerer noen faktisk spiller i gjeldende spillbygg. Hver klient kjører derfor `GetAuthority()`, som velger spilleren med lavest nettverks-ID fra `Player.GetAllPlayers()`. Serveren tildeler nettverks-ID-ene, og de er like på alle klienter, så alle velger samme spiller. Metodene som endrer brettet (`ApplyMove`, `ResetLocal`), kalles bare i en gren der `IsAuthority()` er sann, eller i en meldingsbehandler for en melding spilleren med autoritet har mottatt. `OnCellClicked` endrer `board[]` direkte bare når spilleren med autoritet selv trykker. Hold den veien stengt for alle andre.

Sjekk avsenderen for hver innkommende melding. Godta bare `MSG_STATE` fra spilleren som `GetAuthority()` returnerer, slik at en annen klient ikke kan forfalske meldingen og skrive over brettet. For `MSG_MOVE` avgjør avsenderens Player-identitet om trekket er X eller O. Se bort fra hva klienten selv oppgir.

Skriptet sender `MSG_STATE` én gang per lovlige trekk. For to spillere som spiller i vanlig tempo, blir det bare noen få meldinger i minuttet. Spilleren med autoritet sender også tilstanden til alle fra `OnPlayerJoined`, slik at de som blir med senere, får den med én gang. Når en spiller går ut, sender `OnPlayerLeft` spilleren til `IsAuthority(player)` som den som skal utelates fra sjekken. Spilleren kan fortsatt stå på lista mens hendelsen behandles. Hvis spilleren med autoritet gikk ut, overtar spilleren med nest lavest nettverks-ID og sender straks brettet på nytt. For trekk bruker skriptet `SendType.Reliable` framfor `SendType.Unreliable`. Hvis meldingen går tapt, går også spillerens tur tapt, noe som fort blir frustrerende.

Unngå å sortere samtidige trekk etter tidsstempel. Rekkefølgen hos spilleren med autoritet gjelder, og trekk som kommer sent, valideres mot brettet slik det ser ut når de mottas. `Player.GetAllPlayers()` returnerer spillerne i ulik rekkefølge på hver klient, så plasseringen på lista kan ikke brukes til å tildele roller. `BindPlayers()` sorterer etter nettverks-ID og kjøres på nytt ved `OnPlayerJoined` og `OnPlayerLeft`.

Med `[WasmSerialized]` på tabellen for brettet kan du fylle ut en testtilstand i Inspector og få den med når skriptet kjører.

## Validator

Lim inn `TurnBasedGame.cs` i [validatoren](../../validator.mdx) med konteksten **World**. Skriptet definerer spillhendelsene `OnPlayerJoined` og `OnPlayerLeft`.

## Utvidelser

| Utvidelse | Idé |
| --- | --- |
| Mer enn to spillere | Bruk `Queue<Player>` som kø i lobbyen. Slipp til tilskuere som X eller O etter hvert som plassene blir ledige. |
| Ny runde | Vis en knapp med «Spill igjen?» som sender `MSG_RESET` når noen har vunnet. |
| Tilskuervisning | Tilskuere ser et skrivebeskyttet brett. `MyMarker` returnerer 0, og klikkene deres gjør ingenting. |
| Håndtering av frakobling | Hvis X går ut midt i spillet, slipper du til neste spiller i køen og sender tilstanden til alle. |
| Tidsgrense per trekk | Spilleren med autoritet bruker et tidsur som gir 30 sekunder per trekk. Spilleren som har turen, taper hvis tiden går ut. |

## Fullstendig kildekode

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

## Relatert

[Nettverk](../../networking.md) forklarer hvordan du gir spilleren med lavest nettverks-ID autoritet. Avsnittet om [nettverkshendelser](../../events.md#networking-events) dekker `OnPlayerJoined` og `OnPlayerLeft`. Se [Eksempel 06: Nettverkssynkronisert teller](../06-networked-counter.md) for et enklere nettverkseksempel med én verdi.
