---
title: ターン制ゲーム
description: ワールドで２人で遊ぶ三目並べです。ネットワーク ID が最も小さいプレイヤーが更新権限を持ち、すべての手を検証して盤面を配信します。
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

３×３の盤面を使った三目並べです。ネットワーク ID が小さい順に２人が対戦し、１人目が X、２人目が O を担当します。最も小さいネットワーク ID を持つプレイヤーがすべての手を検証します。X がインスタンスにいる間は X がその役目です。クライアントがマスをクリックすると、更新権限を持つプレイヤーに `MSG_MOVE` を送ります。その手が有効なら盤面に反映し、新しい状態を全員に配信します。１人に更新権限を持たせるターン制ゲームを、一通りの流れが分かる小さなサンプルにまとめています。スクリプトが呼び出す API はプロップでも使えますが、全員で共有する盤面はワールドに置きます。

## シーンの設定

ワールド内に Canvas を作成し、ボタンを３×３に並べてください。各ボタンの `onClick` の呼び出し先に `OnCellClicked(int)` を指定します。参照先は `TurnBasedGame` コンポーネントで、引数には固定の整数値を指定します。左上のマスは `0`、右下のマスは `8` です。ビルド時に、この呼び出しの参照先は `TriggerScriptEventInt` に付け替えられます。

各マスの子に `TextMeshProUGUI` を追加し、０から８の順に `cellLabels[]` 配列に割り当ててください。手番や勝者を表示する `statusLabel`（TMP）と、`OnResetClicked` に接続した「Reset」ボタンも追加します。ボタンから呼び出す２つのメソッドは、どちらも `public` で、`[ExternallyVisible]` が付いています。

## メッセージプロトコル

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

すべてのメッセージに `SendType.Reliable` を使います。ほかのプレイヤーが手を打つときやリセットするときは、更新権限を持つプレイヤーにだけ送信します（`new short[] { owner.GetNetworkId() }`。`owner` は `GetAuthority()` の戻り値です）。更新権限を持つプレイヤーはスナップショットを全員に送信します（`playerIds: null`）。メッセージは `BufferWriter` で組み立て、`BufferReader` で読み取ります。

## 手の検証から盤面の配信まで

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

プレイヤーがマスをクリックしても、クライアント側で独自に盤面を書き換えることはありません。盤面が変わるのは、更新権限を持つプレイヤーが変更を反映したときか、そのプレイヤーから `MSG_STATE` を受信したときだけです。ほかのプレイヤーの表示が１フレーム遅れていても、盤面の状態はこれでそろいます。

## 設計上の注意点

共有状態に書き込めるのは、更新権限を持つプレイヤーだけです。現行のゲームビルドでは `Networking.GetInstanceOwner()` がプレースホルダーで、実際のプレイヤーを返さないので、この役割の決定には使えません。各クライアントは `GetAuthority()` を呼び出し、`Player.GetAllPlayers()` からネットワーク ID が最も小さいプレイヤーを選びます。ネットワーク ID はサーバーが割り当て、どのクライアントでも同じなので、全員が同じプレイヤーを選びます。盤面を変更する `ApplyMove` と `ResetLocal` は、`IsAuthority()` の判定を通った分岐か、更新権限を持つプレイヤーが受信したメッセージの処理内でのみ呼び出します。`OnCellClicked` が `board[]` を直接変更するのは、更新権限を持つプレイヤー本人がクリックしたときだけです。この経路は本人の入力専用にしてください。

受信したメッセージは毎回、送信元を確認してください。ほかのクライアントに `MSG_STATE` を偽装されて盤面を書き換えられないよう、送信元が `GetAuthority()` の戻り値と一致しない状態メッセージは破棄します。`MSG_MOVE` では、クライアントの自己申告を使わず、送信元の Player を照合して、対応する記号（X または O）を決めます。

`MSG_STATE` は毎フレーム送る必要はなく、有効な手を反映するたびに１回送ります。２人が普通のペースでクリックするなら、１分あたり数件で済みます。途中参加したプレイヤーが現在の盤面をすぐ受け取れるよう、更新権限を持つプレイヤーは `OnPlayerJoined` でも配信します。プレイヤーが退出すると、`OnPlayerLeft` は退出者を選出の対象から外すため、`IsAuthority(player)` にそのプレイヤーを渡します。イベントの処理中は退出者がまだ一覧に残っていることがあるためです。更新権限を持つプレイヤーが退出した場合は、次にネットワーク ID が小さいプレイヤーが引き継ぎ、盤面をすぐに再配信します。手の送信には `SendType.Reliable` を使ってください。`SendType.Unreliable` でメッセージが失われると、プレイヤーがせっかく打った手が反映されません。

ほぼ同時に送られた手をタイムスタンプで並べ替える必要はありません。更新権限を持つプレイヤー側の処理順を採用します。遅れて届いた手は、その時点の盤面に照らして検証します。`Player.GetAllPlayers()` が返すプレイヤーの順番はクライアントごとに異なるため、一覧の位置で役割を割り当てないでください。`BindPlayers()` はネットワーク ID で並べ替え、`OnPlayerJoined` と `OnPlayerLeft` のたびに実行し直します。

盤面の配列に `[WasmSerialized]` を付けると、Inspector で入力したテスト用の状態をランタイムに引き継げます。

## バリデーター

[バリデーター](../../validator.mdx) に `TurnBasedGame.cs` を貼り付け、**World** コンテキストを選択してください。このスクリプトはゲームイベントの `OnPlayerJoined` と `OnPlayerLeft` を定義します。

## 応用

| 拡張 | 実装案 |
| --- | --- |
| ３人以上で遊ぶ | `Queue<Player>` でロビーに待ち行列を作り、X または O の枠が空くたびに観戦者を順番に対戦へ入れます。 |
| 再戦 | 勝者が決まったら「もう一度遊ぶ」ボタンを表示し、押すと `MSG_RESET` を送るようにします。 |
| 観戦 | 対戦に参加していないプレイヤーは盤面を閲覧するだけです。`MyMarker` は０を返し、マスをクリックしても何も起きません。 |
| 切断への対応 | 対戦中に X が退出したら、待ち行列の次のプレイヤーを X に割り当て、状態を配信します。 |
| 手番の制限時間 | 更新権限を持つプレイヤーが手番ごとに３０秒を計り、時間内に手を打たなかったプレイヤーを負けにします。 |

## ソースコード全文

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

## 関連ページ

ネットワーク ID が最も小さいプレイヤーに更新権限を割り当てる方法は [ネットワーク通信](../../networking.md) を参照してください。[ネットワーク通信のイベント](../../events.md#networking-events) には `OnPlayerJoined` と `OnPlayerLeft` が載っています。１つの値を同期する、より単純な例は [サンプル０６：ネットワーク同期カウンター](../06-networked-counter.md) を参照してください。
