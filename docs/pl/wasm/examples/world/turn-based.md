---
title: Gra turowa
description: Kółko i krzyżyk dla dwóch graczy w świecie. Gracz z najniższym identyfikatorem sieciowym sprawdza każdy ruch i rozsyła stan planszy.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

To plansza do gry w kółko i krzyżyk o wymiarach 3×3. Dwaj gracze z najniższymi identyfikatorami sieciowymi otrzymują znaczniki X i O. Każdy ruch sprawdza gracz z najniższym identyfikatorem sieciowym, czyli X, dopóki jest w instancji. Po kliknięciu pola klient wysyła do gracza zarządzającego stanem wiadomość `MSG_MOVE`. Jeśli ruch jest dozwolony, gracz zarządzający stanem nanosi go na planszę i rozsyła nowy stan wszystkim graczom. To mały, kompletny przykład gry turowej, w której stanem zarządza jeden gracz. Skrypt korzysta wyłącznie z wywołań dostępnych także dla rekwizytów, ale wspólna plansza znajduje się w świecie.

## Konfiguracja sceny

Utwórz w świecie Canvas z siatką przycisków 3×3. Zdarzenie `onClick` każdego przycisku wywołuje `OnCellClicked(int)` na komponencie `TurnBasedGame` ze stałym argumentem całkowitym od `0` dla lewego górnego pola do `8` dla prawego dolnego. Podczas kompilacji wywołanie zostanie przekierowane do `TriggerScriptEventInt`.

W każdym polu dodaj obiekt potomny z komponentem `TextMeshProUGUI` i uzupełnij tablicę `cellLabels[]` w kolejności od 0 do 8. Dodaj etykietę `statusLabel` (TMP), która pokazuje, czyja jest tura i kto wygrał, oraz przycisk Reset podpięty do `OnResetClicked`. Obie metody wywoływane przez przyciski są `public` i mają atrybut `[ExternallyVisible]`.

## Protokół wiadomości

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Wszystkie wiadomości są wysyłane w trybie `SendType.Reliable`. Ruchy i żądania zresetowania planszy od pozostałych graczy trafiają wyłącznie do gracza zarządzającego stanem (`new short[] { owner.GetNetworkId() }`, gdzie `owner` to wynik `GetAuthority()`). Migawki stanu od tego gracza trafiają do wszystkich (`playerIds: null`). Każdą wiadomość zapisuje `BufferWriter`, a odczytuje `BufferReader`.

## Jak gracz zarządza stanem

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

Kliknięcie pola przez gracza, który nie zarządza stanem, nie zmienia jego lokalnej planszy. Planszę aktualizuje gracz zarządzający stanem, a pozostali stosują otrzymaną od niego wiadomość `MSG_STATE`. Dzięki temu stan gry pozostaje spójny, nawet jeśli widok innego gracza jest opóźniony o klatkę.

## Uwagi projektowe

Wspólny stan zapisuje wyłącznie gracz, który nim zarządza. `Networking.GetInstanceOwner()` nie pozwala wybrać go w obecnej kompilacji gry, bo ma pustą implementację i nie zwraca rzeczywistego gracza. Każdy klient wywołuje więc `GetAuthority()`. Ta metoda wybiera gracza z najniższym identyfikatorem sieciowym z listy zwróconej przez `Player.GetAllPlayers()`. Identyfikatory pochodzą z serwera i u wszystkich klientów są takie same, więc każdy z nich wybiera tego samego gracza. Metody zmieniające planszę (`ApplyMove`, `ResetLocal`) są wywoływane wyłącznie wtedy, gdy warunek `IsAuthority()` jest spełniony, albo podczas obsługi wiadomości odebranej przez gracza zarządzającego stanem. `OnCellClicked` zmienia `board[]` bezpośrednio tylko po kliknięciu gracza zarządzającego stanem. Zachowaj tę ścieżkę wyłącznie dla jego własnych kliknięć.

Sprawdzaj nadawcę każdej przychodzącej wiadomości. Inny klient mógłby podszyć się pod nadawcę `MSG_STATE` i nadpisać planszę, więc odrzucaj takie wiadomości, jeśli nadawca jest inny niż gracz zwrócony przez `GetAuthority()`. Dla `MSG_MOVE` ustal znacznik (X lub O) na podstawie tożsamości nadawcy z obiektu Player. Nie polegaj na znaczniku zadeklarowanym przez klienta.

Wiadomość `MSG_STATE` jest wysyłana raz po każdym dozwolonym ruchu. Przy typowym tempie gry dwóch osób oznacza to kilka wiadomości na minutę. Gracz zarządzający stanem wysyła tę wiadomość również z `OnPlayerJoined`, żeby nowi gracze od razu dostali aktualną planszę. Gdy ktoś wychodzi, `OnPlayerLeft` przekazuje go do `IsAuthority(player)` jako gracza do pominięcia, bo podczas obsługi zdarzenia może on nadal figurować na liście. Jeśli wyjdzie gracz zarządzający stanem, jego rolę przejmuje gracz z kolejnym najniższym identyfikatorem sieciowym i od razu rozsyła stan planszy. Ruchy korzystają z `SendType.Reliable` zamiast `SendType.Unreliable`, bo utrata wiadomości oznacza dla gracza utraconą turę.

Nie próbuj porządkować równoczesnych ruchów według znaczników czasu. Liczy się kolejność u gracza zarządzającego stanem. Gdy spóźniony ruch dotrze, gracz ten sprawdza go na podstawie bieżącego stanu planszy. `Player.GetAllPlayers()` zwraca graczy w innej kolejności u każdego klienta, więc nie przydzielaj ról według pozycji na liście. `BindPlayers()` sortuje graczy według identyfikatorów sieciowych i uruchamia się ponownie przy `OnPlayerJoined` i `OnPlayerLeft`.

Atrybut `[WasmSerialized]` na tablicy planszy sprawia, że stan testowy ustawiony w panelu Inspector jest dostępny podczas działania skryptu.

## Walidator

Wklej `TurnBasedGame.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **World**. Skrypt definiuje funkcje obsługi zdarzeń gry `OnPlayerJoined` i `OnPlayerLeft`.

## Rozszerzenia

| Rozszerzenie | Pomysł |
| --- | --- |
| Więcej niż dwóch graczy | Utwórz w lobby kolejkę `Queue<Player>`, która przydzieli widzom rolę X lub O, gdy zwolni się miejsce. |
| Rewanż | Po wygranej pokaż przycisk „Zagrać ponownie?”, który wysyła `MSG_RESET`. |
| Widok widza | Osoby spoza rozgrywki widzą planszę tylko do odczytu. `MyMarker` zwraca dla nich 0, więc ich kliknięcia niczego nie zmieniają. |
| Obsługa rozłączenia | Jeśli X wyjdzie w trakcie gry, przydziel jego rolę następnej osobie z kolejki i roześlij stan. |
| Limit czasu na ruch | Gracz zarządzający stanem odmierza 30 sekund na turę. Gracz, który nie wykona ruchu w tym czasie, przegrywa. |

## Pełny kod źródłowy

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

## Powiązane strony

[Komunikacja sieciowa](../../networking.md) opisuje wybór gracza zarządzającego stanem według najniższego identyfikatora sieciowego, a sekcja [zdarzeń sieciowych](../../events.md#networking-events) wymienia `OnPlayerJoined` i `OnPlayerLeft`. Prostszy przykład synchronizacji jednej wartości znajdziesz na stronie [Przykład 06. Licznik sieciowy](../06-networked-counter.md).
