---
title: Пошаговая игра
description: Пример крестиков-ноликов для двух игроков в мире, где игрок с наименьшим сетевым идентификатором проверяет каждый ход и рассылает состояние поля.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

В крестиках-ноликах на поле 3×3 за X играет участник с наименьшим сетевым идентификатором, а за O тот, чей идентификатор следующий по порядку. Пока X остаётся в экземпляре мира, он проверяет каждый ход. При нажатии на клетку клиент отправляет управляющему игроку сообщение `MSG_MOVE`. Если ход допустим, управляющий игрок обновляет поле и рассылает новое состояние всем клиентам. Этот небольшой законченный пример показывает, как устроить пошаговую игру, в которой общим состоянием управляет один игрок. Все вызовы скрипта доступны и предметам, а общее игровое поле размещается в мире.

## Настройка сцены [#scene-setup]

Создайте в мире Canvas и разместите на нём кнопки сеткой 3×3. Настройте событие `onClick` каждой кнопки на вызов метода `OnCellClicked(int)` компонента `TurnBasedGame`, указав фиксированный целочисленный аргумент от `0` для верхней левой клетки до `8` для нижней правой. Во время сборки эта привязка заменяется вызовом `TriggerScriptEventInt`.

Добавьте к каждой клетке дочерний объект с компонентом `TextMeshProUGUI` и заполните массив `cellLabels[]` в порядке индексов от 0 до 8. Добавьте `statusLabel` (TMP), чтобы показывать, чей сейчас ход и кто одержал победу, затем настройте кнопку Reset на вызов `OnResetClicked`. Оба метода, на которые ссылаются кнопки, объявлены с модификатором `public` и помечены атрибутом `[ExternallyVisible]`.

## Протокол сообщений [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Все сообщения отправляются с надёжной доставкой `SendType.Reliable`. Запросы на ход или сброс от других игроков адресуются только управляющему игроку (`new short[] { owner.GetNetworkId() }`, где `owner` хранит результат `GetAuthority()`), а снимки состояния он рассылает всем (`playerIds: null`). Для формирования сообщений скрипт использует `BufferWriter`, а для чтения `BufferReader`.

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

Когда на клетку нажимает участник, который не управляет общим состоянием, его клиент не меняет свою копию поля напрямую. Изменения вносит управляющий игрок, а остальные клиенты обновляют поле только по его сообщению `MSG_STATE`. Так состояние игры остаётся согласованным, даже если у другого игрока поле на экране обновится на кадр позже.

## Особенности реализации [#design-notes]

Общее состояние может менять только управляющий игрок. Определить его через `Networking.GetInstanceOwner()` нельзя, поскольку в текущей сборке игры это заглушка, которая не возвращает реального игрока. Каждый клиент вызывает `GetAuthority()`, чтобы выбрать из списка `Player.GetAllPlayers()` игрока с наименьшим сетевым идентификатором. Идентификаторы назначает сервер, поэтому на всех клиентах и значения, и результат выбора совпадают. Методы, которые меняют поле (`ApplyMove`, `ResetLocal`), вызываются только в ветке с проверкой `IsAuthority()` либо при обработке сообщения, полученного управляющим игроком. В `OnCellClicked` сохраняйте возможность напрямую менять `board[]` только для нажатий самого управляющего игрока.

Проверяйте отправителя каждого входящего сообщения. Отклоняйте `MSG_STATE` от любого игрока, кроме того, которого возвращает `GetAuthority()`, чтобы другие клиенты не могли подделать снимок состояния и перезаписать поле. Для `MSG_MOVE` определяйте знак (X или O) только по объекту Player отправителя, поскольку значение из самого запроса может быть подставным.

Скрипт не рассылает `MSG_STATE` в каждом кадре. На каждый допустимый ход приходится одно сообщение, поэтому при обычной игре вдвоём их всего несколько в минуту. Управляющий игрок также рассылает снимок при обработке `OnPlayerJoined`, чтобы новые участники сразу увидели текущее поле. При выходе игрока обработчик `OnPlayerLeft` передаёт его в `IsAuthority(player)`, чтобы исключить из проверки, поскольку тот ещё может присутствовать в списке. Если экземпляр мира покидает управляющий игрок, управление переходит к игроку с наименьшим из оставшихся сетевых идентификаторов, и он сразу рассылает состояние поля. Отправляйте ходы с `SendType.Reliable`, поскольку при `SendType.Unreliable` потеря сообщения лишает игрока хода и портит впечатление от игры.

Обрабатывайте одновременные ходы в том порядке, в котором их получает клиент управляющего игрока, без сортировки по меткам времени. Если ход пришёл с задержкой, проверяйте его по состоянию поля на момент получения сообщения. Порядок игроков в списке из `Player.GetAllPlayers()` различается от клиента к клиенту, поэтому при распределении ролей нельзя опираться на позиции в списке. Метод `BindPlayers()` упорядочивает игроков по сетевому идентификатору и вызывается заново при событиях `OnPlayerJoined` и `OnPlayerLeft`.

Благодаря атрибуту `[WasmSerialized]` у массива клеток скрипт при запуске получает тестовое состояние поля, заданное в окне Inspector.

## Валидатор [#validator]

Для проверки вставьте `TurnBasedGame.cs` в [валидатор](../../validator.mdx) и выберите контекст **World**. В скрипте определены обработчики игровых событий `OnPlayerJoined` и `OnPlayerLeft`.

## Варианты расширения [#extending-it]

| Что добавить | Как сделать |
| --- | --- |
| Больше двух игроков | Сделайте очередь в лобби на основе `Queue<Player>`. Когда место X или O освободится, отдайте его следующему зрителю из очереди. |
| Повторная партия | После победы покажите кнопку «Сыграть ещё?», которая отправляет `MSG_RESET`. |
| Режим зрителя | Зрители могут только смотреть на поле. Для них `MyMarker` возвращает 0, а нажатия на клетки ничего не меняют. |
| Обработка отключения | Если X выходит посреди партии, назначьте на его место следующего игрока из очереди и разошлите состояние. |
| Таймер хода | Пусть управляющий игрок следит за лимитом в 30 секунд на ход. Если игрок не успеет сделать ход, он проиграет. |

## Полный исходный код [#full-source]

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

Схема, в которой общее состояние ведёт игрок с наименьшим сетевым идентификатором, описана на странице [«Сетевой обмен»](../../networking.md), а события `OnPlayerJoined` и `OnPlayerLeft` перечислены в разделе [«Сетевые события»](../../events.md#networking-events). Пример [«06. Сетевой счётчик»](../06-networked-counter.md) проще, поскольку в нём синхронизируется всего одно значение.
