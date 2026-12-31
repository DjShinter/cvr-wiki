---
title: Пошаговая игра
description: Крестики-нолики для двух игроков в мире. Игрок с наименьшим сетевым идентификатором проверяет каждый ход и рассылает состояние поля.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "3803cce71134"
---

На поле 3×3 в крестики-нолики играют два участника с наименьшими сетевыми идентификаторами. Первый играет за X, второй за O. Каждый ход проверяет игрок с наименьшим сетевым идентификатором, то есть X, пока он находится в экземпляре мира. При нажатии на клетку клиент отправляет сообщение `MSG_MOVE` управляющему игроку. Тот выполняет ход, если он допустим, и рассылает новое состояние всем участникам. Это небольшой законченный пример пошаговой игры, в которой общее состояние контролирует один игрок. Скрипт написан для мира. Все его вызовы доступны и в предметах, но общее игровое поле уместнее разместить в мире.

## Настройка сцены [#scene-setup]

Создайте в мире Canvas с сеткой кнопок 3×3. В списке On Click () каждой кнопки настройте вызов метода `OnCellClicked(int)` компонента `TurnBasedGame` и укажите в записи фиксированный целочисленный аргумент от `0` для верхней левой клетки до `8` для нижней правой.

Добавьте каждой клетке дочерний объект с компонентом `TextMeshProUGUI`. Поместите компонент `TurnBasedGame` на GameObject в мире и заполните его массив `Cell Labels` в порядке от 0 до 8. Добавьте `statusLabel` (TMP) с информацией о текущем ходе и победителе, а также кнопку Reset с привязкой к `OnResetClicked`. Оба вызываемых метода объявлены с модификатором `public` и атрибутом `[ExternallyVisible]`.

## Протокол сообщений [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Все сообщения используют надёжную доставку `SendType.Reliable`. Запросы на ход и сброс от других игроков получает только управляющий игрок (`new short[] { owner.GetNetworkId() }`, где `owner` содержит результат вызова `GetAuthority()`). Снимки состояния управляющий игрок рассылает всем (`playerIds: null`). Для записи каждого сообщения используется `BufferWriter`, для чтения используется `BufferReader`.

## Обработка ходов управляющим игроком [#the-authority-loop]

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

При нажатии на клетку обычный игрок не меняет состояние поля на своём клиенте. Поле обновляется только управляющим игроком либо при получении от него сообщения `MSG_STATE`. Благодаря этому состояние игры остаётся согласованным, даже если другой игрок увидит изменение на кадр позже.

## Особенности реализации [#design-notes]

Право изменять общее состояние есть только у управляющего игрока. Метод `Networking.GetInstanceOwner()` для этой задачи не подходит: в текущей сборке игры это заглушка, которая не возвращает реального игрока. Поэтому каждый клиент вызывает `GetAuthority()`, чтобы выбрать среди игроков из `Player.GetAllPlayers()` участника с наименьшим сетевым идентификатором. Идентификаторы поступают с сервера и совпадают на всех клиентах, поэтому все клиенты выбирают одного и того же игрока. Методы изменения поля (`ApplyMove`, `ResetLocal`) вызываются только в ветке с проверкой `IsAuthority()` или в обработчике сообщения, полученного управляющим игроком. Метод `OnCellClicked` изменяет `board[]` напрямую, только если на клетку нажал управляющий игрок. Оставьте эту возможность доступной лишь для его собственных ходов.

Проверяйте отправителя каждого входящего сообщения. Отклоняйте любые сообщения `MSG_STATE`, если отправитель не совпадает с результатом `GetAuthority()`, чтобы другой клиент не мог подделать сообщение и перезаписать поле. При обработке `MSG_MOVE` определяйте знак (X или O) по объекту Player отправителя. Сведениям, которые передаёт сам клиент, доверять нельзя.

Сообщение `MSG_STATE` рассылается один раз за допустимый ход. При обычной игре вдвоём это всего несколько сообщений в минуту вместо рассылки в каждом кадре. Управляющий игрок также рассылает состояние при событии `OnPlayerJoined`, чтобы подключившиеся позже участники сразу получили актуальное поле. При выходе игрока `OnPlayerLeft` передаёт его в `IsAuthority(player)` для исключения из проверки, поскольку во время обработки события он ещё может числиться в списке. Если управляющий игрок вышел, его роль переходит к игроку со следующим по порядку сетевым идентификатором. Тот сразу рассылает состояние поля. Для ходов используется `SendType.Reliable`: при `SendType.Unreliable` потеря сообщения лишает игрока хода, что портит впечатление от игры.

При одновременных ходах не пытайтесь упорядочивать их по меткам времени. Порядок определяет клиент управляющего игрока, а ходы, полученные с задержкой, проверяются по состоянию поля на момент получения. Метод `Player.GetAllPlayers()` возвращает игроков в разном порядке на разных клиентах, поэтому нельзя распределять роли по их позициям в списке. Вместо этого `BindPlayers()` выбирает игроков по сетевым идентификаторам и запускается снова при событиях `OnPlayerJoined` и `OnPlayerLeft`.

Unity не показывает закрытые поля с атрибутом `[WasmSerialized]`, поэтому при каждой загрузке поле пустое. Чтобы задать тестовую расстановку в окне Inspector, объявите поле так: `[SerializeField] private byte[] board = new byte[9];`.

## Проверка игры [#test-it]

Для игры нужны два участника. Загрузите мир и войдите в один экземпляр мира с двух клиентов (с другим игроком или со второй учётной записью). Build & Test загружает мир только на собственном клиенте.

1. Убедитесь, что в строке состояния отображается «X's turn». Нажмите на клетку с клиента игрока X. На обоих клиентах в клетке появится X.
2. Сделайте следующий ход с клиента игрока O. Проверьте, что нажатия вне очереди и на занятые клетки ничего не меняют.
3. Соберите три одинаковых знака в ряд, чтобы увидеть сообщение о победе, затем нажмите Reset.
4. Подключите ещё один клиент посреди партии. На нём появится текущее состояние поля, как только мир загрузится.

## Валидатор [#validator]

Вставьте `TurnBasedGame.cs` в [валидатор](../../validator.mdx) и выберите контекст **World**. В скрипте определены обработчики игровых событий `OnPlayerJoined` и `OnPlayerLeft`.

## Варианты расширения [#extending-it]

| Что добавить | Идея |
| --- | --- |
| Больше двух игроков | Создайте очередь в лобби с помощью `Queue<Player>`, чтобы зрители по очереди занимали освобождающиеся места X и O. |
| Повторная партия | После победы покажите кнопку «Сыграть ещё?», которая отправляет `MSG_RESET`. |
| Режим зрителя | Участники вне партии могут только наблюдать за полем. Для них `MyMarker` возвращает 0, а нажатия ничего не меняют. |
| Обработка отключения | Если X выходит посреди партии, назначьте на его место следующего игрока из очереди и разошлите состояние поля. |
| Таймер хода | Управляющий игрок следит за временем хода (30 секунд). Игрок проигрывает, если не успевает сделать ход. |

## Полный исходный код [#full-source]

Скрипт также можно скачать по ссылке [/assets/examples/world/TurnBasedGame.cs](/assets/examples/world/TurnBasedGame.cs).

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

## См. также [#related]

На странице [«Сетевой обмен»](../../networking.md) описана схема управления общим состоянием игроком с наименьшим сетевым идентификатором. События `OnPlayerJoined` и `OnPlayerLeft` перечислены в разделе [«События игроков»](../../events.md#player-events). Более простой пример сетевой игры с одним значением приведён на странице [«Пример 06. Сетевой счётчик»](../06-networked-counter.md).
