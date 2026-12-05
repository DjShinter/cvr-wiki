---
title: 回合制游戏
description: 一个可放在世界里的双人井字棋游戏，由网络 ID 最小的玩家担任权威端，校验每一步落子并广播棋盘状态。
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

这是一个 3×3 的井字棋棋盘。网络 ID 最小的两名玩家分别执 X 和 O。网络 ID 最小的玩家担任权威端，校验每一步落子，因此只要执 X 的玩家还在实例里，就由这名玩家负责。玩家点击格子时，客户端向权威端发送 `MSG_MOVE`。如果落子合法，权威端就更新棋盘，并把新状态广播给所有人。这个简短的示例完整演示了如何用单个权威端实现回合制玩法。脚本所用的接口在道具中也能调用，但供多人共用的棋盘适合放在世界里。

## 场景设置

在世界空间的 Canvas 上排出 3×3 个按钮。每个按钮的 `onClick` 都调用 `OnCellClicked(int)`，目标是 `TurnBasedGame` 组件。为每次调用指定一个静态 int 参数，左上角为 `0`，右下角为 `8`。构建时，这些调用会重新绑定到 `TriggerScriptEventInt`。

给每个格子添加一个 `TextMeshProUGUI` 子对象，再按 0 到 8 的顺序填入 `cellLabels[]` 数组。添加 `statusLabel`（TMP）显示当前回合和获胜消息，再添加一个 Reset 按钮并接到 `OnResetClicked`。两个目标方法都是 `public`，并带有 `[ExternallyVisible]` 特性。

## 消息协议

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

所有消息都使用 `SendType.Reliable`。其他玩家的落子和重置请求只发给权威端（`new short[] { owner.GetNetworkId() }`，其中 `owner` 是 `GetAuthority()` 的返回值）。权威端则向所有玩家发送快照（`playerIds: null`）。每条消息都用 `BufferWriter` 打包，再用 `BufferReader` 读取。

## 权威端处理流程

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

玩家点击格子时不会自行改写本地棋盘。棋盘只能由权威端修改，或在收到权威端发来的 `MSG_STATE` 时更新。即使某位玩家看到的画面落后一帧，各端也能保持一致。

## 设计说明

只有权威端能写入共享状态。`Networking.GetInstanceOwner()` 在当前游戏版本中只是占位实现，无法返回有效的玩家，因此每个客户端都运行 `GetAuthority()`，从 `Player.GetAllPlayers()` 中选出网络 ID 最小的玩家。服务器分配的网络 ID 在各客户端上相同，因此各端会选中同一名玩家。`ApplyMove` 和 `ResetLocal` 这两条修改棋盘的路径，只能从 `IsAuthority()` 分支或权威端的消息处理函数中调用。`OnCellClicked` 只有在权威端自己点格子时才直接修改 `board[]`。这条路径应只供权威端使用。

收到消息时，每次都检查发送者。对于 `MSG_STATE`，只接受 `GetAuthority()` 所确定的玩家发来的消息，避免其他客户端伪造消息改写棋盘。处理 `MSG_MOVE` 时，根据发送者对应的 Player 对象确定棋子是 X 还是 O。

每次合法落子后发送一条 `MSG_STATE`。两名玩家以通常的速度点击时，每分钟只需发几条消息。权威端也会在 `OnPlayerJoined` 中广播，好让新玩家立即拿到当前状态。有人离开时，`OnPlayerLeft` 将离开的玩家作为要忽略的人传给 `IsAuthority(player)`，因为事件执行期间该玩家可能仍在列表中。如果离开的是权威端，网络 ID 次小的玩家就会接管，并立即重新广播棋盘。落子消息使用 `SendType.Reliable`。使用 `SendType.Unreliable` 时，丢一条消息就可能让玩家白白错过一个回合。

按权威端本地收到的顺序处理同时发来的落子请求。迟到的请求在收到时按当时的棋盘状态校验，无需按时间戳排序。`Player.GetAllPlayers()` 返回的玩家顺序因客户端而异。`BindPlayers()` 按网络 ID 排序后再分配角色，并在 `OnPlayerJoined` 和 `OnPlayerLeft` 中重新运行。

给棋盘数组加上 `[WasmSerialized]` 后，你就可以在 Inspector 中填入测试状态，并在运行时用这份状态开局。

## 验证器

将 `TurnBasedGame.cs` 粘贴到[验证器](../../validator.mdx)中，选择 **World** 上下文。脚本定义了 `OnPlayerJoined` 和 `OnPlayerLeft` 两个游戏事件。

## 扩展玩法

| 扩展 | 思路 |
| --- | --- |
| 支持两人以上 | 用 `Queue<Player>` 在大厅维护候场队列。有空位时，让观战者轮流补到 X 或 O 位。 |
| 再来一局 | 分出胜负后，显示「再来一局？」按钮，点击后发送 `MSG_RESET`。 |
| 观战视图 | 未参赛的玩家只能查看棋盘。对他们来说，`MyMarker` 返回 0，点击棋盘不会产生效果。 |
| 处理掉线 | 如果执 X 的玩家中途离开，让队列中的下一名玩家补位，然后广播状态。 |
| 落子计时 | 由权威端执行每回合 30 秒的限时。如果当前玩家未能及时落子，就判负。 |

## 完整源码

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

## 相关文档

[网络通信](../../networking.md)介绍了由网络 ID 最小的玩家担任权威端的做法。[网络通信事件](../../events.md#networking-events)一节列出了 `OnPlayerJoined` 和 `OnPlayerLeft`。如果想看只同步一个数值的简单示例，参阅[示例 06：联网计数器](../06-networked-counter.md)。
