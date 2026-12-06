---
title: Gra turowa
description: Kółko i krzyżyk dla dwóch graczy w świecie. Za sprawdzanie każdego ruchu i rozsyłanie stanu planszy odpowiada gracz o najniższym identyfikatorze sieciowym.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

Na planszy do gry w kółko i krzyżyk o wymiarach 3×3 role X i O przypadają dwóm graczom o najniższych identyfikatorach sieciowych. Za sprawdzanie wszystkich ruchów odpowiada gracz z najniższym identyfikatorem, czyli X, dopóki pozostaje w instancji. Gdy któryś z pozostałych graczy kliknie pole, jego klient wysyła wiadomość `MSG_MOVE` do gracza zarządzającego stanem, który nanosi dozwolony ruch na planszę i rozsyła nowy stan wszystkim graczom. To niewielki, kompletny przykład gry turowej ze wspólnym stanem zarządzanym przez jednego gracza. Choć skrypt korzysta wyłącznie z wywołań dostępnych także w propach, wspólna plansza należy do świata.

## Konfiguracja sceny [#scene-setup]

Utwórz w świecie obiekt z komponentem Canvas i umieść w nim siatkę przycisków 3×3. Powiąż zdarzenie `onClick` każdego przycisku z metodą `OnCellClicked(int)` komponentu `TurnBasedGame`. Ustaw stały argument całkowity od `0` w lewym górnym polu do `8` w prawym dolnym. Podczas budowania wywołanie zostanie przekierowane do `TriggerScriptEventInt`.

Do każdego pola dodaj obiekt podrzędny z komponentem `TextMeshProUGUI` i uzupełnij tablicę `cellLabels[]` według kolejności pól, od 0 do 8. Dodaj etykietę `statusLabel` (TMP) na komunikaty o bieżącej turze i zwycięzcy oraz przypisz przyciskowi Reset metodę `OnResetClicked`. Obie metody przypisane przyciskom są `public` i mają atrybut `[ExternallyVisible]`.

## Protokół wiadomości [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Wszystkie wiadomości korzystają z `SendType.Reliable`. Ruchy i żądania resetu od pozostałych graczy trafiają wyłącznie do gracza zarządzającego stanem (`new short[] { owner.GetNetworkId() }`, gdzie `owner` to wynik `GetAuthority()`), a ten rozsyła migawki stanu wszystkim graczom (`playerIds: null`). Do przygotowania wiadomości służy `BufferWriter`, a do jej odczytu `BufferReader`.

## Przebieg aktualizacji planszy [#the-authority-loop]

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

Po kliknięciu pola planszę może zmienić bezpośrednio tylko gracz zarządzający stanem. Pozostali klienci aktualizują swoje kopie planszy po odebraniu od niego `MSG_STATE`, dzięki czemu stan gry pozostaje spójny, nawet jeśli u któregoś gracza plansza wyświetla się z opóźnieniem jednej klatki.

## Uwagi projektowe [#design-notes]

Wspólny stan może zmieniać wyłącznie gracz, który nim zarządza. Ponieważ `Networking.GetInstanceOwner()` ma w obecnym buildzie gry jedynie zastępczą implementację i nie zwraca rzeczywistego gracza, każdy klient sam wywołuje `GetAuthority()`. Metoda wybiera gracza o najniższym identyfikatorze sieciowym z listy uzyskanej przez `Player.GetAllPlayers()`. Identyfikatory nadaje serwer i wszyscy klienci otrzymują te same wartości, więc wybór wszędzie pada na tę samą osobę. Metody zmieniające planszę (`ApplyMove`, `ResetLocal`) wywołuje się wyłącznie w gałęzi, w której warunek `IsAuthority()` jest spełniony, lub podczas obsługi wiadomości odebranej przez gracza zarządzającego stanem. W metodzie `OnCellClicked` pozostaw możliwość bezpośredniej zmiany `board[]` wyłącznie dla kliknięć tego gracza.

Sprawdzaj nadawcę każdej przychodzącej wiadomości. Aby inny klient nie mógł podrobić `MSG_STATE` i nadpisać stanu planszy, odrzucaj wiadomości tego typu, jeśli nadawcą nie jest gracz zwrócony przez `GetAuthority()`. W przypadku `MSG_MOVE` ustal znak X lub O na podstawie obiektu Player nadawcy, bez uwzględniania deklaracji klienta.

Skrypt wysyła `MSG_STATE` raz na dozwolony ruch. Przy zwykłym tempie gry dwóch osób daje to kilka wiadomości na minutę, bez rozsyłania stanu co klatkę. Gracz zarządzający stanem rozsyła go również w `OnPlayerJoined`, dzięki czemu osoby dołączające później od razu otrzymują aktualną planszę. Gdy ktoś opuszcza instancję, `OnPlayerLeft` przekazuje tego gracza do `IsAuthority(player)`, aby pominąć go przy ustalaniu, kto zarządza stanem. Podczas obsługi zdarzenia gracz może jeszcze figurować na liście. Jeśli odchodzący gracz zarządzał stanem, jego rolę przejmuje gracz o najniższym identyfikatorze sieciowym spośród pozostałych i od razu rozsyła aktualną planszę. Wiadomości o ruchach korzystają z `SendType.Reliable`, ponieważ w trybie `SendType.Unreliable` zagubiona wiadomość oznaczałaby utratę tury, co może frustrować gracza.

Przy równoczesnych ruchach pomiń znaczniki czasu. Liczy się kolejność przetwarzania po stronie gracza zarządzającego stanem, a każdy ruch, który dotrze z opóźnieniem, jest sprawdzany względem stanu planszy z chwili odbioru. Ponieważ `Player.GetAllPlayers()` zwraca graczy w kolejności zależnej od klienta, przydzielaj role według identyfikatorów sieciowych. Tak sortuje graczy metoda `BindPlayers()`, wywoływana ponownie w `OnPlayerJoined` i `OnPlayerLeft`.

Atrybut `[WasmSerialized]` na tablicy planszy pozwala skryptowi po uruchomieniu korzystać ze stanu testowego ustawionego w panelu Inspector.

## Walidator [#validator]

Wklej zawartość pliku `TurnBasedGame.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **World**. Skrypt definiuje funkcje obsługi zdarzeń gry `OnPlayerJoined` i `OnPlayerLeft`.

## Rozszerzenia [#extending-it]

| Rozszerzenie | Pomysł |
| --- | --- |
| Więcej niż dwóch graczy | Utwórz w lobby kolejkę `Queue<Player>`, która przydzieli widzom rolę X lub O, gdy zwolni się miejsce. |
| Rewanż | Po wygranej pokaż przycisk „Zagrać ponownie?”, który wysyła `MSG_RESET`. |
| Widok widza | Osoby spoza rozgrywki widzą planszę tylko do odczytu. `MyMarker` zwraca dla nich 0, więc ich kliknięcia niczego nie zmieniają. |
| Obsługa rozłączenia | Jeśli X wyjdzie w trakcie gry, przydziel jego rolę następnej osobie z kolejki i roześlij stan. |
| Limit czasu na ruch | Gracz zarządzający stanem odmierza 30 sekund na turę. Gracz, który nie wykona ruchu w tym czasie, przegrywa. |

## Pełny kod źródłowy [#full-source]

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

## Powiązane strony [#related]

Strona [Komunikacja sieciowa](../../networking.md) omawia wybór gracza zarządzającego stanem na podstawie najniższego identyfikatora sieciowego, a sekcja [zdarzeń sieciowych](../../events.md#networking-events) wymienia `OnPlayerJoined` i `OnPlayerLeft`. Synchronizację pojedynczej wartości przedstawia prostszy [przykład 06. Licznik sieciowy](../06-networked-counter.md).
