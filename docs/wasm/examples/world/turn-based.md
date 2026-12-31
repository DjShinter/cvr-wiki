---
title: Turn-Based Game
description: A two-player tic-tac-toe game for worlds where one authority, the player with the lowest network id, validates every move and broadcasts the board.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
---

This is a 3×3 tic-tac-toe board where network ids decide the players: the two players with the lowest network ids become X and O. One authority validates every move, and that is the player with the lowest network id (so X, while X is in the instance). A client who clicks a cell sends a `MSG_MOVE` to the authority, and the authority applies it if it is legal and broadcasts the new state to everyone. It is a small, complete example of turn-based play with a single authority. It is written for a world; the script only uses calls that props have too, but a shared game board belongs in the world.

## Scene setup

Build a world Canvas with a 3×3 grid of buttons. Each button's On Click () calls `OnCellClicked(int)` on the `TurnBasedGame` component with a static int argument typed into the entry, from `0` for the top-left cell through `8` for the bottom-right.

Give each cell a `TextMeshProUGUI` child, put the `TurnBasedGame` component on a GameObject in the world, and fill its `Cell Labels` array in order 0..8. Add a `statusLabel` (TMP) for turn and winner messages and a Reset button wired to `OnResetClicked`. Both targets are `public` and `[ExternallyVisible]`.

## Message protocol

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

All messages use `SendType.Reliable`. Moves and resets from other players go only to the authority (`new short[] { owner.GetNetworkId() }`, where `owner` is the result of `GetAuthority()`), while snapshots from the authority go to everyone (`playerIds: null`). Each message is built with a `BufferWriter` and read with a `BufferReader`.

## The authority loop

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

Players never write to their local board from a click. The board only changes through the authority or through an incoming `MSG_STATE` from the authority, which keeps the game consistent even if another player's view is a frame behind.

## Design notes

The authority is the only writer of shared state. `Networking.GetInstanceOwner()` cannot fill that role, because in the current game build it is a placeholder that returns no real player. So every client runs `GetAuthority()`, which picks the player with the lowest network id from `Player.GetAllPlayers()`. Network ids come from the server and match on every client, so they all agree on the same player. Every path that changes the board (`ApplyMove`, `ResetLocal`) is only called from an `IsAuthority()` branch or inside a handler for a message the authority received. `OnCellClicked` only changes `board[]` directly when the clicker is the authority. That path exists for the authority's own clicks, so keep it closed to everyone else.

Check the sender on every inbound message. Another client shouldn't be able to spoof a `MSG_STATE` and rewrite the board, so reject anything whose sender isn't `GetAuthority()`. For `MSG_MOVE`, the marker (X or O) comes from the sender's Player identity, never from something the client claims.

`MSG_STATE` goes out once per legal move rather than every frame, which for two players clicking at typical rates is a handful of messages per minute. The authority also broadcasts from `OnPlayerJoined` so late joiners get the current state straight away. When a player leaves, `OnPlayerLeft` passes them to `IsAuthority(player)` as the player to ignore (they can still be listed while the event runs), so if the authority left, the next lowest network id takes over and rebroadcasts the board right away. Moves use `SendType.Reliable` rather than `SendType.Unreliable`, because a dropped move means a lost turn and a frustrated player.

Don't try to order concurrent moves by timestamp. The authority's local order is what counts, and late arrivals are validated against the current board when they are received. `Player.GetAllPlayers()` returns players in a different order on each client, so never use the list position to hand out roles. `BindPlayers()` sorts by network id instead and runs again on `OnPlayerJoined` and `OnPlayerLeft`.

Unity does not show `[WasmSerialized]` private fields, so the board starts empty on every load. To lay out a test position in the inspector, declare it `[SerializeField] private byte[] board = new byte[9];`.

## Test it

The game needs two players, so upload the world and join the same instance from two clients (another player or a second account); Build & Test only loads it on your own client.

1. The status shows "X's turn". The client that is X clicks a cell and an X appears on both clients.
2. The other client, O, takes the next turn. Clicking out of turn, or on a taken cell, does nothing.
3. Finish a line to see the winner message, then press Reset.
4. Have another client join mid-game. Its board shows the current state as soon as its copy of the world is ready.

## Validator

Paste `TurnBasedGame.cs` into the [validator](../../validator.mdx) with the **World** context. It defines the game events `OnPlayerJoined` and `OnPlayerLeft`.

## Extending it

| Extension | Idea |
| --- | --- |
| More than 2 players | A lobby queue with `Queue<Player>` that rotates spectators into X or O as slots free up. |
| Rematch flow | After a win, show a "play again?" button that sends `MSG_RESET`. |
| Spectator view | Non-participants see the board read-only: `MyMarker` returns 0 and their clicks do nothing. |
| Disconnect handling | If X leaves mid-game, promote the next player from the queue and broadcast. |
| Move timer | The authority enforces a 30-second turn timer, and the current player forfeits if they don't move in time. |

## Full source

You can also download it as [/assets/examples/world/TurnBasedGame.cs](/assets/examples/world/TurnBasedGame.cs).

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

## Related

[Networking](../../networking.md) covers the lowest network id authority pattern, and the [player events](../../events.md#player-events) section lists `OnPlayerJoined` and `OnPlayerLeft`. For a simpler networked example with a single value, see [Example 06: Networked Counter](../06-networked-counter.md).
