---
title: Turbaseret spil
description: "Kryds og bolle for to spillere i verdener. Spilleren med laveste netværks-id styrer spillet, kontrollerer hvert træk og sender brættets tilstand til alle."
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "3803cce71134"
---

Spillet består af et 3×3-bræt til kryds og bolle, hvor de to spillere med de laveste netværks-id'er får henholdsvis X og O. Spilleren med det laveste netværks-id har styringen og kontrollerer alle træk. Det er altså X, så længe spilleren er i instansen. Når en klient registrerer et klik på et felt, sender den `MSG_MOVE` til den styrende spiller, som udfører trækket, hvis det er lovligt, og sender den nye tilstand til alle. Eksemplet viser et lille, komplet turbaseret spil med én styrende spiller. Scriptet er skrevet til en verden og bruger kun kald, der også er tilgængelige for props, men et fælles spillebræt hører til i verdenen.

## Sceneopsætning [#scene-setup]

Opret et Canvas i verdenen med knapper i et 3×3-gitter. Tilføj et kald til `OnCellClicked(int)` på komponenten `TurnBasedGame` i hver knaps On Click (), og indtast et fast heltal som argument i posten, fra `0` for feltet øverst til venstre til `8` for feltet nederst til højre.

Giv hvert felt et underobjekt med `TextMeshProUGUI`, tilføj komponenten `TurnBasedGame` til et GameObject i verdenen, og udfyld dens array `Cell Labels` i rækkefølge fra 0 til 8. Tilføj et TMP-tekstfelt, `statusLabel`, til beskeder om tur og vinder samt en Reset-knap, der kalder `OnResetClicked`. Begge metoder er `public` og har attributten `[ExternallyVisible]`.

## Beskedprotokol [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Alle beskeder bruger `SendType.Reliable`. Træk og nulstillinger fra andre spillere sendes kun til den styrende spiller (`new short[] { owner.GetNetworkId() }`, hvor `owner` er returværdien fra `GetAuthority()`), mens den styrende spiller sender øjebliksbilleder af tilstanden til alle (`playerIds: null`). Hver besked bygges med en `BufferWriter` og læses med en `BufferReader`.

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

Spillernes klik skriver aldrig direkte til deres lokale bræt. Brættet ændres kun af den styrende spiller eller ved modtagelse af `MSG_STATE` fra denne spiller. Dermed forbliver spiltilstanden konsistent, selv om en anden spillers visning er et billede bagud.

## Designvalg [#design-notes]

Kun den styrende spiller skriver til den fælles tilstand. `Networking.GetInstanceOwner()` kan ikke bruges til at vælge denne spiller, fordi metoden i det aktuelle klientbuild er en pladsholder, der ikke returnerer en reel spiller. Hver klient kører derfor `GetAuthority()`, som finder spilleren med det laveste netværks-id blandt spillerne fra `Player.GetAllPlayers()`. Serveren tildeler netværks-id'erne, og de er ens på alle klienter, så alle vælger den samme spiller. Scriptet kalder kun de metoder, der ændrer brættet (`ApplyMove`, `ResetLocal`), fra en gren, hvor `IsAuthority()` er sand, eller under behandling af en besked til den styrende spiller. `OnCellClicked` ændrer kun `board[]` direkte, hvis den styrende spiller selv klikker. Sørg for, at denne mulighed kun er åben for denne spiller.

Kontrollér afsenderen af hver indgående besked. Afvis alle beskeder af typen `MSG_STATE`, hvis afsenderen ikke er den spiller, som `GetAuthority()` returnerer. Det forhindrer andre klienter i at forfalske en besked og overskrive brættet. Ved `MSG_MOVE` afgør afsenderens identitet som Player, om symbolet er X eller O. Klientens egne oplysninger om symbolet må aldrig afgøre det.

Scriptet sender `MSG_STATE` én gang pr. lovligt træk i stedet for ved hvert billede. Med to spillere i normalt spilletempo svarer det til en håndfuld beskeder i minuttet. Den styrende spiller sender også tilstanden til alle fra `OnPlayerJoined`, så spillere, der kommer til senere, straks ser den aktuelle tilstand. Når en spiller forlader instansen, sender `OnPlayerLeft` spilleren videre til `IsAuthority(player)` som den spiller, der skal udelades (spilleren kan stadig stå på listen, mens hændelsen behandles). Hvis den styrende spiller er gået, overtager spilleren med det næstlaveste netværks-id og sender straks brættets tilstand til alle igen. Brug `SendType.Reliable` til træk frem for `SendType.Unreliable`, da en tabt besked koster spilleren en tur og kan skabe frustration.

Undlad at sortere samtidige træk efter tidsstempel. Den styrende spillers lokale rækkefølge er afgørende, og forsinkede træk kontrolleres mod brættets aktuelle tilstand, når de modtages. `Player.GetAllPlayers()` returnerer spillerne i forskellig rækkefølge på hver klient, så brug aldrig deres placering på listen til at fordele rollerne. `BindPlayers()` sorterer i stedet efter netværks-id og kører igen ved `OnPlayerJoined` og `OnPlayerLeft`.

Unity viser ikke private felter med `[WasmSerialized]`, så brættet er tomt ved hver indlæsning. Hvis du vil angive en testopstilling i Inspector, skal du erklære feltet som `[SerializeField] private byte[] board = new byte[9];`.

## Afprøvning [#test-it]

Spillet kræver to spillere, så upload verdenen, og deltag i samme instans fra to klienter (med en anden spiller eller en ekstra konto). Build & Test indlæser kun verdenen på din egen klient.

1. Kontrollér, at status viser »X's turn«. Klik på et felt fra klienten med X, så der vises et X på begge klienter.
2. Foretag næste træk fra den anden klient, O. Klik uden for egen tur eller på et optaget felt har ingen virkning.
3. Få tre på stribe for at se vinderbeskeden, og tryk derefter på Reset.
4. Lad endnu en klient deltage midt i spillet. Dens bræt viser den aktuelle tilstand, så snart dens kopi af verdenen er klar.

## Validator [#validator]

Indsæt `TurnBasedGame.cs` i [validatoren](../../validator.mdx) med **World** som kontekst. Scriptet definerer spilhændelserne `OnPlayerJoined` og `OnPlayerLeft`.

## Mulige udvidelser [#extending-it]

| Udvidelse | Idé |
| --- | --- |
| Flere end 2 spillere | Brug `Queue<Player>` til en kø i lobbyen, så tilskuere kan overtage X eller O, når pladser bliver ledige. |
| Omkamp | Vis efter en sejr en knap med teksten »Spil igen?«, som sender `MSG_RESET`. |
| Tilskuervisning | Spillere, der ikke deltager, har skrivebeskyttet adgang til brættet. `MyMarker` returnerer 0, og deres klik har ingen virkning. |
| Afbrudt forbindelse | Hvis X forlader spillet undervejs, så lad den næste spiller i køen overtage, og send tilstanden til alle. |
| Tidsgrænse pr. træk | Lad den styrende spiller håndhæve en tidsgrænse på 30 sekunder pr. tur. Spilleren med turen taber, hvis der ikke kommer et træk inden fristen. |

## Komplet kildekode [#full-source]

Scriptet kan også hentes som [/assets/examples/world/TurnBasedGame.cs](/assets/examples/world/TurnBasedGame.cs).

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

Siden om [netværk](../../networking.md) gennemgår, hvordan spilleren med det laveste netværks-id får styringen. Afsnittet om [spillerhændelser](../../events.md#player-events) beskriver `OnPlayerJoined` og `OnPlayerLeft`. [Eksempel 06: Netværkssynkroniseret tæller](../06-networked-counter.md) viser et enklere netværkseksempel med en enkelt værdi.
