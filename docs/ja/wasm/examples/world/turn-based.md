---
title: ターン制ゲーム
description: ワールド向けの 2 人用三目並べです。ネットワーク ID が最も小さいプレイヤーに更新権限を割り当て、すべての手の検証と盤面の配信を任せます。
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

3 × 3 の盤面で遊ぶ三目並べを題材に、1 人のプレイヤーに更新権限を持たせるターン制ゲームを、ひととおり実装したサンプルです。ネットワーク ID が小さい順に 2 人を対戦に割り当て、最小の ID を持つプレイヤーが X、次に小さい ID を持つプレイヤーが O を担当します。すべての手を検証するのはネットワーク ID が最も小さいプレイヤーなので、X がインスタンスにいる間は X がその役割を担います。

更新権限を持たないプレイヤーがマスをクリックすると、そのクライアントは更新権限を持つプレイヤーに `MSG_MOVE` を送ります。更新権限を持つプレイヤーは、その手が有効なら盤面に反映し、新しい状態を全員に配信します。スクリプトが呼び出す API はいずれもプロップで使えますが、全員で盤面を共有するため、このサンプルではワールドに盤面を置きます。

## シーンの設定 [#scene-setup]

ワールド内に Canvas を作成し、ボタンを 3 × 3 に並べます。各ボタンの `onClick` から `OnCellClicked(int)` を呼び出すように設定し、呼び出し先には `TurnBasedGame` コンポーネントを指定します。引数には、左上の `0` から右下の `8` まで、マスに対応する固定の整数を設定します。ビルド時に、このイベントの呼び出し先は `TriggerScriptEventInt` に付け替えられます。

各マスの子に `TextMeshProUGUI` を追加し、マス番号の 0 から 8 まで順に `cellLabels[]` に割り当てます。手番と勝者を表示する `statusLabel`（TMP）と、`OnResetClicked` を呼び出す「Reset」ボタンも追加します。ボタンから呼び出す 2 つのメソッドは、いずれも `public` で、`[ExternallyVisible]` が付いています。

## メッセージプロトコル [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

すべてのメッセージを `SendType.Reliable` で送ります。ほかのプレイヤーが手を打つ場合もリセットする場合も、宛先は更新権限を持つプレイヤーに限り、`new short[] { owner.GetNetworkId() }` で指定します。ここでの `owner` は `GetAuthority()` の戻り値です。更新権限を持つプレイヤーからのスナップショットは、`playerIds: null` を指定して全員に配信します。各メッセージは `BufferWriter` で組み立て、受信側で `BufferReader` を使って読み取ります。

## 手の検証と盤面の配信 [#the-authority-loop]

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

マスのクリックだけでは、更新権限を持たないプレイヤーの盤面は変わりません。盤面を変更できるのは更新権限を持つプレイヤーで、ほかのクライアントはそのプレイヤーから `MSG_STATE` を受信したときに盤面を更新します。ほかのプレイヤーの表示が 1 フレーム遅れていても、この仕組みで盤面の状態が一致します。

## 設計上の注意点 [#design-notes]

共有状態に書き込めるのは、更新権限を持つプレイヤーに限ります。現行のゲームビルドでは `Networking.GetInstanceOwner()` がプレースホルダーで、実際のプレイヤーを返さないため、更新権限の割り当てには使えません。そこで各クライアントは `GetAuthority()` を呼び出し、`Player.GetAllPlayers()` の結果からネットワーク ID が最も小さいプレイヤーを選びます。ネットワーク ID はサーバーが割り当て、どのクライアントからも同じ値を参照できるため、選ばれるプレイヤーは全クライアントで一致します。

盤面を変更する `ApplyMove` と `ResetLocal` を呼び出すのは、`IsAuthority()` の判定を通った分岐か、更新権限を持つプレイヤーが受信したメッセージを処理する箇所に限ります。`OnCellClicked` が直接 `board[]` を変更するのは、更新権限を持つプレイヤー本人がマスをクリックしたときだけです。

メッセージを受信するたびに送信元を確認します。ほかのクライアントが偽の `MSG_STATE` を送って盤面を書き換えるのを防ぐため、送信元が `GetAuthority()` の戻り値と一致しない状態メッセージは破棄します。`MSG_MOVE` の記号（X または O）は、クライアントからの申告ではなく、送信元の Player に割り当てた記号を使います。

`MSG_STATE` は毎フレーム送るのではなく、有効な手を反映するたびに 1 回送ります。2 人が通常のペースで対戦するなら、送信は 1 分あたり数件です。途中参加したプレイヤーにも現在の盤面がすぐに届くように、更新権限を持つプレイヤーは `OnPlayerJoined` でも状態を配信します。

イベントの処理中は退出したプレイヤーがまだ一覧に残っていることがあるため、`OnPlayerLeft` はそのプレイヤーを `IsAuthority(player)` に渡し、選出の対象から外します。退出したのが更新権限を持つプレイヤーだった場合は、次にネットワーク ID が小さいプレイヤーが更新権限を引き継ぎ、盤面をすぐに再配信します。手の送信には `SendType.Reliable` を使います。`SendType.Unreliable` でメッセージが失われると、プレイヤーが手を打っても盤面に反映されず、対戦の進行を妨げるためです。

手がほぼ同時に送られても、タイムスタンプによる並べ替えは行わず、更新権限を持つプレイヤー側の処理順を採用します。遅れて届いた手は、受信時点の盤面に照らして検証します。`Player.GetAllPlayers()` が返す一覧の並び順はクライアントごとに異なるため、一覧の位置を役割の割り当てに使いません。`BindPlayers()` はネットワーク ID 順にプレイヤーを並べ替え、`OnPlayerJoined` と `OnPlayerLeft` が発生するたびに呼び出されます。

盤面を保持する配列に `[WasmSerialized]` を付けておくと、Inspector で設定したテスト用の盤面を実行時に使えます。

## バリデーター [#validator]

[バリデーター](../../validator.mdx) では、コンテキストに **World** を選び、`TurnBasedGame.cs` を貼り付けます。このサンプルで定義しているゲームイベントは `OnPlayerJoined` と `OnPlayerLeft` です。

## 拡張例 [#extending-it]

| 拡張 | 実装案 |
| --- | --- |
| ３人以上で遊ぶ | `Queue<Player>` でロビーに待ち行列を作り、X または O の枠が空くたびに観戦者を順番に対戦へ入れます。 |
| 再戦 | 勝者が決まったら「もう一度遊ぶ」ボタンを表示し、押すと `MSG_RESET` を送るようにします。 |
| 観戦 | 対戦に参加していないプレイヤーは盤面を閲覧するだけです。`MyMarker` は０を返し、マスをクリックしても何も起きません。 |
| 切断への対応 | 対戦中に X が退出したら、待ち行列の次のプレイヤーを X に割り当て、状態を配信します。 |
| 手番の制限時間 | 更新権限を持つプレイヤーが手番ごとに３０秒を計り、時間内に手を打たなかったプレイヤーを負けにします。 |

## ソースコード全文 [#full-source]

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

## 関連ページ [#related]

ネットワーク ID が最も小さいプレイヤーに更新権限を割り当てる仕組みは [ネットワーク通信](../../networking.md) で説明しています。`OnPlayerJoined` と `OnPlayerLeft` の詳細は [ネットワーク通信のイベント](../../events.md#networking-events) で確認できます。値を 1 つだけ同期する、より単純な実装例は [サンプル 06：ネットワーク同期カウンター](../06-networked-counter.md) にあります。
