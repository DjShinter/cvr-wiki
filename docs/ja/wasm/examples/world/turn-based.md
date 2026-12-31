---
title: ターン制ゲーム
description: ワールドで遊べる 2 人用の三目並べです。ネットワーク ID が最も小さいプレイヤーに更新権限を持たせ、すべての手の検証と盤面の配信を任せます。
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "3803cce71134"
---

3×3 の盤面で遊ぶ三目並べです。ネットワーク ID が最も小さいプレイヤーを X、次に小さいプレイヤーを O とします。すべての手を検証する役割はネットワーク ID が最も小さいプレイヤーが担います（X がインスタンスにいる間は X が担当します）。マスをクリックしたクライアントは更新権限を持つプレイヤーに `MSG_MOVE` を送り、受信側でその手が有効かを確認し、盤面に反映して新しい状態を全員に配信します。1 人のプレイヤーに更新権限を持たせるターン制ゲームを、ひととおり実装した小規模なサンプルです。スクリプトで使う API はプロップでも使用できますが、全員で盤面を共有するため、ワールド向けに作られています。

## シーンの設定 [#scene-setup]

ワールドに Canvas を作成し、ボタンを 3×3 に並べます。それぞれのボタンの On Click () で `OnCellClicked(int)` を呼び出すように設定し、呼び出し先に `TurnBasedGame` コンポーネントを指定します。各イベントの引数には、左上の `0` から右下の `8` まで、マスに対応する固定の整数を入力します。

各マスの子オブジェクトに `TextMeshProUGUI` を配置します。ワールド内のゲームオブジェクト に `TurnBasedGame` コンポーネントを追加し、`Cell Labels` 配列にマス番号 0 から 8 の順にラベルを割り当てます。手番と勝者を表示する `statusLabel`（TMP）と、`OnResetClicked` を呼び出す Reset ボタンも追加します。ボタンから呼び出す 2 つのメソッドは、いずれも `public` で、`[ExternallyVisible]` が付いています。

## メッセージプロトコル [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

すべてのメッセージは `SendType.Reliable` で送信します。ほかのプレイヤーが手を打ったりリセットしたりしたときは、更新権限を持つプレイヤーだけに送信します（`new short[] { owner.GetNetworkId() }` を指定します。ここでの `owner` は `GetAuthority()` の戻り値です）。更新権限を持つプレイヤーからのスナップショットは、全員に配信します（`playerIds: null`）。メッセージの組み立てには `BufferWriter` を、読み取りには `BufferReader` を使います。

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

プレイヤーがマスをクリックしたとき、ローカルの盤面が変わるのはそのプレイヤーが更新権限を持つ場合に限ります。ほかのクライアントは、更新権限を持つプレイヤーから `MSG_STATE` を受信したときだけ盤面を更新します。これにより、ほかのプレイヤーの表示が 1 フレーム遅れていても、ゲームの状態に矛盾が生じません。

## 設計上の注意点 [#design-notes]

共有状態に書き込めるのは更新権限を持つプレイヤーだけです。現行のゲームビルドでは `Networking.GetInstanceOwner()` はプレースホルダーで、実際のプレイヤーを返さないため、この役割の割り当てには使えません。そこで各クライアントは `GetAuthority()` を実行し、`Player.GetAllPlayers()` の結果からネットワーク ID が最も小さいプレイヤーを選びます。ネットワーク ID はサーバーが割り当て、各クライアントで値が一致するため、全員が同じプレイヤーを選びます。盤面を変更する処理（`ApplyMove`、`ResetLocal`）は、`IsAuthority()` の判定を通った分岐、または更新権限を持つプレイヤーが受信したメッセージの処理からのみ呼び出します。`OnCellClicked` が `board[]` を直接変更できるのは、更新権限を持つプレイヤー自身がクリックした場合だけです。この処理をほかのプレイヤーから実行できないようにします。

メッセージを受信するたびに送信元を確認します。ほかのクライアントが偽の `MSG_STATE` を送って盤面を書き換えることを防ぐため、送信元が `GetAuthority()` の戻り値と一致しない状態メッセージは拒否します。`MSG_MOVE` の記号（X または O）は送信元の Player の識別情報から決め、クライアント自身が申告した値は使いません。

`MSG_STATE` は毎フレームではなく、有効な手を打つたびに 1 回配信します。2 人が普通のペースで対戦するなら、1 分あたり数件で済みます。また、途中参加したプレイヤーもすぐに現在の状態を受け取れるよう、更新権限を持つプレイヤーは `OnPlayerJoined` でも状態を配信します。プレイヤーが退出すると、`OnPlayerLeft` はそのプレイヤーを除外対象として `IsAuthority(player)` に渡します（イベントの実行中はまだ一覧に残っている場合があります）。更新権限を持つプレイヤーが退出していれば、次にネットワーク ID が小さいプレイヤーが権限を引き継ぎ、すぐに盤面を再配信します。手の送信には `SendType.Reliable` を使います。`SendType.Unreliable` でメッセージが失われると、手を打っても反映されず、プレイヤーが不満を感じるためです。

複数の手が同時に送られても、タイムスタンプで順序を決める必要はありません。更新権限を持つプレイヤーのクライアントでの処理順を基準とし、遅れて届いた手は受信時点の盤面に照らして検証します。`Player.GetAllPlayers()` が返すプレイヤーの順序はクライアントごとに異なるため、一覧内の位置で役割を割り当ててはいけません。`BindPlayers()` はネットワーク ID 順に割り当てを行い、`OnPlayerJoined` と `OnPlayerLeft` のたびに実行されます。

Unity の Inspector には `[WasmSerialized]` を付けた非公開フィールドが表示されないため、読み込むたびに盤面は空の状態から始まります。テスト用の盤面を Inspector で設定するには、`[SerializeField] private byte[] board = new byte[9];` と宣言します。

## 動作確認 [#test-it]

このゲームには 2 人のプレイヤーが必要なので、ワールドをアップロードし、ほかのプレイヤーまたは別のアカウントを使って 2 つのクライアントから同じインスタンスに参加します。Build & Test ではローカルクライアントにしかワールドが読み込まれません。

1. ステータスに「X's turn」と表示されます。X 側のクライアントでマスをクリックすると、両方のクライアントで X が表示されます。
2. 次はもう一方のクライアント（O）の手番です。手番でないときや、すでに埋まっているマスをクリックしても何も起きません。
3. 1 列そろえて勝者のメッセージが表示されることを確認し、Reset を押します。
4. ゲームの途中でもう 1 つのクライアントから参加します。そのクライアントでワールドの準備が整うと、すぐに現在の盤面が表示されます。

## バリデーター [#validator]

`TurnBasedGame.cs` を [バリデーター](../../validator.mdx) に貼り付け、コンテキストに **World** を選びます。このスクリプトではゲームイベント `OnPlayerJoined` と `OnPlayerLeft` を定義しています。

## 拡張例 [#extending-it]

| 拡張 | 実装案 |
| --- | --- |
| 3 人以上で遊ぶ | `Queue<Player>` でロビーの待ち行列を作り、X または O の枠が空くたびに観戦者を順番に対戦へ入れます。 |
| 再戦 | 勝者が決まったら「もう一度遊ぶ？」というボタンを表示し、`MSG_RESET` を送るようにします。 |
| 観戦画面 | 対戦に参加していないプレイヤーは盤面を閲覧するだけです。`MyMarker` は 0 を返し、マスをクリックしても何も起きません。 |
| 切断への対応 | 対戦中に X が退出したら、待ち行列の次のプレイヤーを対戦に入れて状態を配信します。 |
| 手番の制限時間 | 更新権限を持つプレイヤーが手番ごとに 30 秒の制限時間を設け、時間内に手を打たなかったプレイヤーを負けにします。 |

## ソースコード全文 [#full-source]

[/assets/examples/world/TurnBasedGame.cs](/assets/examples/world/TurnBasedGame.cs) からもダウンロードできます。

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

[ネットワーク通信](../../networking.md) では、ネットワーク ID が最も小さいプレイヤーに更新権限を割り当てる方式を解説しています。[プレイヤーイベント](../../events.md#player-events) の節では `OnPlayerJoined` と `OnPlayerLeft` を確認できます。値を 1 つだけ同期する、より単純なサンプルは [サンプル 06：ネットワーク同期カウンター](../06-networked-counter.md) にあります。
