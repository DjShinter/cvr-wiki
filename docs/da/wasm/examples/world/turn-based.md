---
title: Turbaseret spil
description: Et spil kryds og bolle for to spillere i en verden, hvor spilleren med det laveste netværks-id kontrollerer hvert træk og sender brættets tilstand til alle.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

Eksemplet viser et lille, komplet turbaseret spil med et 3×3-bræt til kryds og bolle, hvor én spiller har styringen. De to spillere med de laveste netværks-id'er får henholdsvis X og O. Spilleren med det laveste id kontrollerer alle træk. Det er spilleren med X, så længe vedkommende er i instansen. Når en anden spiller klikker på et felt, sender klienten `MSG_MOVE` til den styrende spiller, som udfører trækket, hvis det er lovligt, og derefter sender den nye tilstand til alle. Alle scriptets kald er også tilgængelige for props. Det fælles bræt hører til i verdenen.

## Sceneopsætning [#scene-setup]

Opret et Canvas i verdenen med knapper i et 3×3-gitter. Tilknyt hver knaps `onClick` til `OnCellClicked(int)` på komponenten `TurnBasedGame` med et fast heltal som argument. Nummerér felterne fra `0` øverst til venstre til `8` nederst til højre. Under build omlægges kaldet til `TriggerScriptEventInt`.

Tilføj et underobjekt med `TextMeshProUGUI` til hvert felt, og indsæt referencerne i `cellLabels[]` i rækkefølge fra 0 til 8. Tilføj TMP-tekstfeltet `statusLabel` til beskeder om, hvem der har tur, og hvem der har vundet. Tilføj knappen Reset, og tilknyt `OnResetClicked`. Begge metoder, som knapperne kalder, er erklæret `public` og har attributten `[ExternallyVisible]`.

## Beskedprotokol [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Scriptet sender alle beskeder med `SendType.Reliable`. Træk og nulstillinger fra de øvrige spillere går kun til den styrende spiller (`new short[] { owner.GetNetworkId() }`, hvor `owner` kommer fra `GetAuthority()`), mens øjebliksbilleder fra den styrende spiller sendes til alle (`playerIds: null`). Scriptet skriver beskederne med `BufferWriter` og læser dem med `BufferReader`.

## Behandling af træk [#the-authority-loop]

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

Spillernes klik ændrer kun brættet via den styrende spiller. De øvrige klienter opdaterer først deres bræt, når de modtager `MSG_STATE` fra den styrende spiller. Det holder spiltilstanden konsistent, selv om en anden spillers visning er et billede bagud.

## Designvalg [#design-notes]

Kun den styrende spiller må skrive til den fælles tilstand. I det aktuelle klientbuild er `Networking.GetInstanceOwner()` en pladsholder uden en reel spiller som returværdi, så metoden kan ikke afgøre, hvem der skal styre spillet. Hver klient bruger derfor `GetAuthority()` til at finde spilleren med det laveste netværks-id blandt dem, `Player.GetAllPlayers()` returnerer. Alle klienter vælger den samme spiller, fordi serveren tildeler id'erne, og de er ens på tværs af klienterne. Scriptet kalder kun de metoder, der ændrer brættet (`ApplyMove`, `ResetLocal`), hvis kontrollen med `IsAuthority()` er bestået, eller mens det behandler en besked, som den styrende spiller har modtaget. Sørg for, at `OnCellClicked` kun skriver direkte til `board[]` ved den styrende spillers egne klik.

Kontrollér afsenderen af hver indgående besked. Acceptér kun `MSG_STATE` fra den spiller, som `GetAuthority()` returnerer, så en anden klient ikke kan overskrive brættet med en forfalsket besked. Brug ved `MSG_MOVE` alene afsenderens spilleridentitet til at afgøre, om trækket er X eller O, uanset hvilket symbol klienten oplyser.

Scriptet begrænser opdateringerne til én `MSG_STATE` pr. lovligt træk. Ved to spillere i almindeligt spilletempo giver det en håndfuld beskeder i minuttet uden opdateringer for hvert billede. Den styrende spiller sender også tilstanden til alle via `OnPlayerJoined`, så spillere, der kommer senere, straks ser brættets aktuelle tilstand. Når en spiller forlader instansen, kalder `OnPlayerLeft` metoden `IsAuthority(player)` med den pågældende spiller som argument. Dermed udelades spilleren fra valget, selv om vedkommende stadig kan stå på listen, mens hændelsen behandles. Hvis den styrende spiller forlader instansen, overtager spilleren med det næstlaveste netværks-id og sender straks brættets tilstand til alle igen. Brug `SendType.Reliable` til træk. Med `SendType.Unreliable` kan en besked gå tabt, hvilket koster spilleren turen og kan gøre spillet frustrerende.

Lad den styrende spillers lokale rækkefølge afgøre, hvordan samtidige træk behandles, og undlad at ordne dem efter tidsstempel. Den styrende spiller vurderer et forsinket træk ud fra brættets tilstand, når trækket modtages. Rækkefølgen fra `Player.GetAllPlayers()` varierer mellem klienterne og kan derfor ikke bruges til at fordele spillerrollerne. `BindPlayers()` sorterer efter netværks-id og kører igen ved `OnPlayerJoined` og `OnPlayerLeft`.

Attributten `[WasmSerialized]` på brættets array gør, at scriptet under kørsel bruger den testtilstand, der er angivet i Inspector.

## Validator [#validator]

Indsæt `TurnBasedGame.cs` i [validatoren](../../validator.mdx) med **World** som kontekst. Scriptet har metoder til spilhændelserne `OnPlayerJoined` og `OnPlayerLeft`.

## Mulige udvidelser [#extending-it]

| Udvidelse | Idé |
| --- | --- |
| Flere end to spillere | Brug `Queue<Player>` til en kø i lobbyen, hvorfra tilskuere kan overtage X eller O, efterhånden som pladserne bliver ledige. |
| Omkamp | Vis efter en sejr en knap med teksten »Spil igen?«, som sender `MSG_RESET`. |
| Tilskuervisning | Giv tilskuere skrivebeskyttet adgang til brættet, så `MyMarker` returnerer 0 for dem, og deres klik er uden virkning. |
| Afbrudt forbindelse | Hvis X forlader spillet undervejs, så lad den næste spiller i køen overtage pladsen, og send den nye tilstand til alle. |
| Tidsgrænse pr. træk | Lad den styrende spiller sætte en frist på 30 sekunder pr. tur. Spilleren med turen taber, hvis der ikke kommer et træk inden fristen. |

## Hele kildekoden [#full-source]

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

## Relaterede sider [#related]

[Netværk](../../networking.md) beskriver, hvordan det laveste netværks-id kan bruges til at vælge den styrende spiller. Afsnittet om [netværkshændelser](../../events.md#networking-events) gennemgår `OnPlayerJoined` og `OnPlayerLeft`. [Eksempel 06: Netværkssynkroniseret tæller](../06-networked-counter.md) viser et enklere netværkseksempel, hvor kun én værdi synkroniseres.
