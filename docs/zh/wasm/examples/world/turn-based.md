---
title: 回合制游戏
description: 适用于世界的双人井字棋示例，由网络 ID 最小的玩家担任权威端，校验每次落子并广播棋盘状态。
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

在这个 3×3 的井字棋示例中，按网络 ID 从小到大选出两名玩家，分别执 X 和 O。每次落子都由同一个权威端校验，即网络 ID 最小的玩家。因此，只要执 X 的玩家仍在实例中，就由该玩家担任权威端。玩家点击棋格时，客户端向权威端发送 `MSG_MOVE`，由权威端在确认落子合法后更新棋盘，并向所有玩家广播新状态。这个简短的示例完整展示了由单一权威端处理的回合制玩法。脚本调用的接口也对道具开放，但供多人共用的棋盘适合放在世界中。

## 场景设置 [#scene-setup]

创建一个世界空间的 Canvas，在其中将按钮排成 3×3 网格。将每个按钮的 `onClick` 设为调用 `OnCellClicked(int)`，目标为 `TurnBasedGame` 组件，并为调用指定固定的 int 实参，从左上角的 `0` 依次编号至右下角的 `8`。构建时，CCK 会将这些调用重新绑定到 `TriggerScriptEventInt`。

在每个棋格下添加带 `TextMeshProUGUI` 的子对象，再按 0 至 8 的顺序将这些文本组件填入 `cellLabels[]` 数组。添加 `statusLabel`（TMP）以显示当前回合及获胜信息，并将「重置」按钮绑定到 `OnResetClicked`。两个回调方法均声明为 `public`，并带有 `[ExternallyVisible]` 特性。

## 消息协议 [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

所有消息均采用 `SendType.Reliable`。其他玩家的落子和重置请求只发给权威端（`new short[] { owner.GetNetworkId() }`，其中 `owner` 为 `GetAuthority()` 的返回值），权威端发出的状态快照则广播给所有玩家（`playerIds: null`）。消息统一通过 `BufferWriter` 打包，由接收端用 `BufferReader` 读取。

## 权威端处理流程 [#the-authority-loop]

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

点击棋格本身不会改写本地棋盘，只有权威端能修改棋盘，其他客户端收到权威端发来的 `MSG_STATE` 后才会更新本地棋盘。这样，即使某个客户端的棋盘显示晚了一帧，各端仍能保持对局状态一致。

## 设计说明 [#design-notes]

共享状态仅由权威端写入。当前游戏版本中的 `Networking.GetInstanceOwner()` 只是占位实现，无法返回实际的玩家，因此各客户端都通过 `GetAuthority()` 从 `Player.GetAllPlayers()` 返回的玩家中选出网络 ID 最小的一位。网络 ID 由服务器分配，在各客户端上均相同，因而各端都会选出同一名玩家。修改棋盘的入口（`ApplyMove` 和 `ResetLocal`）只允许从 `IsAuthority()` 条件成立的分支调用，或在权威端处理收到的消息时调用。`OnCellClicked` 只有在权威端玩家点击棋格时才会直接写入 `board[]`，因此这条路径应继续仅供权威端处理自己的点击。

逐条核对收到的消息的发送者。为防止其他客户端伪造 `MSG_STATE` 并改写棋盘，只接受 `GetAuthority()` 所选玩家发出的此类消息。处理 `MSG_MOVE` 时，以发送者的 Player 身份为准，忽略客户端自行声明执 X 或 O 的信息。

每次合法落子后只发送一条 `MSG_STATE`，无需逐帧发送。两名玩家按通常的节奏落子时，每分钟只会产生几条消息。权威端还会在 `OnPlayerJoined` 中广播棋盘，使后加入的玩家立即获得当前状态。有人离开时，由于该玩家在事件执行期间可能仍在列表中，`OnPlayerLeft` 会将该玩家传给 `IsAuthority(player)`，以便选取权威端时将其排除。如果离开的是权威端，网络 ID 次小的玩家会立即接管并重新广播棋盘。落子消息采用 `SendType.Reliable`，因为使用 `SendType.Unreliable` 时，丢失一条消息就会让玩家错过一个回合，影响对局体验。

落子请求同时发出时，以权威端本地的处理顺序为准，无需按时间戳排列。较晚到达的请求在收到时按棋盘当时的状态校验。由于 `Player.GetAllPlayers()` 在不同客户端上的返回顺序不一致，不要按玩家在列表中的位置决定谁执 X 或 O。`BindPlayers()` 按网络 ID 排序，并在 `OnPlayerJoined` 和 `OnPlayerLeft` 中重新运行。

为棋盘数组添加 `[WasmSerialized]`，即可在运行时保留 Inspector 中填写的测试状态。

## 脚本验证器 [#validator]

将 `TurnBasedGame.cs` 粘贴到[脚本验证器](../../validator.mdx)中，选择 **World** 上下文。脚本定义了 `OnPlayerJoined` 和 `OnPlayerLeft` 两个游戏事件。

## 扩展方案 [#extending-it]

| 扩展方向 | 实现思路 |
| --- | --- |
| 支持三人及以上 | 用 `Queue<Player>` 在大厅维护候场队列，X 或 O 出现空位时，按队列顺序让观战玩家补位。 |
| 重赛流程 | 一方获胜后显示「再来一局？」按钮，点击后发送 `MSG_RESET`。 |
| 观战视图 | 观战玩家只能查看棋盘。此时 `MyMarker` 返回 0，点击棋格无效果。 |
| 断线处理 | 若执 X 的玩家在对局中途离开，由队列中的下一名玩家补位，再广播棋盘状态。 |
| 落子时限 | 由权威端执行每回合 30 秒的落子时限，当前玩家若未在时限内落子即判负。 |

## 完整源码 [#full-source]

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

## 相关页面 [#related]

权威端的选取规则见[网络通信](../../networking.md)，[网络通信事件](../../events.md#networking-events)一节列出了 `OnPlayerJoined` 和 `OnPlayerLeft`。只同步一个数值的简化用法见[示例 06：联网计数器](../06-networked-counter.md)。
