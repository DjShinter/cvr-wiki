---
title: "06：ネットワーク同期カウンター"
description: インスタンス全体でカウントを共有するサンプルです。ネットワーク ID が最小のプレイヤーが更新権限を持ち、BufferWriter でまとめた更新データを Reliable で配信します。受信側では BufferReader で更新データを読み取ります。
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

クリックカウンターを拡張し、同じインスタンスにいる全員に同じ値を表示します。更新権限を持つ 1 人が `count` を書き換えて配信し、ほかのクライアントはそのプレイヤーから `Reliable` で届いた更新を反映します。通信には `Networking.SendMessage` と `Networking.OnReceiveMessage` を使います。送信側は `BufferWriter` でデータをバイト列にまとめ、受信側は `BufferReader` で読み取ります。プレイヤーが退出したときの更新権限の引き継ぎには `OnPlayerLeft` を使います。

## シーンの設定（ワールドコンテキスト） [#scene-setup-world-context]

[02：クリックカウンター](02-click-counter.md)と同様に、Canvas、1 つか 2 つの Button、カウント表示用の `TextMeshProUGUI` を配置します。カウント用のボタンには `OnClicked`、リセット用のボタンには `OnResetClicked` を設定し、`ClickCounter` の代わりに `NetworkedCounter` コンポーネントを追加します。

## コード [#code]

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

ソースコードは `examples/06_NetworkedCounter.cs` にあります。

## 更新権限を持つプレイヤーの選定 [#the-authority-pattern]

ネットワーク通信を使うスクリプトには、特に扱いの難しい問題が 2 つあります。全員が状態を書き換えると、更新が競合し、クライアント間で値が食い違ったり、書き込み順によって後の値で上書きされたりします。また、更新権限のないクライアントが不要なメッセージを配信し、それをほかのクライアントが受け入れてしまうこともあります。

どちらの問題も、状態を書き換えられるプレイヤーを 1 人に絞ることで防ぎます。更新権限を持つプレイヤーの選定には `Networking.GetInstanceOwner()` が使えそうですが、現行のゲームビルドでは実在するプレイヤーを返さないプレースホルダーのため、戻り値を `LocalPlayer.PlayerObject` と比較しても、どのクライアントでも一致しません。そこで各クライアントでは、`GetAuthority` が `Player.GetAllPlayers()` の一覧を走査し、ローカルプレイヤーとリモートプレイヤーの中からネットワーク ID が最小のプレイヤーを返します。ネットワーク ID はサーバーが割り当て、全クライアントで共通なので、メッセージを交わさなくても同じプレイヤーが選ばれます。一覧の並び順はクライアントごとに異なるため、先頭のプレイヤーをそのまま選ぶ方法では結果が一致しません。

更新権限の判定を使うのは次の 4 か所です。

1. ボタン操作による書き込みを制限します。`IsAuthority()` が偽の場合、`OnClicked` と `OnResetClicked` はその場で処理を終えます。更新権限のないクライアントでボタンを押しても、カウントは変わりません。
2. 受信時に送信元を確認します。`HandleMessage` は、`sender` が `GetAuthority()` の返すプレイヤーと一致するメッセージだけを受け入れ、それ以外は破棄します。
3. 途中参加したプレイヤーにカウントを同期します。`OnPlayerJoined` で更新権限を持つプレイヤーが現在のカウントを全員に配信するため、参加したばかりのプレイヤーにも値が届きます。
4. 更新権限の引き継ぎ時にカウントを再同期します。`OnPlayerLeft` の処理中は退出したプレイヤーがまだ一覧に残っていることがあるため、そのプレイヤーを除外対象の `ignore` に指定して `IsAuthority(player)` を呼び出します。更新権限を引き継いだクライアントがすぐにカウントを再配信し、全員の値がそのクライアントの値にそろいます。

## BufferWriter と BufferReader によるシリアライズ [#serialization-with-bufferwriter-and-bufferreader]

更新メッセージは次の形式でバイト列にまとめます。

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` は共有配列プールから書き込み用の配列を借ります。`using var` で宣言しておくと、メッセージの送信後に配列がプールに返ります。`Networking.SendMessage(BufferWriter, ...)` が送るのは、そこまでに書き込んだバイト列（`writer.Span`）だけです。受信側の `BufferReader` は `ref struct` で、ホストから渡された `Span<byte>` をコピーせずに読み取ります。バイト列の形式は[BufferReader と BufferWriter](../api/buffer-reader-writer.md)で確認できます。

タグに 1 バイトを割り当てておくと、既存の読み取り処理を変えずにメッセージの種類を増やせます。たとえば後から `MSG_RESET = 2` や `MSG_SNAPSHOT = 3` を定義しても、ハンドラーは認識できないタグを無視します。

## SendType の選択 [#sendtype-choice]

ボタンのクリックは 1 回ごとに処理するイベントなので、`SendType.Reliable` を使って、すべてのクライアントにすべての更新を順番どおりに届けます。位置を毎フレーム送るような連続データには、`SendType.Unreliable` または `SendType.UnreliableSequenced` を使います。

## 権限モデル [#permission-model]

`Networking.SendMessage`、`Networking.OnReceiveMessage`、`Player.GetAllPlayers`、`Player.GetNetworkId`、`LocalPlayer.PlayerObject` は、いずれもアクセスチェックなしでワールドとプロップから利用できるバインディングです。送信レートには VM ごとに上限があり、具体的な上限や配信モード、宛先の指定方法は[ネットワーク通信](../networking.md)にまとまっています。

## 拡張例 [#extending-it]

カウンターをプレイヤーごとに分ける場合は、更新権限を 1 人に集約する必要がありません。`Player.GetNetworkId()` をキーにした `Dictionary<short, int>` に切り替え、各プレイヤーのクライアントからそのプレイヤーのカウントを配信します。

途中参加のたびに全員へ送っても、整数 1 個なら通信量はわずかです。同期するデータが大きい場合は、更新権限を持つプレイヤーが `OnPlayerJoined(Player player)` で `MSG_COUNT` を送る宛先を `new short[] { player.GetNetworkId() }` に絞ります。その時点では参加した側でワールドを読み込んでいることもあるため、より確実に値を届けるには、参加したクライアントの `Start` から現在の値をリクエストします。

クリックが続く場合は、`Time.time` で間隔を測り、短い間隔で発生したクリックをまとめると送信回数を減らせます。確定を待たずに UI を更新するなら、更新権限のないクライアントでもクリックを画面に反映し、更新権限を持つプレイヤーにクリックを通知します。そのプレイヤーのクライアントでクリックを処理し、確定した結果を全員に配信します。

`OnPlayerJoined`、`OnPlayerLeft`、`Networking.OnReceiveMessage` デリゲートの詳細は[イベント](../events.md)、更新権限を 1 人に集約する設計については[ネットワーク通信](../networking.md)で確認できます。
