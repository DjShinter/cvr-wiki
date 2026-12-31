---
title: Gra turowa
description: Kółko i krzyżyk dla dwóch graczy w świecie, w którym gracz z najniższym identyfikatorem sieciowym sprawdza każdy ruch i rozsyła stan planszy.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "3803cce71134"
---

W grze w kółko i krzyżyk na planszy 3×3 o rolach decydują identyfikatory sieciowe. Dwaj gracze o najniższych identyfikatorach otrzymują odpowiednio role X i O. Poprawność każdego ruchu sprawdza jeden gracz zarządzający stanem, czyli osoba z najniższym identyfikatorem sieciowym (X, dopóki pozostaje w instancji). Gdy gracz klika pole, jego klient wysyła wiadomość `MSG_MOVE` do gracza zarządzającego stanem, który wykonuje ruch, jeśli jest dozwolony, i rozsyła nowy stan wszystkim uczestnikom. To niewielki, kompletny przykład gry turowej, w której za stan rozgrywki odpowiada jeden gracz. Skrypt jest przeznaczony do świata i korzysta wyłącznie z wywołań dostępnych również w propach, ale wspólna plansza powinna znajdować się w świecie.

## Konfiguracja sceny [#scene-setup]

Utwórz w świecie obiekt z komponentem Canvas i siatką przycisków 3×3. Na liście On Click () każdego przycisku ustaw wywołanie metody `OnCellClicked(int)` komponentu `TurnBasedGame` ze stałym argumentem całkowitym wpisanym w pozycji listy, od `0` dla lewego górnego pola do `8` dla prawego dolnego.

Do każdego pola dodaj obiekt podrzędny z komponentem `TextMeshProUGUI`, umieść komponent `TurnBasedGame` na obiekcie GameObject w świecie i uzupełnij jego tablicę `Cell Labels` w kolejności od 0 do 8. Dodaj etykietę `statusLabel` (TMP) na komunikaty o tym, czyja jest tura i kto wygrał, oraz przycisk Reset wywołujący `OnResetClicked`. Obie metody są `public` i mają atrybut `[ExternallyVisible]`.

## Protokół wiadomości [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Wszystkie wiadomości korzystają z `SendType.Reliable`. Wiadomości o ruchach i żądania resetu od innych graczy trafiają wyłącznie do gracza zarządzającego stanem (`new short[] { owner.GetNetworkId() }`, gdzie `owner` to wynik `GetAuthority()`). Migawki stanu od tego gracza trafiają do wszystkich (`playerIds: null`). Każdą wiadomość skrypt tworzy za pomocą `BufferWriter` i odczytuje za pomocą `BufferReader`.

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

Kliknięcia graczy nie zmieniają bezpośrednio ich lokalnych kopii planszy. Plansza zmienia się wyłącznie za pośrednictwem gracza zarządzającego stanem lub po odebraniu od niego wiadomości `MSG_STATE`. Dzięki temu rozgrywka pozostaje spójna, nawet gdy widok planszy u innego gracza jest opóźniony o jedną klatkę.

## Uwagi projektowe [#design-notes]

Tylko gracz zarządzający stanem może zmieniać wspólny stan gry. Funkcja `Networking.GetInstanceOwner()` nie nadaje się do ustalenia, kto ma pełnić tę rolę, ponieważ w obecnym buildzie gry ma zastępczą implementację i nie zwraca żadnego rzeczywistego gracza. Dlatego każdy klient wywołuje `GetAuthority()`, które wybiera z `Player.GetAllPlayers()` gracza o najniższym identyfikatorze sieciowym. Identyfikatory nadaje serwer i mają one takie same wartości u wszystkich klientów, więc każdy wybiera tego samego gracza. Metody zmieniające planszę (`ApplyMove`, `ResetLocal`) są wywoływane wyłącznie w gałęzi kodu, w której spełniony jest warunek `IsAuthority()`, lub podczas obsługi wiadomości odebranej przez gracza zarządzającego stanem. Metoda `OnCellClicked` zmienia `board[]` bezpośrednio tylko wtedy, gdy pole kliknie właśnie ten gracz. Zachowaj tę możliwość wyłącznie dla niego, ponieważ ta ścieżka służy do obsługi jego własnych kliknięć.

Sprawdzaj nadawcę każdej przychodzącej wiadomości. Aby inny klient nie mógł podrobić wiadomości `MSG_STATE` i nadpisać planszy, odrzucaj wiadomości tego typu, jeżeli nadawcą nie jest gracz zwrócony przez `GetAuthority()`. W przypadku `MSG_MOVE` ustalaj znak (X lub O) na podstawie tożsamości nadawcy w obiekcie Player, bez polegania na deklaracji klienta.

Wiadomość `MSG_STATE` jest wysyłana raz na dozwolony ruch, a nie w każdej klatce. Przy typowym tempie gry dwóch osób oznacza to kilka wiadomości na minutę. Gracz zarządzający stanem rozsyła go również w `OnPlayerJoined`, dzięki czemu gracze dołączający później od razu otrzymują aktualną planszę. Gdy gracz wychodzi, `OnPlayerLeft` przekazuje go do `IsAuthority(player)`, aby pominąć go przy wyborze gracza zarządzającego stanem (w trakcie obsługi zdarzenia nadal może figurować na liście). Jeśli instancję opuści właśnie gracz zarządzający stanem, jego rolę przejmuje osoba o najniższym identyfikatorze sieciowym spośród pozostałych i natychmiast ponownie rozsyła planszę. Do przesyłania ruchów służy `SendType.Reliable` zamiast `SendType.Unreliable`, ponieważ zagubiona wiadomość oznacza utratę tury i może frustrować gracza.

Przy równoczesnych ruchach nie ustalaj ich kolejności według znaczników czasu. Istotna jest kolejność po stronie gracza zarządzającego stanem, a ruchy docierające z opóźnieniem są sprawdzane względem planszy w chwili odbioru. `Player.GetAllPlayers()` zwraca graczy w różnej kolejności u poszczególnych klientów, dlatego nie przydzielaj ról na podstawie pozycji na liście. Metoda `BindPlayers()` porządkuje graczy według identyfikatora sieciowego i jest wywoływana ponownie w `OnPlayerJoined` oraz `OnPlayerLeft`.

Unity nie wyświetla pól prywatnych oznaczonych atrybutem `[WasmSerialized]`, więc przy każdym wczytaniu plansza jest pusta. Aby ustawić pozycję testową w panelu Inspector, zadeklaruj pole jako `[SerializeField] private byte[] board = new byte[9];`.

## Testowanie [#test-it]

Gra wymaga dwóch graczy, więc prześlij świat i dołącz do tej samej instancji z dwóch klientów (z pomocą drugiego gracza lub drugiego konta). Build & Test wczytuje świat tylko na lokalnym kliencie.

1. Na etykiecie stanu pojawia się komunikat „X's turn”. Kliknij pole w kliencie, któremu przypisano rolę X, i sprawdź, czy na planszy obu klientów pojawia się X.
2. Wykonaj kolejny ruch w drugim kliencie, któremu przypisano rolę O. Kliknięcie poza własną turą lub na zajętym polu niczego nie zmienia.
3. Ułóż trzy znaki w jednej linii, aby zobaczyć komunikat o zwycięstwie, a następnie naciśnij Reset.
4. Dołącz z kolejnego klienta w trakcie rozgrywki. Jego plansza wyświetla aktualny stan, gdy tylko wczyta się jego kopia świata.

## Walidator [#validator]

Wklej zawartość pliku `TurnBasedGame.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **World**. Skrypt definiuje funkcje obsługi zdarzeń gry `OnPlayerJoined` i `OnPlayerLeft`.

## Rozszerzenia [#extending-it]

| Rozszerzenie | Pomysł |
| --- | --- |
| Więcej niż 2 graczy | Kolejka w lobby wykorzystująca `Queue<Player>`, która przydziela widzom rolę X lub O w miarę zwalniania się miejsc. |
| Rewanż | Po zwycięstwie pokaż przycisk „Zagrać ponownie?”, który wysyła `MSG_RESET`. |
| Widok widza | Osoby niebiorące udziału w rozgrywce mają dostęp do planszy tylko do odczytu. `MyMarker` zwraca dla nich 0, a ich kliknięcia nie wywołują żadnego działania. |
| Obsługa rozłączenia | Jeśli X opuści instancję w trakcie gry, przydziel jego rolę następnemu graczowi z kolejki i roześlij stan. |
| Limit czasu na ruch | Gracz zarządzający stanem pilnuje limitu 30 sekund na turę. Gracz, którego tura trwa, przegrywa, jeśli nie wykona ruchu w tym czasie. |

## Pełny kod źródłowy [#full-source]

Plik można też pobrać bezpośrednio z [/assets/examples/world/TurnBasedGame.cs](/assets/examples/world/TurnBasedGame.cs).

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

Strona [Komunikacja sieciowa](../../networking.md) opisuje sposób wyboru gracza zarządzającego stanem na podstawie najniższego identyfikatora sieciowego, a sekcja [zdarzeń gracza](../../events.md#player-events) wymienia `OnPlayerJoined` i `OnPlayerLeft`. Prostszy przykład komunikacji sieciowej, w którym synchronizowana jest jedna wartość, znajduje się na stronie [Przykład 06. Licznik sieciowy](../06-networked-counter.md).
