---
title: Пошаговая игра
description: Крестики-нолики для двух игроков в мире. Игрок с наименьшим сетевым идентификатором проверяет каждый ход и рассылает состояние поля.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

В этом примере два игрока с наименьшими сетевыми идентификаторами играют в крестики-нолики на поле 3×3. Первый играет за X, второй за O. Каждый ход проверяет игрок с наименьшим сетевым идентификатором. Пока X остаётся в экземпляре мира, это его задача. Когда игрок нажимает на клетку, его клиент отправляет `MSG_MOVE` тому, кто управляет общим состоянием. Если ход допустим, этот игрок применяет его и рассылает новое состояние всем. Это небольшой законченный пример пошаговой игры, где общим состоянием управляет один игрок. Вызовы скрипта доступны и предметам, но общее игровое поле размещается в мире.

## Настройка сцены

Создайте в мире Canvas с сеткой кнопок 3×3. У каждой кнопки настройте `onClick` на вызов `OnCellClicked(int)` компонента `TurnBasedGame` с фиксированным целочисленным аргументом. Начните с `0` для верхней левой клетки и закончите `8` для нижней правой. При сборке вызов перенастраивается на `TriggerScriptEventInt`.

Добавьте в каждую клетку дочерний объект с `TextMeshProUGUI` и заполните массив `cellLabels[]` по порядку от 0 до 8. Добавьте `statusLabel` (TMP) для сообщений об очередности ходов и победителе, а также кнопку Reset, привязанную к `OnResetClicked`. У обоих методов есть модификатор `public` и атрибут `[ExternallyVisible]`.

## Протокол сообщений

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Все сообщения отправляются через `SendType.Reliable`. Запросы на ход и сброс от других игроков получает только тот, кто управляет состоянием (`new short[] { owner.GetNetworkId() }`, где `owner` возвращает `GetAuthority()`). Он рассылает снимки состояния всем (`playerIds: null`). Каждое сообщение собирается через `BufferWriter` и читается через `BufferReader`.

## Обработка ходов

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

Нажатие на клетку у обычного игрока само по себе не меняет поле на его клиенте. Поле меняет только игрок, который управляет общим состоянием. Остальные клиенты обновляют поле по его сообщению `MSG_STATE`. Так состояние игры остаётся согласованным, даже если у кого-то поле на экране отстаёт на кадр.

## Устройство примера

Только один игрок может менять общее состояние. Выбрать его через `Networking.GetInstanceOwner()` нельзя. В текущей сборке игры это заглушка, которая не возвращает реального игрока. Каждый клиент вызывает `GetAuthority()`, чтобы выбрать игрока с наименьшим сетевым идентификатором из `Player.GetAllPlayers()`. Идентификаторы назначает сервер, и на всех клиентах они совпадают, поэтому все выбирают одного игрока. Методы, меняющие поле (`ApplyMove`, `ResetLocal`), вызываются только из ветки с проверкой `IsAuthority()` или из обработчика сообщения, которое получил управляющий игрок. Метод `OnCellClicked` меняет `board[]` напрямую только при нажатии у управляющего игрока. Оставьте эту возможность только ему.

У каждого входящего сообщения проверяйте отправителя. Чтобы другой клиент не мог подделать `MSG_STATE` и перезаписать поле, отклоняйте это сообщение, если отправитель не совпадает с результатом `GetAuthority()`. Для `MSG_MOVE` определяйте знак (X или O) по объекту Player отправителя. Значение из самого запроса может быть подставным.

Сообщение `MSG_STATE` отправляется после каждого допустимого хода. При обычной игре вдвоём это всего несколько сообщений в минуту. Управляющий игрок также рассылает снимок из `OnPlayerJoined`, чтобы новые участники сразу увидели текущее поле. Когда игрок выходит, `OnPlayerLeft` передаёт его в `IsAuthority(player)`, чтобы исключить из проверки. Пока обрабатывается событие, уходящий игрок ещё может быть в списке. Если вышел управляющий игрок, управление принимает игрок с наименьшим из оставшихся сетевых идентификаторов и тут же рассылает состояние поля. Для ходов используйте `SendType.Reliable`. При отправке через `SendType.Unreliable` потерянное сообщение лишит игрока хода.

Одновременные ходы обрабатывайте в порядке получения на клиенте управляющего игрока. Метки времени для сортировки не нужны. Проверяйте запоздавшие ходы по состоянию поля на момент получения сообщения. Метод `Player.GetAllPlayers()` может возвращать игроков в разном порядке на разных клиентах, поэтому распределять роли по позиции в списке нельзя. Метод `BindPlayers()` сортирует игроков по сетевому идентификатору и повторно запускается на событиях `OnPlayerJoined` и `OnPlayerLeft`.

Атрибут `[WasmSerialized]` у массива клеток позволяет задать тестовое состояние поля в Inspector и передать его скрипту при запуске.

## Валидатор

Вставьте `TurnBasedGame.cs` в [валидатор](../../validator.mdx) и выберите контекст **World**. Скрипт определяет игровые события `OnPlayerJoined` и `OnPlayerLeft`.

## Как расширить пример

| Что добавить | Как сделать |
| --- | --- |
| Больше двух игроков | Сделайте очередь в лобби на основе `Queue<Player>`. Когда место X или O освободится, отдайте его следующему зрителю из очереди. |
| Повторная партия | После победы покажите кнопку «Сыграть ещё?», которая отправляет `MSG_RESET`. |
| Режим зрителя | Зрители могут только смотреть на поле. Для них `MyMarker` возвращает 0, а нажатия на клетки ничего не меняют. |
| Обработка отключения | Если X выходит посреди партии, назначьте на его место следующего игрока из очереди и разошлите состояние. |
| Таймер хода | Пусть управляющий игрок следит за лимитом в 30 секунд на ход. Если игрок не успеет сделать ход, он проиграет. |

## Полный исходный код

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

## По теме

На странице [Сетевой обмен](../../networking.md) описано, как поручить управление общим состоянием игроку с наименьшим сетевым идентификатором. В разделе [Сетевые события](../../events.md#networking-events) перечислены `OnPlayerJoined` и `OnPlayerLeft`. Более простой пример синхронизации одного значения показан на странице [06: Сетевой счётчик](../06-networked-counter.md).
