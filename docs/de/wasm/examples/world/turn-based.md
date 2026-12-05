---
title: Rundenbasiertes Spiel
description: Tic-Tac-Toe für zwei Spieler in einer Welt. Der Spieler mit der kleinsten Netzwerk-ID prüft jeden Zug und sendet das Spielfeld an alle.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

In diesem Tic-Tac-Toe auf einem 3 × 3-Raster bestimmen die Netzwerk-IDs, wer spielt. Die beiden Spieler mit den kleinsten IDs übernehmen X und O. Der Spieler mit der kleinsten Netzwerk-ID prüft jeden Zug. Das ist X, solange dieser Spieler in der Instanz bleibt. Klickt jemand auf ein Feld, sendet der Client `MSG_MOVE` an den zuständigen Spieler. Ist der Zug zulässig, führt dessen Client ihn aus und sendet den neuen Zustand an alle. Das Beispiel zeigt auf kleinem Raum ein vollständiges rundenbasiertes Spiel mit einem zuständigen Spieler. Das Skript verwendet nur Aufrufe, die auch Props zur Verfügung stehen. Das gemeinsame Spielfeld gehört in die Welt.

## Szene einrichten

Erstelle einen Canvas in der Welt mit einem Raster aus 3 × 3 Buttons. Weise jedem Button unter `onClick` die Methode `OnCellClicked(int)` der Komponente `TurnBasedGame` mit einer festen Ganzzahl als Argument zu. Beginne mit `0` für das Feld oben links und ende mit `8` für das Feld unten rechts. Beim Build wird der Aufruf auf `TriggerScriptEventInt` umgeleitet.

Gib jedem Feld ein untergeordnetes Objekt mit `TextMeshProUGUI` und befülle das Array `cellLabels[]` in der Reihenfolge von 0 bis 8. Füge `statusLabel` (TMP) hinzu, um anzuzeigen, wer am Zug ist oder gewonnen hat. Verbinde den Button „Reset“ mit `OnResetClicked`. Beide Zielmethoden sind als `public` und `[ExternallyVisible]` deklariert.

## Nachrichtenprotokoll

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Alle Nachrichten verwenden `SendType.Reliable`. Züge und Anfragen zum Zurücksetzen schickst du nur an den zuständigen Spieler (`new short[] { owner.GetNetworkId() }`, wobei `owner` das Ergebnis von `GetAuthority()` ist). Der zuständige Client sendet Snapshots an alle (`playerIds: null`). Erstelle jede Nachricht mit einem `BufferWriter` und lies sie mit einem `BufferReader`.

## Wie ein Zug verarbeitet wird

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

Ein Klick ändert das lokale Spielfeld nur beim zuständigen Spieler. Alle anderen Clients übernehmen Änderungen erst, wenn sie von ihm `MSG_STATE` empfangen. So bleibt der Spielzustand konsistent, auch wenn die Anzeige eines anderen Spielers um einen Frame hinterherhinkt.

## Hinweise zur Umsetzung

Nur der zuständige Client schreibt den gemeinsamen Zustand. `Networking.GetInstanceOwner()` ist im aktuellen Spielbuild ein Platzhalter und liefert keinen echten Spieler. Deshalb ruft jeder Client `GetAuthority()` auf. Die Methode wählt aus `Player.GetAllPlayers()` den Spieler mit der kleinsten Netzwerk-ID. Der Server vergibt die IDs, und sie stimmen auf allen Clients überein. Dadurch wählen alle denselben Spieler. Die Methoden, die das Spielfeld ändern (`ApplyMove`, `ResetLocal`), werden nur in einem durch `IsAuthority()` geschützten Zweig oder im Handler für eine Nachricht aufgerufen, die der zuständige Client empfangen hat. `OnCellClicked` ändert `board[]` nur dann direkt, wenn der zuständige Spieler selbst klickt. Halte diesen direkten Zugriff für alle anderen Spieler gesperrt.

Prüfe bei jeder eingehenden Nachricht den Absender. Damit ein anderer Client das Spielfeld nicht mit einer gefälschten `MSG_STATE`-Nachricht überschreiben kann, akzeptierst du diese Nachricht nur, wenn der Absender mit `GetAuthority()` übereinstimmt. Bei `MSG_MOVE` leitest du das Spielzeichen (X oder O) aus der Spieleridentität des Absenders ab. Angaben des Clients zum Spielzeichen sind dafür ungeeignet.

`MSG_STATE` wird einmal pro zulässigem Zug gesendet. Bei zwei Spielern kommen so bei normalem Spieltempo nur wenige Nachrichten pro Minute zusammen. Der zuständige Client sendet den aktuellen Zustand auch aus `OnPlayerJoined`, damit neu hinzugekommene Spieler ihn sofort bekommen. Verlässt ein Spieler die Instanz, übergibt `OnPlayerLeft` ihn an `IsAuthority(player)`, damit er bei der Auswahl übersprungen wird. Er kann während des Ereignisses noch in der Spielerliste stehen. War er zuständig, übernimmt der Spieler mit der nun kleinsten Netzwerk-ID und sendet das Spielfeld sofort an alle. Verschicke Züge mit `SendType.Reliable`. Mit `SendType.Unreliable` kann eine Nachricht verloren gehen, und damit auch der Zug.

Verarbeite gleichzeitige Züge in der Reihenfolge, in der sie beim zuständigen Client eingehen. Trifft ein Zug verspätet ein, prüfe ihn beim Empfang gegen das aktuelle Spielfeld. Zeitstempel brauchst du dafür nicht. `Player.GetAllPlayers()` kann die Spieler auf jedem Client in einer anderen Reihenfolge liefern. Die Listenposition eignet sich daher nicht für die Rollenvergabe. `BindPlayers()` sortiert die Spieler nach Netzwerk-ID und läuft bei `OnPlayerJoined` und `OnPlayerLeft` erneut.

Mit `[WasmSerialized]` am Spielfeld-Array kannst du einen im Inspector eingetragenen Testzustand in die Laufzeit übernehmen.

## Validator

Füge `TurnBasedGame.cs` in den [Validator](../../validator.mdx) ein und wähle den Kontext **World**. Das Skript definiert die Spielereignisse `OnPlayerJoined` und `OnPlayerLeft`.

## Erweiterungen

| Erweiterung | Idee |
| --- | --- |
| Mehr als zwei Spieler | Führe eine Warteschlange mit `Queue<Player>`, aus der Zuschauer für X oder O nachrücken, sobald ein Platz frei wird. |
| Revanche | Zeige nach einem Sieg einen Button „Noch eine Runde?“ an, der `MSG_RESET` sendet. |
| Zuschaueransicht | Für Zuschauer ist das Spielfeld schreibgeschützt. `MyMarker` gibt 0 zurück und ihre Klicks haben keine Wirkung. |
| Ausstieg während des Spiels | Verlässt X mitten im Spiel die Instanz, rückt der nächste Spieler aus der Warteschlange nach und der neue Stand geht an alle. |
| Zeitlimit pro Zug | Der zuständige Client gibt pro Zug 30 Sekunden Zeit. Wer in dieser Zeit keinen Zug macht, verliert die Partie. |

## Vollständiger Quellcode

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

## Siehe auch

Unter [Netzwerk](../../networking.md) findest du das Muster, bei dem der Spieler mit der kleinsten Netzwerk-ID zuständig ist. Der Abschnitt zu [Netzwerkereignissen](../../events.md#networking-events) listet `OnPlayerJoined` und `OnPlayerLeft` auf. Ein einfacheres Netzwerkbeispiel mit nur einem Wert findest du unter [Beispiel 06, vernetzter Klickzähler](../06-networked-counter.md).
