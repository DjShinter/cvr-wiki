---
title: Rundenbasiertes Spiel
description: Tic-Tac-Toe für zwei Spieler in einer Welt, bei dem der Spieler mit der kleinsten Netzwerk-ID jeden Zug prüft und das Spielfeld an alle sendet.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "3803cce71134"
---

Bei diesem Tic-Tac-Toe auf einem 3 × 3-Raster erhalten die beiden Spieler mit den niedrigsten Netzwerk-IDs die Spielzeichen X und O. Für die Prüfung aller Züge ist der Spieler mit der niedrigsten Netzwerk-ID zuständig, also X, solange dieser Spieler in der Instanz ist. Bei einem Klick auf ein Feld sendet der Client eine Nachricht `MSG_MOVE` an den zuständigen Client, der den Zug ausführt, sofern er zulässig ist, und den neuen Zustand an alle sendet. Das kompakte Beispiel bildet ein vollständiges rundenbasiertes Spiel mit einem einzigen zuständigen Spieler ab. Es ist für Welten konzipiert. Die verwendeten API-Aufrufe sind zwar auch in Props verfügbar, ein gemeinsames Spielfeld gehört jedoch in die Welt.

## Aufbau der Szene [#scene-setup]

In der Welt wird ein Canvas mit einem Raster aus 3 × 3 Schaltflächen angelegt. Über On Click () ruft jede Schaltfläche die Methode `OnCellClicked(int)` der Komponente `TurnBasedGame` auf. Als statisches Argument wird im jeweiligen Eintrag eine Ganzzahl von `0` für das Feld oben links bis `8` für das Feld unten rechts eingetragen.

Jedes Feld erhält ein untergeordnetes GameObject mit `TextMeshProUGUI`. Die Komponente `TurnBasedGame` wird einem GameObject in der Welt zugewiesen und ihr Array `Cell Labels` in der Reihenfolge 0 bis 8 befüllt. Hinzu kommen eine TMP-Anzeige `statusLabel` für Meldungen zum aktuellen Zug und zum Gewinner sowie eine Schaltfläche Reset, die mit `OnResetClicked` verknüpft wird. Beide Zielmethoden sind `public` und mit `[ExternallyVisible]` gekennzeichnet.

## Nachrichtenprotokoll [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Alle Nachrichten werden mit `SendType.Reliable` übertragen. Zug- und Rücksetzanfragen anderer Spieler gehen ausschließlich an den zuständigen Spieler (`new short[] { owner.GetNetworkId() }`, wobei `owner` der Rückgabewert von `GetAuthority()` ist). Der zuständige Client sendet seine Snapshots dagegen an alle (`playerIds: null`). Zum Erstellen der Nachrichten dient ein `BufferWriter`, zum Einlesen ein `BufferReader`.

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

Ein Klick verändert das lokale Spielfeld nur auf dem zuständigen Client. Bei den übrigen Clients ändert sich das Spielfeld erst durch eine eingehende Nachricht `MSG_STATE` des zuständigen Clients. So bleibt der Spielzustand konsistent, selbst wenn die Anzeige eines anderen Spielers um einen Frame zurückliegt.

## Hinweise zur Umsetzung [#design-notes]

Schreibzugriffe auf den gemeinsam genutzten Zustand sind dem zuständigen Client vorbehalten. `Networking.GetInstanceOwner()` eignet sich nicht zur Bestimmung dieses Spielers, da die Methode im aktuellen Spiel-Build lediglich ein Platzhalter ist und keinen tatsächlichen Spieler zurückgibt. Daher ermittelt jeder Client über `GetAuthority()` den Spieler mit der niedrigsten Netzwerk-ID aus `Player.GetAllPlayers()`. Der Server vergibt die Netzwerk-IDs, die auf sämtlichen Clients übereinstimmen. Damit bestimmen alle denselben zuständigen Spieler. Die Methoden, die das Spielfeld verändern (`ApplyMove`, `ResetLocal`), werden nur nach erfolgreicher Prüfung mit `IsAuthority()` oder in einem Nachrichtenhandler des zuständigen Clients aufgerufen. `OnCellClicked` ändert `board[]` nur dann unmittelbar, wenn der zuständige Spieler geklickt hat. Dieser direkte Zugriff muss auf die eigenen Klicks des zuständigen Spielers beschränkt bleiben.

Bei jeder eingehenden Nachricht ist der Absender zu prüfen. Damit kein anderer Client durch eine gefälschte Nachricht `MSG_STATE` das Spielfeld überschreiben kann, werden solche Nachrichten verworfen, wenn der Absender nicht dem Rückgabewert von `GetAuthority()` entspricht. Bei `MSG_MOVE` wird das Spielzeichen (X oder O) aus der Spieleridentität des Absenders ermittelt und niemals aus einer Angabe des Clients übernommen.

`MSG_STATE` wird einmal pro zulässigem Zug statt in jedem Frame gesendet. Bei zwei Spielern und üblichem Spieltempo fallen so nur wenige Nachrichten pro Minute an. Der zuständige Client sendet den Zustand auch in `OnPlayerJoined` an alle, damit später beitretende Spieler sofort den aktuellen Stand erhalten. Verlässt ein Spieler die Instanz, übergibt `OnPlayerLeft` diesen Spieler an `IsAuthority(player)`, damit er bei der Auswahl unberücksichtigt bleibt. Während des Ereignisses kann er nämlich noch in der Spielerliste stehen. War dieser Spieler zuständig, übernimmt der verbleibende Spieler mit der niedrigsten Netzwerk-ID und sendet den Spielfeldzustand sofort erneut an alle. Züge werden mit `SendType.Reliable` statt `SendType.Unreliable` übertragen, da bei einem Nachrichtenverlust der Zug ausbleibt und dies für den Spieler frustrierend ist.

Gleichzeitige Züge sollten nicht nach Zeitstempeln sortiert werden. Maßgeblich ist die lokale Verarbeitungsreihenfolge des zuständigen Clients. Verspätet eingehende Züge werden beim Empfang anhand des aktuellen Spielfeldzustands geprüft. Da `Player.GetAllPlayers()` die Spieler auf jedem Client in einer anderen Reihenfolge liefert, darf die Rollenvergabe nicht von der Position in der Liste abhängen. `BindPlayers()` sortiert die Spieler stattdessen nach Netzwerk-ID und wird bei `OnPlayerJoined` und `OnPlayerLeft` erneut ausgeführt.

Unity zeigt private Felder mit `[WasmSerialized]` nicht im Inspector an. Das Spielfeld ist daher bei jedem Laden leer. Zum Einrichten einer Testposition im Inspector lässt sich das Feld als `[SerializeField] private byte[] board = new byte[9];` deklarieren.

## Funktionstest [#test-it]

Für das Spiel sind zwei Spieler erforderlich. Dazu wird die Welt hochgeladen und dieselbe Instanz mit zwei Clients betreten (durch einen weiteren Spieler oder mit einem zweiten Konto). Build & Test lädt die Welt nur auf dem eigenen Client.

1. Prüfen, ob die Statusanzeige „X's turn“ zeigt. Auf Client X ein Feld anklicken und auf beiden Clients prüfen, ob dort ein X erscheint.
2. Den nächsten Zug auf Client O ausführen. Prüfen, ob Klicks außerhalb des eigenen Zugs oder auf bereits belegte Felder wirkungslos bleiben.
3. Eine Reihe vervollständigen, die Gewinnmeldung prüfen und anschließend Reset betätigen.
4. Einen weiteren Client während der Partie beitreten lassen. Prüfen, ob das Spielfeld den aktuellen Zustand anzeigt, sobald dessen Kopie der Welt bereit ist.

## Validator [#validator]

Zur Prüfung wird `TurnBasedGame.cs` in den [Validator](../../validator.mdx) eingefügt und der Kontext **World** ausgewählt. Das Skript definiert die Spielereignisse `OnPlayerJoined` und `OnPlayerLeft`.

## Erweiterungen [#extending-it]

| Erweiterung | Ansatz |
| --- | --- |
| Mehr als zwei Spieler | Über eine Lobby-Warteschlange mit `Queue<Player>` rücken Zuschauer in die Rolle X oder O nach, sobald ein Platz frei wird. |
| Revanche | Nach einem Sieg erscheint eine Schaltfläche „Erneut spielen?“, die `MSG_RESET` sendet. |
| Zuschaueransicht | Spieler ohne zugewiesene Rolle können das Spielfeld nur ansehen. `MyMarker` gibt für sie 0 zurück und ihre Klicks bleiben wirkungslos. |
| Umgang mit Verbindungsabbrüchen | Wenn X während der Partie die Instanz verlässt, rückt der nächste Spieler aus der Warteschlange nach und der Zustand wird an alle gesendet. |
| Zeitlimit pro Zug | Der zuständige Client setzt ein Zeitlimit von 30 Sekunden pro Zug durch. Wer innerhalb dieser Frist keinen Zug ausführt, verliert die Partie. |

## Vollständiger Quellcode [#full-source]

Der Quellcode steht auch unter [/assets/examples/world/TurnBasedGame.cs](/assets/examples/world/TurnBasedGame.cs) zum Download bereit.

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

Die Seite [Netzwerk](../../networking.md) erläutert das Verfahren zur Bestimmung der Zuständigkeit anhand der niedrigsten Netzwerk-ID. Der Abschnitt [Spielerereignisse](../../events.md#player-events) führt `OnPlayerJoined` und `OnPlayerLeft` auf. [Beispiel 06: Vernetzter Klickzähler](../06-networked-counter.md) zeigt ein einfacheres Netzwerkbeispiel mit einem einzigen Wert.
