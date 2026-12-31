---
title: 回合制游戏
description: 适用于世界的双人井字棋游戏，由网络 ID 最小的玩家担任权威端，校验每次落子并广播棋盘状态。
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "3803cce71134"
---

这个示例使用一张 3×3 的井字棋棋盘，按网络 ID 选出两名对弈玩家，ID 最小的执 X，第二小的执 O。所有落子都由网络 ID 最小的玩家担任权威端并进行校验，也就是说，只要执 X 的玩家还在实例中，就由该玩家负责校验。客户端在玩家点击棋格时向权威端发送 `MSG_MOVE`，权威端确认落子合法后更新棋盘，并向所有玩家广播新状态。这是一个由单一权威端控制的完整小型回合制游戏示例。脚本面向世界编写，所调用的接口也适用于道具，不过共享棋盘应放在世界中。

## 场景设置 [#scene-setup]

创建世界中的 Canvas，将按钮排成 3×3 网格。在每个按钮的 On Click () 中配置对 `OnCellClicked(int)` 的调用，目标为 `TurnBasedGame` 组件，并在对应条目中填写静态 int 实参，从左上角棋格的 `0` 到右下角的 `8`。

为每个棋格添加一个带有 `TextMeshProUGUI` 的子对象，在世界中的 GameObject 上添加 `TurnBasedGame` 组件，并按 0 到 8 的顺序填写其 `Cell Labels` 数组。添加 `statusLabel`（TMP）以显示当前轮到哪方落子及获胜信息，再添加一个 Reset 按钮并绑定到 `OnResetClicked`。两个目标方法均为 `public`，且带有 `[ExternallyVisible]` 特性。

## 消息协议 [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

所有消息均采用 `SendType.Reliable`。其他玩家的落子和重置请求只发往权威端（`new short[] { owner.GetNetworkId() }`，其中 `owner` 是 `GetAuthority()` 的返回值），权威端的状态快照则发给所有玩家（`playerIds: null`）。每条消息都通过 `BufferWriter` 构造，再由 `BufferReader` 读取。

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

玩家点击棋格时不会自行写入本地棋盘。只有权威端或权威端发来的 `MSG_STATE` 消息才能改变棋盘状态。因此，即使其他玩家看到的画面落后了一帧，各端的对局状态仍能保持一致。

## 设计说明 [#design-notes]

只有权威端可以写入共享状态。当前游戏版本中的 `Networking.GetInstanceOwner()` 仍是占位实现，无法返回实际的玩家，因而各客户端都调用 `GetAuthority()`，从 `Player.GetAllPlayers()` 返回的玩家中选取网络 ID 最小的一位。网络 ID 由服务器分配，在每个客户端上都相同，所以各端选出的权威端是同一名玩家。所有修改棋盘的操作（`ApplyMove`、`ResetLocal`）仅从 `IsAuthority()` 条件分支或权威端收到的消息处理方法中调用。只有权威端玩家点击棋格时，`OnCellClicked` 才会直接修改 `board[]`。这条路径专供权威端处理自身的点击，不应向其他玩家开放。

每次收到消息时都要核对发送者。为防止其他客户端伪造 `MSG_STATE` 并改写棋盘，只接受 `GetAuthority()` 返回的玩家所发出的消息。处理 `MSG_MOVE` 时，根据发送者的 Player 身份确定落子的符号（X 或 O），切勿采用客户端自行声明的符号。

每次合法落子只发送一次 `MSG_STATE`，无需逐帧发送。按两名玩家通常的落子速度，每分钟只需发送几条消息。权威端还会在 `OnPlayerJoined` 中广播状态，让后加入的玩家立即获得当前棋盘。玩家离开时可能仍列在当前玩家列表中，因此 `OnPlayerLeft` 将离开的玩家传给 `IsAuthority(player)`，选取权威端时会将其排除。如果离开的是权威端，网络 ID 次小的玩家就会接管并立即重新广播棋盘。落子消息使用 `SendType.Reliable` 而非 `SendType.Unreliable`，因为一旦消息丢失，玩家就会失去一次落子的机会，影响对局体验。

同时发出的落子请求无需按时间戳排序，以权威端本地的处理顺序为准。较晚到达的请求在收到时按当时的棋盘状态校验。`Player.GetAllPlayers()` 在各客户端返回的玩家顺序不同，切勿根据玩家在列表中的位置分配对弈身份。`BindPlayers()` 按网络 ID 排序，并在 `OnPlayerJoined` 和 `OnPlayerLeft` 中再次执行。

Unity 不显示带有 `[WasmSerialized]` 特性的私有字段，因此每次加载时棋盘都是空的。如需在 Inspector 中预先摆好测试棋局，将棋盘字段声明为 `[SerializeField] private byte[] board = new byte[9];`。

## 测试 [#test-it]

游戏需要两名玩家。上传世界后，从两个客户端加入同一个实例（可找另一名玩家或使用第二个账号），因为 Build & Test 只会在本地客户端加载世界。

1. 确认状态显示「X's turn」。让执 X 的玩家点击一个棋格，两个客户端的对应棋格中都会出现 X。
2. 切换到执 O 的客户端落子。未轮到该玩家时点击棋格，或点击已有棋子的棋格，均无效果。
3. 将三个相同符号连成一条线，确认显示获胜信息，再按下 Reset。
4. 使用另一个客户端在对局期间加入实例。该客户端的世界加载就绪后，棋盘会立即显示当前状态。

## 脚本验证 [#validator]

将 `TurnBasedGame.cs` 粘贴到[验证器](../../validator.mdx)，选择 **World** 上下文。脚本定义了 `OnPlayerJoined` 和 `OnPlayerLeft` 游戏事件。

## 玩法扩展 [#extending-it]

| 扩展方向 | 实现思路 |
| --- | --- |
| 支持两人以上 | 用 `Queue<Player>` 在大厅维护候场队列，X 或 O 有空位时，按顺序安排观战玩家补位。 |
| 重赛流程 | 一方获胜后显示「再来一局？」按钮，点击后发送 `MSG_RESET`。 |
| 观战视图 | 未参与对局的玩家只能查看棋盘，此时 `MyMarker` 返回 0，点击棋格无效果。 |
| 断线处理 | 如果执 X 的玩家在对局中途离开，由队列中的下一名玩家补位，再广播状态。 |
| 落子计时 | 由权威端执行每回合 30 秒的时限，当前玩家未及时落子则判负。 |

## 完整源码 [#full-source]

也可下载 [/assets/examples/world/TurnBasedGame.cs](/assets/examples/world/TurnBasedGame.cs)。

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

## 相关文档 [#related]

[网络通信](../../networking.md)介绍了按最小网络 ID 选取权威端的方式，[玩家事件](../../events.md#player-events)一节列出了 `OnPlayerJoined` 和 `OnPlayerLeft`。如需只同步单个数值的简单示例，参阅[示例 06：联网计数器](../06-networked-counter.md)。
