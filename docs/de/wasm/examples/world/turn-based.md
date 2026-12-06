---
title: Rundenbasiertes Spiel
description: Tic-Tac-Toe für zwei Spieler in einer Welt, bei dem der Spieler mit der kleinsten Netzwerk-ID jeden Zug prüft und den Spielfeldzustand an alle sendet.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

Bei diesem Tic-Tac-Toe auf einem 3 × 3-Raster übernehmen die beiden Spieler mit den kleinsten Netzwerk-IDs die Rollen X und O. Der Spieler mit der kleinsten Netzwerk-ID prüft jeden Zug. Diese Aufgabe liegt bei X, solange X in der Instanz ist. Beim Klick auf ein Feld geht `MSG_MOVE` an den zuständigen Client, der zulässige Züge ausführt und den aktualisierten Spielfeldzustand an alle sendet. Das kompakte Beispiel zeigt ein vollständiges rundenbasiertes Spiel mit einem einzigen zuständigen Spieler. Alle verwendeten API-Aufrufe sind auch für Props verfügbar, während das gemeinsam genutzte Spielfeld zur Welt gehört.

## Szeneneinrichtung [#scene-setup]

In der Welt wird ein Canvas mit einem 3 × 3-Raster aus Schaltflächen angelegt. Das Ereignis `onClick` jeder Schaltfläche ruft die Methode `OnCellClicked(int)` der Komponente `TurnBasedGame` mit einer fest eingetragenen Ganzzahl als Argument auf. Die Werte reichen von `0` für das Feld oben links bis `8` für das Feld unten rechts. Beim Build wird der Aufruf an `TriggerScriptEventInt` umgeleitet.

Jedes Feld erhält ein untergeordnetes GameObject mit `TextMeshProUGUI`. Die Anzeigen werden in der Reihenfolge von 0 bis 8 dem Array `cellLabels[]` zugewiesen. Die zusätzliche TMP-Anzeige `statusLabel` zeigt an, welcher Spieler am Zug ist oder gewonnen hat. Die Schaltfläche „Reset“ wird mit `OnResetClicked` verknüpft. Beide Zielmethoden sind `public` und tragen das Attribut `[ExternallyVisible]`.

## Nachrichtenprotokoll [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Alle Nachrichten werden mit `SendType.Reliable` übertragen. Züge und Anfragen zum Zurücksetzen von anderen Spielern gehen ausschließlich an den zuständigen Spieler (`new short[] { owner.GetNetworkId() }`, wobei `owner` aus `GetAuthority()` stammt), während der zuständige Client seine Snapshots an alle sendet (`playerIds: null`). Jede Nachricht wird mit einem `BufferWriter` erstellt und mit einem `BufferReader` eingelesen.

## Verarbeitung der Züge [#the-authority-loop]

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

Nur beim zuständigen Spieler ändert sich das lokale Spielfeld unmittelbar durch einen Klick. Die übrigen Clients übernehmen den neuen Zustand erst mit der eingehenden Nachricht `MSG_STATE` des zuständigen Clients. Dadurch bleibt der Spielzustand auch dann konsistent, wenn die Anzeige eines anderen Spielers noch den Stand des vorherigen Frames zeigt.

## Hinweise zur Umsetzung [#design-notes]

Nur der zuständige Client darf den gemeinsamen Zustand ändern. Zur Ermittlung der Zuständigkeit eignet sich `Networking.GetInstanceOwner()` im aktuellen Spiel-Build nicht, da die Methode als Platzhalter keinen tatsächlichen Spieler zurückgibt. Stattdessen ruft jeder Client `GetAuthority()` auf, um aus `Player.GetAllPlayers()` den Spieler mit der kleinsten Netzwerk-ID zu bestimmen. Da der Server die IDs vergibt und sie auf allen Clients übereinstimmen, fällt die Wahl überall auf denselben Spieler. Aufrufe der Methoden, die das Spielfeld ändern (`ApplyMove`, `ResetLocal`), erfolgen ausschließlich nach erfolgreicher Prüfung durch `IsAuthority()` oder in einem Ereignishandler für eine Nachricht, die der zuständige Client empfangen hat. In `OnCellClicked` ist die direkte Änderung von `board[]` ausschließlich für Klicks des zuständigen Spielers vorgesehen.

Bei jeder eingehenden Nachricht wird der Absender geprüft. Damit kein anderer Client das Spielfeld mit einer gefälschten `MSG_STATE`-Nachricht überschreiben kann, wird diese Nachricht nur dann akzeptiert, wenn ihr Absender dem Ergebnis von `GetAuthority()` entspricht. Bei `MSG_MOVE` ergibt sich das Spielzeichen (X oder O) ausschließlich aus der Spieleridentität des Absenders.

Das Skript sendet `MSG_STATE` einmal pro zulässigem Zug. Dadurch entfällt die Übertragung in jedem Frame, sodass bei zwei Spielern und üblichem Spieltempo nur wenige Nachrichten pro Minute anfallen. Der zuständige Client sendet den aktuellen Zustand auch aus `OnPlayerJoined` an alle, damit später beitretende Spieler ihn sofort erhalten. Wenn ein Spieler die Instanz verlässt, übergibt `OnPlayerLeft` ihn an `IsAuthority(player)`. Dadurch bleibt er bei der Auswahl unberücksichtigt, auch wenn er während des Ereignisses noch in der Spielerliste steht. War der ausscheidende Spieler zuständig, übernimmt der verbleibende Spieler mit der kleinsten Netzwerk-ID und sendet den Spielfeldzustand sofort erneut an alle. Züge werden mit `SendType.Reliable` übertragen. Ginge bei `SendType.Unreliable` eine Nachricht verloren, würde der Zug des betroffenen Spielers ausfallen, was zu Frust führen kann.

Bei gleichzeitigen Zügen zählt die Reihenfolge, in der sie beim zuständigen Client eintreffen. Eine Sortierung nach Zeitstempeln ist zu vermeiden. Trifft ein Zug verspätet ein, wird er beim Empfang anhand des aktuellen Spielfeldzustands geprüft. Da `Player.GetAllPlayers()` je nach Client eine andere Reihenfolge liefern kann, eignet sich die Listenposition nicht für die Rollenvergabe. `BindPlayers()` sortiert die Spieler nach Netzwerk-ID und wird bei `OnPlayerJoined` und `OnPlayerLeft` erneut ausgeführt.

Mit dem Attribut `[WasmSerialized]` am Spielfeld-Array lässt sich der im Inspector eingetragene Testzustand zur Laufzeit übernehmen.

## Validator [#validator]

Zur Prüfung wird `TurnBasedGame.cs` in den [Validator](../../validator.mdx) eingefügt und der Kontext **World** ausgewählt. Das Skript definiert die Spielereignisse `OnPlayerJoined` und `OnPlayerLeft`.

## Erweiterungen [#extending-it]

| Erweiterung | Ansatz |
| --- | --- |
| Mehr als zwei Spieler | Eine Lobby-Warteschlange mit `Queue<Player>` hält fest, welche Zuschauer nachrücken, sobald die Rolle X oder O frei wird. |
| Revanche | Nach einem Sieg erscheint eine Schaltfläche „Erneut spielen?“, die beim Betätigen `MSG_RESET` sendet. |
| Zuschaueransicht | Zuschauer können das Spielfeld nur ansehen. Für sie liefert `MyMarker` den Wert 0, sodass ihre Klicks keine Wirkung haben. |
| Ausscheiden während der Partie | Verlässt X die Instanz vor Ende der Partie, rückt der nächste Spieler aus der Warteschlange nach und der neue Zustand wird an alle gesendet. |
| Zeitlimit pro Zug | Der zuständige Client begrenzt jeden Zug auf 30 Sekunden. Wer innerhalb dieser Frist keinen Zug ausführt, verliert die Partie. |

## Vollständiger Quellcode [#full-source]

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

## Verwandte Themen [#related]

Die Seite [Netzwerk](../../networking.md) erläutert, wie sich die Zuständigkeit anhand der kleinsten Netzwerk-ID bestimmen lässt. Die Übersicht der [Netzwerkereignisse](../../events.md#networking-events) führt `OnPlayerJoined` und `OnPlayerLeft` auf. [Beispiel 06: Vernetzter Klickzähler](../06-networked-counter.md) zeigt ein einfacheres Netzwerkbeispiel mit nur einem Wert.
