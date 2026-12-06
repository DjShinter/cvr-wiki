---
title: Turbasert spill
description: Tre på rad for to spillere i en verden, der spilleren med lavest nettverks-ID kontrollerer hvert trekk og sender brettets tilstand til alle.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

På dette brettet for tre på rad er det 3 × 3 ruter, og de to spillerne med lavest nettverks-ID får henholdsvis X og O. Spilleren med lavest nettverks-ID har styringsrett og kontrollerer hvert trekk. Det betyr at spilleren med X har styringsrett så lenge vedkommende er i instansen. Når en spiller klikker på en rute, sender klienten `MSG_MOVE` til spilleren med styringsrett, som utfører lovlige trekk og deretter sender den nye tilstanden til alle.

Eksemplet viser et lite, men komplett turbasert spill der én spiller har styringsrett. Skriptet bruker bare kall som også er tilgjengelige for propper, men det felles spillebrettet hører hjemme i verdenen.

## Sceneoppsett [#scene-setup]

Sett opp en Canvas-komponent i verdenen med 3 × 3 knapper. La `onClick` på hver knapp kalle `OnCellClicked(int)` på `TurnBasedGame`-komponenten med et fast heltallsargument for ruten, fra `0` øverst til venstre til `8` nederst til høyre. Byggeprosessen kobler om kallet til `TriggerScriptEventInt`.

Legg til et underordnet objekt med `TextMeshProUGUI` for hver rute, og fyll ut tabellen `cellLabels[]` i rekkefølge fra 0 til 8. Legg til et TMP-tekstfelt, `statusLabel`, som viser hvem som har tur og hvem som har vunnet. Legg også til knappen Reset og koble den til `OnResetClicked`. Begge metodene som knappene kaller, er `public` og har attributtet `[ExternallyVisible]`.

## Meldingsprotokoll [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Skriptet sender alle meldinger med `SendType.Reliable`. Trekk og tilbakestillinger fra andre spillere går bare til spilleren med styringsrett (`new short[] { owner.GetNetworkId() }`, der `owner` er spilleren som `GetAuthority()` returnerer), mens øyeblikksbilder fra den spilleren går til alle (`playerIds: null`). Skriptet pakker hver melding med en `BufferWriter` og leser den med en `BufferReader`.

## Trekkbehandling og synkronisering [#the-authority-loop]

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

Et klikk på en klient uten styringsrett endrer aldri det lokale brettet direkte. Bare spilleren med styringsrett kan endre brettets tilstand. De andre klientene oppdaterer sin kopi når de mottar `MSG_STATE` fra den spilleren, slik at spilltilstanden forblir konsistent selv om en annen spillers visning ligger ett bilde etter.

## Designvalg [#design-notes]

Bare spilleren med styringsrett kan skrive til den delte tilstanden. `Networking.GetInstanceOwner()` kan ikke finne denne spilleren, siden metoden er en plassholder som ikke returnerer noen faktisk spiller i gjeldende spillbuild. Hver klient kjører derfor `GetAuthority()`, som velger spilleren med lavest nettverks-ID fra `Player.GetAllPlayers()`. Serveren tildeler ID-ene, som er de samme på alle klientene, så alle velger samme spiller.

Skriptet kaller bare metodene som endrer brettet (`ApplyMove`, `ResetLocal`), i en kodegren der `IsAuthority()` er sann, eller når det behandler en melding som spilleren med styringsrett har mottatt. `OnCellClicked` endrer bare `board[]` direkte når spilleren med styringsrett selv klikker på en rute. Behold den muligheten bare for denne spilleren.

Kontroller avsenderen av hver innkommende melding. Godta bare `MSG_STATE` fra spilleren som `GetAuthority()` returnerer, slik at en annen klient ikke kan forfalske meldingen og overskrive brettets tilstand. For `MSG_MOVE` avgjør avsenderens Player-identitet om trekket gjelder X eller O, uavhengig av hva klienten selv oppgir.

Skriptet sender `MSG_STATE` én gang per lovlige trekk og unngår dermed å sende for hvert bilde. Med to spillere i vanlig tempo blir det bare noen få meldinger i minuttet. Spilleren med styringsrett sender også brettets tilstand til alle i `OnPlayerJoined`, slik at en ny spiller får tilstanden med én gang.

Når en spiller forlater instansen, sender `OnPlayerLeft` spilleren som argument til `IsAuthority(player)`. Dermed hopper sjekken over spilleren, som fortsatt kan stå i listen mens hendelsen behandles. Hvis spilleren hadde styringsrett, overtar spilleren med nest lavest nettverks-ID og sender straks brettets tilstand til alle på nytt. Skriptet sender trekk med `SendType.Reliable` og unngår `SendType.Unreliable`, siden en tapt melding betyr at spilleren mister turen, noe som kan være frustrerende.

La rekkefølgen på klienten med styringsrett avgjøre samtidige trekk, uten å sortere etter tidsstempel. Når et trekk kommer sent fram, kontrollerer klienten det mot brettet slik det ser ut på det tidspunktet. `Player.GetAllPlayers()` returnerer spillerne i ulik rekkefølge på hver klient, så bruk aldri plasseringen i listen til å tildele roller. `BindPlayers()` sorterer spillerne etter nettverks-ID og kjører på nytt ved `OnPlayerJoined` og `OnPlayerLeft`.

Attributtet `[WasmSerialized]` på tabellen for brettet gjør at testverdiene du fyller inn i Inspector, blir med når skriptet kjører.

## Kontroll i validatoren [#validator]

Velg konteksten **World** i [validatoren](../../validator.mdx) og lim inn `TurnBasedGame.cs`. Skriptet definerer de to spillhendelsene `OnPlayerJoined` og `OnPlayerLeft`.

## Utvidelser [#extending-it]

| Utvidelse | Idé |
| --- | --- |
| Mer enn to spillere | Sett tilskuerne i kø i lobbyen med `Queue<Player>`, og la dem overta X eller O etter hvert som en plass blir ledig. |
| Ny runde etter seier | Vis knappen «Spill igjen?» når noen har vunnet, og la knappen sende `MSG_RESET`. |
| Tilskuervisning | La tilskuerne se brettet uten å kunne endre det. For dem returnerer `MyMarker` 0, og klikk på brettet får ingen virkning. |
| Spillerbytte ved frakobling | Hvis spilleren med X forlater spillet midt i en runde, lar skriptet neste spiller i køen overta og sender tilstanden til alle. |
| Tidsgrense per trekk | La spilleren med styringsrett håndheve en tidsgrense på 30 sekunder per trekk. Den som har tur, taper hvis fristen går ut uten at spilleren har trukket. |

## Fullstendig kildekode [#full-source]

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

[Nettverk](../../networking.md) forklarer hvordan spilleren med lavest nettverks-ID får styringsrett, og oversikten over [nettverkshendelser](../../events.md#networking-events) beskriver `OnPlayerJoined` og `OnPlayerLeft`. [Eksempel 06: Nettverkssynkronisert teller](../06-networked-counter.md) viser en enklere løsning der klientene synkroniserer én verdi.
