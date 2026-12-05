---
title: "06：ネットワーク同期カウンター"
description: インスタンス全員で共有するカウンターです。ネットワーク ID が最小のプレイヤーが更新権限を持ち、BufferWriter と BufferReader を使って Reliable で更新を同期します。
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

クリックカウンターの値を、同じインスタンスにいる全員で共有します。更新権限を持つプレイヤーが `count` を変更して全員に配信し、ほかのクライアントはそのプレイヤーから届く `Reliable` の更新を適用します。このサンプルでは、`Networking.SendMessage` と `Networking.OnReceiveMessage` で通信し、`BufferWriter` と `BufferReader` でデータをバイト列にまとめて読み出し、`OnPlayerLeft` で更新権限を引き継ぎます。

## シーンの設定（ワールドコンテキスト）

[02：クリックカウンター](02-click-counter.md)と同じように、Canvas、Button を１つか２つ、表示用の `TextMeshProUGUI` を配置してください。各ボタンの呼び出し先に `OnClicked` と `OnResetClicked` を指定し、`ClickCounter` の代わりに `NetworkedCounter` コンポーネントを追加してください。

## コード

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;
using CVR;

public partial class NetworkedCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    private const byte MSG_COUNT = 1;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;
        count++;
        Broadcast();
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        if (!IsAuthority()) return;
        count = 0;
        Broadcast();
        Refresh();
    }

    // The authority sends the count to everyone when someone joins, and the next
    // authority takes over (and resends) when the current one leaves.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) Broadcast();
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) Broadcast();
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

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, playerIds: null, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        r.Read(out int newCount);

        Player owner = GetAuthority();
        if (owner == null || sender == null || sender != owner) return;

        count = newCount;
        Refresh();
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Shared clicks: {count}";
    }
}
```

ソースファイルは `examples/06_NetworkedCounter.cs` です。

## 更新権限を持つプレイヤーの決め方

ネットワーク通信を使うスクリプトでは、特に２つの問題が厄介です。全員が状態を書き換えると、更新が競合してクライアント間で値が食い違ったり、後から届いた書き込みで値が上書きされたりします。更新権限のないクライアントが送った不要なメッセージを、ほかのクライアントが受け入れてしまうこともあります。

このスクリプトでは、状態を書き換えられるプレイヤーを１人に絞ります。`Networking.GetInstanceOwner()` で選べそうに見えますが、現行のゲームビルドでは実在するプレイヤーを返さないプレースホルダーなので、どのクライアントでも `LocalPlayer.PlayerObject` とは一致しません。そこで、各クライアントが独自に更新権限を持つプレイヤーを割り出します。`GetAuthority` は `Player.GetAllPlayers()` の一覧（リモートプレイヤーと自分）を調べ、ネットワーク ID が最小のプレイヤーを返します。ネットワーク ID はサーバーが割り当て、全クライアントで共通なので、メッセージを送らなくても同じプレイヤーを選べます。一覧の順序はクライアントによって異なるため、先頭のプレイヤーを使わず、ID を比較します。

コードでは、この判定を４か所で使います。

1. ローカルでの書き込みを制限します。`IsAuthority()` が偽なら `OnClicked` と `OnResetClicked` はすぐに処理を終えるため、ほかのクライアントでクリックしても値は変わりません。
2. 受信メッセージを検証します。`HandleMessage` は `sender` が `GetAuthority()` の戻り値と一致しないメッセージを破棄します。
3. 途中参加のプレイヤーに値を渡します。`OnPlayerJoined` で、更新権限を持つプレイヤーが現在のカウントを全員に配信します。途中参加のプレイヤーもその値を受け取れます。
4. 更新権限を引き継いだら再同期します。イベントの実行中は退出するプレイヤーがまだ一覧に残っていることがあるため、`OnPlayerLeft` はそのプレイヤーを `ignore` に渡して `IsAuthority(player)` を呼び出します。更新権限を引き継いだクライアントがすぐに再配信し、全員の値がそのクライアントの値にそろいます。

## BufferWriter と BufferReader によるシリアライズ

バイト列の形式は次のとおりです。

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` は共有配列プールから書き込み先の配列を借り、`using var` 宣言によってメッセージ送信後に配列を返却します。`Networking.SendMessage(BufferWriter, ...)` が送信するのは、書き込み済みのバイト列（`writer.Span`）だけです。受信側の `BufferReader` は `ref struct` で、ホストから渡された `Span<byte>` をコピーせずに直接読み取ります。バイト列の詰め方は[BufferReader と BufferWriter](../api/buffer-reader-writer.md)を参照してください。

先頭にタグの１バイトを入れると、既存の読み取り処理を壊さずにプロトコルを拡張できます。たとえば、後から `MSG_RESET = 2` や `MSG_SNAPSHOT = 3` を定義できます。ハンドラーは未知のタグを無視します。

## SendType の選び方

ボタンのクリックは１回ずつ処理するイベントなので、`SendType.Reliable` を使い、すべてのクライアントがすべての更新を順番どおりに受け取れるようにします。毎フレームの位置情報など、連続したデータには `SendType.Unreliable` または `SendType.UnreliableSequenced` を使ってください。

## 権限モデル

`Networking.SendMessage`、`Networking.OnReceiveMessage`、`Player.GetAllPlayers`、`Player.GetNetworkId`、`LocalPlayer.PlayerObject` はアクセスチェックを行わず、ワールドとプロップの両方にバインドされています。送信量には VM ごとに上限があります。上限の詳細や送信方式、送信先の指定方法は[ネットワーク通信](../networking.md)を参照してください。

## 応用

プレイヤーごとにカウンターを持たせるなら、１人に更新権限を持たせる必要はありません。`Player.GetNetworkId()` をキーとする `Dictionary<short, int>` に切り替え、各プレイヤーが自分の値を配信するようにしてください。

このスクリプトは新しいプレイヤーが参加するたびに全員に配信します。整数値１つなら通信量はわずかです。同期するデータが大きい場合は、更新権限を持つプレイヤーが `OnPlayerJoined(Player player)` で `MSG_COUNT` を `new short[] { player.GetNetworkId() }` 宛てにだけ送るようにしてください。この時点では参加したプレイヤーのワールドが読み込み中のこともあります。より確実に届けるなら、参加した側の `Start` から値をリクエストしてください。

クリックが短時間に集中する場合は、`Time.time` でクリック間隔を計り、連続したクリックをまとめて送信回数を減らしてください。UI を同期の完了前に更新する場合は、ほかのクライアントでもクリックを画面に先に反映し、更新権限を持つプレイヤーにリクエストを送ります。そのプレイヤーがクリックを適用し、確定した結果を全員に配信します。

`OnPlayerJoined`、`OnPlayerLeft`、`Networking.OnReceiveMessage` デリゲートについては[イベント](../events.md)を参照してください。更新権限の決め方は[ネットワーク通信](../networking.md)で詳しく説明しています。
