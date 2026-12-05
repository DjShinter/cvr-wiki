---
title: Turbaseret spil
description: Kryds og bolle for to spillere i en verden, hvor spilleren med det laveste netværks-id godkender hvert træk og sender brættet til alle.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

Her får du et 3×3-bræt til kryds og bolle. De to spillere med de laveste netværks-id'er får henholdsvis X og O. Spilleren med det laveste netværks-id godkender hvert træk. Det er X, så længe X er i instansen. Når en spiller klikker på et felt, sender klienten `MSG_MOVE` til den styrende spiller. Hvis trækket er lovligt, udfører den styrende spiller det og sender den nye tilstand til alle. Det er et lille, komplet eksempel på et turbaseret spil med én styrende spiller. Scriptet bruger kun kald, der også findes for props, men et fælles spillebræt hører til i verdenen.

## Opsætning af scenen

Opret et Canvas i verdenen med et 3×3-gitter af knapper. Knyt hver knaps `onClick` til `OnCellClicked(int)` på komponenten `TurnBasedGame`, og angiv et fast heltal som argument. Brug `0` til feltet øverst til venstre og fortsæt til `8` nederst til højre. Under build lægges kaldet om til `TriggerScriptEventInt`.

Giv hvert felt et underobjekt med `TextMeshProUGUI`, og udfyld arrayet `cellLabels[]` i rækkefølge fra 0 til 8. Tilføj `statusLabel` (TMP) til at vise, hvis tur det er, og hvem der vinder. Tilføj en Reset-knap, og knyt den til `OnResetClicked`. De to metoder, knapperne kalder, er begge `public` og `[ExternallyVisible]`.

## Beskedprotokol

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Alle beskeder bruger `SendType.Reliable`. Træk og nulstillinger fra de andre spillere sendes kun til den styrende spiller (`new short[] { owner.GetNetworkId() }`, hvor `owner` er resultatet af `GetAuthority()`). Den styrende spiller sender øjebliksbilleder til alle (`playerIds: null`). Hver besked skrives med `BufferWriter` og læses med `BufferReader`.

## Sådan behandles et træk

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

Når en spiller klikker på et felt, bliver trækket først vist, efter at den styrende spiller har godkendt det. Brættet ændres kun af den styrende spiller eller ved modtagelse af `MSG_STATE` fra den styrende spiller. Det holder spillet konsistent, selv når en anden spillers visning er et billede bagud.

## Overvejelser om designet

Kun den styrende spiller skriver til den fælles tilstand. `Networking.GetInstanceOwner()` kan ikke bruges til at finde den styrende spiller, fordi metoden i det aktuelle klientbuild er en pladsholder, der ikke returnerer en rigtig spiller. Hver klient kører derfor `GetAuthority()`, som finder spilleren med det laveste netværks-id blandt dem, `Player.GetAllPlayers()` returnerer. Serveren tildeler netværks-id'erne, og de er ens på alle klienter, så alle vælger samme spiller. Metoderne, der ændrer brættet (`ApplyMove`, `ResetLocal`), kaldes kun fra en gren med `IsAuthority()` eller fra en beskedhåndtering hos den styrende spiller. `OnCellClicked` ændrer kun `board[]` direkte ved klik fra den styrende spiller. Sørg for, at den vej fortsat kun er åben for den styrende spillers egne klik.

Kontrollér afsenderen på hver indgående besked. Afvis en `MSG_STATE`, hvis afsenderen ikke er den spiller, som `GetAuthority()` returnerer. Ellers kan en anden klient forfalske en besked og overskrive brættet. Ved `MSG_MOVE` bestemmer du symbolet (X eller O) ud fra afsenderens spilleridentitet. Se bort fra, hvilket symbol klienten selv angiver.

`MSG_STATE` sendes én gang pr. lovligt træk frem for én gang pr. billede. Med to spillere, der klikker i almindeligt tempo, giver det en håndfuld beskeder i minuttet. Den styrende spiller sender også tilstanden til alle fra `OnPlayerJoined`, så nye spillere straks får den aktuelle stilling. Når en spiller forlader instansen, sender `OnPlayerLeft` vedkommende med i kaldet til `IsAuthority(player)`, så spilleren udelades fra valget, selv hvis vedkommende stadig står på listen, mens hændelsen behandles. Hvis den styrende spiller er gået, overtager spilleren med det næstlaveste netværks-id og sender straks brættet til alle igen. Træk sendes med `SendType.Reliable` frem for `SendType.Unreliable`. Hvis en besked går tabt, mister spilleren sit træk.

Undgå at sortere samtidige træk efter tidsstempel. Den styrende spiller behandler trækkene i sin egen lokale rækkefølge. Et forsinket træk vurderes ud fra brættet, som det ser ud ved modtagelsen. `Player.GetAllPlayers()` returnerer spillerne i forskellig rækkefølge på hver klient, så brug aldrig deres plads på listen til at fordele rollerne. `BindPlayers()` sorterer efter netværks-id og køres igen ved `OnPlayerJoined` og `OnPlayerLeft`.

Med `[WasmSerialized]` på brættets array følger den testtilstand, du udfylder i Inspector, med, når scriptet kører.

## Validator

Indsæt `TurnBasedGame.cs` i [validatoren](../../validator.mdx), og vælg konteksten **World**. Scriptet definerer spilhændelserne `OnPlayerJoined` og `OnPlayerLeft`.

## Sådan kan du udvide eksemplet

| Udvidelse | Idé |
| --- | --- |
| Mere end to spillere | Lav en kø i lobbyen med `Queue<Player>`. Lad tilskuerne overtage X eller O, efterhånden som pladserne bliver ledige. |
| Spil igen | Vis en knap, der spørger, om spillerne vil spille igen, når nogen vinder. Lad knappen sende `MSG_RESET`. |
| Tilskuervisning | Tilskuere har skrivebeskyttet adgang til brættet. `MyMarker` returnerer 0 for dem, og deres klik gør ingenting. |
| Når en spiller mister forbindelsen | Hvis X forlader spillet undervejs, overtager den næste spiller i køen. Send derefter tilstanden til alle. |
| Tidsgrænse pr. træk | Lad den styrende spiller håndhæve en tidsgrænse på 30 sekunder pr. træk. Spilleren, der har tur, taber, hvis tiden løber ud. |

## Hele kildekoden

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

## Relaterede sider

[Netværk](../../networking.md) gennemgår, hvordan du lader spilleren med det laveste netværks-id stå for styringen. Afsnittet om [netværkshændelser](../../events.md#networking-events) beskriver `OnPlayerJoined` og `OnPlayerLeft`. Se [Eksempel 06: Netværkssynkroniseret tæller](../06-networked-counter.md) for et enklere netværkseksempel med én værdi.
