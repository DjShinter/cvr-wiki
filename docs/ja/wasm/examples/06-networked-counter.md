---
title: "06：ネットワーク同期カウンター"
description: "インスタンス共有カウンターです。ネットワーク ID 最小のプレイヤーが更新権限を持ち、BufferWriter でまとめた更新を Reliable で送ります。"
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "23ef4113ad82"
---

クリックカウンターの値をインスタンス内の全員で共有するサンプルです。更新権限を持つ 1 人のプレイヤーが `count` を変更して全員に送り、ほかのクライアントはそのプレイヤーから受け取った更新を反映します。`Networking.SendMessage`、`Networking.OnReceiveMessage`、`BufferWriter`、`BufferReader` の使い方と、更新権限を持つプレイヤーが退出した際の引き継ぎを扱います。ワールド向けの実装です。

## シーンの設定 [#scene-setup]

[02：クリックカウンター](02-click-counter.md)と同じように、ワールド空間の Canvas、1 つまたは 2 つの Button、表示用の `TextMeshProUGUI` を配置します。`ClickCounter` の代わりに `NetworkedCounter` コンポーネントを追加します。ラベルを `Display` にドラッグし、ボタンに `OnClicked` と `OnResetClicked` をそれぞれ設定します。

## コード [#code]

ワールド用のスクリプトです。プロップでも実行できます。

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

[/assets/examples/06_NetworkedCounter.cs](/assets/examples/06_NetworkedCounter.cs) からもダウンロードできます。

## 更新権限を持つプレイヤーの選定 [#the-authority-pattern]

ネットワーク通信を使うスクリプトでは、典型的な問題が 2 つあります。全員が状態を変更すると更新が競合し、クライアントごとに値が食い違います。また、更新権限を持たないクライアントが送った更新を、ほかのクライアントが受け入れてしまうこともあります。

このスクリプトでは状態の書き込みを 1 人に限定することで、両方の問題を防ぎます。`Networking.GetInstanceOwner()` が選定に使えそうですが、現行のゲームビルドでは実在するプレイヤーを返さないため、戻り値が `LocalPlayer.PlayerObject` と一致するクライアントはありません。そこで各クライアントで独立して更新権限を判定します。`GetAuthority` が `Player.GetAllPlayers()` の一覧（リモートプレイヤーとローカルプレイヤー）を調べ、ネットワーク ID が最小のプレイヤーを返します。ネットワーク ID はサーバーが割り当て、全クライアントで共通なので、メッセージを送らなくても同じプレイヤーを選べます。一覧の順序はクライアント間で異なるため、先頭の項目を使わずに ID を比較します。

コードの次の 4 か所でこの判定を使います。

1. ローカルでの書き込みを制限します。`IsAuthority()` が偽の場合、`OnClicked` と `OnResetClicked` は処理を中断します。更新権限を持つプレイヤー以外がクリックしても何も起きません。
2. 受信したメッセージの送信元を確認します。`HandleMessage` は `sender` が `GetAuthority()` の戻り値と一致しないメッセージを破棄します。`sender` はゲームが設定するため、クライアントが別のプレイヤーになりすますことはできません。
3. 途中参加したプレイヤーに値を送ります。プレイヤーが参加すると全クライアントで `OnPlayerJoined` が実行されます（ローカルプレイヤー自身が参加した場合も実行されます）。更新権限を持つプレイヤーが現在のカウントを送信するので、途中から参加したプレイヤーも値を受け取れます。
4. 更新権限の引き継ぎ時に再同期します。`OnPlayerLeft` の実行中は退出するプレイヤーがまだ一覧に残っている場合があるため、そのプレイヤーを除外対象の `ignore` に指定して `IsAuthority(player)` を呼び出します。新たに更新権限を得たクライアントがすぐにカウントを送信し、全員の値がそのクライアントの値にそろいます。

## メッセージの格納形式 [#packing-the-message]

メッセージは種類を示す 1 バイトのタグに続けてカウントを格納します。

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` は共有プールから借りたバイトバッファーにプリミティブ型の値を書き込みます。`using var` で宣言すると、メッセージの送信後にバッファーがプールに返ります。`Networking.SendMessage(BufferWriter, ...)` が送るのは、その時点までに書き込んだバイト列だけです。受信側の `BufferReader` は、ハンドラーに渡された `Span<byte>` から同じ順序で値を読み出します。末尾を超えて読み取ろうとすると `IndexOutOfRangeException` が発生します。バイト列の形式は[BufferReader と BufferWriter](../api/buffer-reader-writer.md)で確認できます。

先頭にタグを設けることで、既存のコードを壊さずにプロトコルを拡張できます。後から追加するメッセージには `MSG_RESET = 2`、`MSG_SNAPSHOT = 3` などを使い、ハンドラーは未対応のタグを無視します。

## 送信方式の選択 [#choosing-a-send-type]

ボタンのクリックは 1 回ずつ扱うイベントなので、`SendType.Reliable` を指定して、全クライアントにすべての更新を順番どおりに届けます。引数を省略すると `SendMessage` は `SendType.Unreliable` を使います。毎フレーム送信する位置情報など、連続したデータには `Unreliable` または `UnreliableSequenced` が適しています。

## 上限 [#limits]

ワールド内、またはスポーンされた 1 つのプロップ内の全スクリプトで、毎秒約 8 KB の送信上限を共有します。一時的には最大 32 KB まで送信でき、8113 バイトを超えるメッセージはエラーを出さずに破棄されます。`loopback: true` を指定しない限り、送信元のクライアントは自ら送信したメッセージを受け取りません。上限と宛先の指定方法は[ネットワーク通信](../networking.md)に記載されています。

## 動作するコンテンツ [#where-it-works]

`Networking` はワールドでもプロップでも利用できます。プロップでは、同じスポーン済みプロップの複製同士で通信します。現行のゲームビルドでは、アバターを使用しているプレイヤーからのメッセージはほかのプレイヤーに届きません（[アバターコンテキストのサンプル](avatar/index.md)を参照）。

## 動作確認 [#test-it]

Build & Test ではローカルクライアントにしかワールドが読み込まれません。ワールドをアップロードし、2 つのクライアント（別のプレイヤーまたは 2 つ目のアカウント）から同じインスタンスに参加します。

1. 両方のクライアントでクリックします。値を変更できるのは更新権限を持つ一方だけで、両方のラベルに同じ値が表示されます。
2. 3 人目のプレイヤーに参加してもらうか、2 つ目のクライアントで再参加します。参加したクライアントのラベルにはすぐに現在のカウントが表示されます。
3. 更新権限を持つプレイヤーが退出します。残ったクライアントがカウントを保ったまま更新権限を引き継ぎ、クリックで値を変更できるようになります。

ラベルの値が一致しない場合は、各クライアントの[ゲームログ](/logs/)で `HandleMessage` に関する例外を確認します。

## 拡張例 [#extending-it]

プレイヤー別のカウンターであれば、更新権限の選定は不要です。`Player.GetNetworkId()` をキーとする `Dictionary<short, int>` に切り替え、各プレイヤーが自分の値を送信するようにします。

このスクリプトは途中参加があるたびに全員に送信しますが、整数 1 個なら通信量はわずかです。同期する状態が大きい場合は、更新権限を持つプレイヤーが `OnPlayerJoined(Player player)` で `MSG_COUNT` を送信する宛先を `new short[] { player.GetNetworkId() }` に限定します。その時点では途中参加したクライアントがまだワールドを読み込んでいることがあるので、より確実に同期するには参加側の `Start` から値をリクエストするようにします。

クリックが連続する場合は `Time.time` で間隔を制御すると、短時間の連続クリックによるメッセージを減らせます。全員がクリックできるようにするには、ほかのクライアントから更新権限を持つプレイヤーにクリックを通知し、そのクライアントで更新を反映して結果を送信します。

`OnPlayerJoined`、`OnPlayerLeft`、`Networking.OnReceiveMessage` デリゲートの詳細は[イベント](../events.md)、更新権限を持つプレイヤーを選定する設計については[ネットワーク通信](../networking.md)で確認できます。
