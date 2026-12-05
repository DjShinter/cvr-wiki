---
title: ネットワーク通信
description: CVR の WASM スクリプトから他のプレイヤーにバイト列のメッセージを送る方法と、ゲーム側でのバッチ処理、送信量の制限、メッセージの破棄について説明します。
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

`Networking.SendMessage` を使うと、他のクライアントで動く同じスクリプトにメッセージを送れます。他の全プレイヤー、またはネットワーク ID で指定したプレイヤー宛てにバイト列のペイロードをキューに入れると、CVR はネットワークティックごとに VM のキューを処理し、mod 用のネットワークメッセージにまとめます。VM ごとの上限は、継続送信が 8 KB/s、バースト送信が 32 KB、キューが 256 KB です。1 メッセージのペイロードは 8113 バイトまでです。

この API は両方のリンカーにあるため、ワールド、プロップ、アバターのいずれからも呼び出せます。ただし、現在のゲームビルドでは、装着者側のアバターが送ったメッセージは、他のクライアントにある同じアバターには届きません（[バッチ処理とキューの送信](#batching-and-flushing)を参照）。

## ゲスト API

ゲスト側の API は `WasmScripting.Networking`（`WasmScripting.Networking`）です。

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static Player GetInstanceOwner();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
```

ペイロードの書き込みと読み取りには、通常 [BufferWriter と BufferReader](api/buffer-reader-writer.md) を使います。

## ホストのインポート

以下の関数はすべて `CVR` モジュールにあり、`NetworkingBindings` が提供します。いずれも `CheckAccess` を呼び出しません。

| インポート | シグネチャ | 補足 |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` は `short` 型のネットワーク ID の配列です。長さが 0 なら全員に配信します。 |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | [送信サイズの上限](#size-budget)を参照してください。 |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | 現在のビルドではプレースホルダーで、生のハンドル `0` を返します。ゲストには実在するプレイヤーを指さない `Player` ラッパーが渡されます。代わりの方法は[更新権限の決め方](#authority-patterns)を参照してください。 |
| `Networking_get_Ping_1` | `() -> i32` | ゲームサーバーとの接続で計測した ping の値です。単位はミリ秒です。 |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | 現在のビルドでは 0 を返します。 |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | 現在の UNIX 時刻（ミリ秒）から開始時刻を引いた値です。現在のビルドではそのまま現在時刻になります。 |

`loopback` フラグはゲストモジュール内で処理され、ホストには渡りません。

## 配信モード

配信モードは列挙型 `SendType` で指定します。

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

ホストが区別するのは、信頼性ありと信頼性なしの 2 種類です。`Reliable` は信頼性あり、残りの 2 つはどちらも信頼性なしで送信します。周回完了やボタン操作のような個々のイベントには `Reliable` を使い、最新値だけが必要な状態を頻繁に送るときには `Unreliable` を使ってください。信頼性なしで送るデータの順序を判定する必要があれば、独自のシーケンス番号を付けてください。

## 送信

`WasmNetworkManager.SendMessage` は、次の 4 つの場合にエラーを出さずにメッセージを破棄します。クライアントが現在送信できない場合（`TempNetworkManager.CanSendMessage()` が false）、ペイロードに 15 バイトのヘッダーを足すと 8128 バイトを超える場合、VM のキューが 262144 バイトを超える場合、宛先リストを指定したものの既知のリモートプレイヤーに該当する ID が 1 件もない場合です。

宛先リストからは自分のクライアントの ID が取り除かれます。リストが 28 人を超えると、宛先を分割し、宛先のグループごとに同じメッセージをキューに入れます。

## バッチ処理とキューの送信

`FlushMessages` は Unity のプレイヤーループの `Initialization` フェーズで実行され、VM ごとに次の処理を行います。

1. 送信済みバイト数のカウンターを毎秒 8192 バイトずつ減らします。
2. 前回から `1 / MetaPort.SystemTickRate` 秒後の、次の送信時刻まで待ちます。
3. クライアントが送信できなければ、キュー全体を空にします。
4. キュー内で連続し、信頼性の設定と宛先が同じメッセージを、合計 8128 バイトまで 1 つのバッチにまとめます。バッチヘッダーは 11 バイトで、メッセージごとに 4 バイトが加わります。
5. バッチを送信するとカウンターが 32768 バイトを超える場合は、バッチを保留し、そのティックの処理を終えます。

各バッチには送信元 VM の `NetworkId` が入り、他のクライアントで同じ ID を持つ VM にだけ配信されます。ID はコンテンツのルートオブジェクト名のハッシュです（`ABI_RC.Systems.WasmScripting.WasmScriptingBridge`、`Assembly-CSharp.dll`）。ワールドとプロップのルート名は全クライアントで同じなので、各クライアントで ID が一致します。

現在のゲームビルドでは、アバターの ID は装着者側と閲覧者側で一致しません。アバターのルートは、アバターの親にあたるプレイヤーオブジェクトです。他のクライアントではそのオブジェクト名が装着者のユーザー ID になります。一方、装着者自身のクライアントでは名前が `_PLAYERLOCAL` で、アバターを読み込む時点でタグも `Player` から `LocalPlayer` に変わっているため、ユーザー ID を使う分岐には入りません。そのため、装着者側の ID は他のどのクライアントにある同じアバターの ID とも異なります。装着者側のアバターが送ったメッセージは他のクライアントで破棄されるか、受信者自身のアバターにスクリプトがあればそちらに届きます。装着者側のアバターを宛先にしたメッセージも届きません。閲覧者同士では同じ ID を持つため、相互に通信できます。アバターでネットワーク通信が必要なら、[アクセサリーの切り替え](/wasm/examples/avatar/accessory-toggle/)のサンプルのように、取り付けたプロップに処理を置いてください。

## 受信

受信側でゲームは `NetworkId` から VM を特定し、送信元に対応する `Player` を取得します。その後、メッセージごとにゲストのエクスポート `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` を呼び出し、ゲスト内で `Networking.OnReceiveMessage` を発火させます。

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

受信側がまだ認識していないプレイヤーからのメッセージは無視されます。

## 送信サイズの上限

`WasmNetworkManager` の定数は次のとおりです。

| 定数 | 値 | 意味 |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | VM ごとの継続送信レート |
| `MaxBytesSendSpike` | 32768 | 送信済みバイト数のカウンターに対するバースト上限 |
| `MaxBytesQueued` | 262144 | VM ごとのキューの上限 |
| `MaxBatchBytes` | 8128 | バッチサイズの上限。1 メッセージのペイロードは 8113 バイトまでです。 |

`WillMessageBeDropped(size)` は、キューの上限を超える場合、または `size + 15 > 8128` の場合に true を返します。バースト上限の判定に使うカウンターは確認しません。送信の混み具合は `NetworkCloggedPercentage()` で確認し、高い間は送信を控えてください。戻り値は 1 に制限されていないため、1 を超えることもあります。

頻繁に送るメッセージは小さくし、信頼性なしで送ってください。約 8 KB を超えるデータはタグ付きの断片に分割し、受信側で組み立てます。`NetworkCloggedPercentage()` が上昇している間は、必須でない更新を省いてください。

## 宛先の指定

宛先には `short` 型のネットワーク ID を使います。ID は `Player.GetNetworkId()` で取得できます。プレイヤーは `Player.GetAllPlayers()` または `Player.GetRemotePlayers()` で列挙できます。ID のリストが空または null の場合は、インスタンス内の自分以外の全プレイヤーに配信されます。送信者自身が受け取るのは `loopback: true` を渡した場合だけです。

## 更新権限の決め方

最も単純な方法は、更新権限を持つプレイヤーが 1 人だけ共有状態を書き換え、他のプレイヤーは読み取るだけにすることです。ワールドではインスタンスのオーナーが候補になりますが、現在のゲームビルドの `Networking.GetInstanceOwner()` はプレースホルダーです。`WasmScripting.NetworkingBindings`（`Assembly-CSharp.dll`）のホスト関数が生のハンドル `0` を返すため、ゲストが受け取る `Player` ラッパーは実在するプレイヤーを指さず、`GetInstanceOwner() == LocalPlayer.PlayerObject` はどのクライアントでも成立しません。`OnInstanceOwnerChange` もオーナーが変わったときにしか発火せず、変更前のオーナーを知る手段はありません。

各クライアントで同じ基準を使い、更新権限を持つプレイヤーを選べます。`Player.GetAllPlayers()` はリモートプレイヤーとローカルプレイヤーを返します。ネットワーク ID はサーバーが割り当てるため、どのクライアントでも同じです。最小のネットワーク ID を持つプレイヤーを選べば、メッセージを送らずに全クライアントで同じ結果を得られます。

```csharp
static Player GetAuthority(Player ignore = null)
{
    Player best = null;
    foreach (Player p in Player.GetAllPlayers())
    {
        if (p == null || p == ignore) continue;
        if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
    }
    return best;
}

static bool IsAuthority(Player ignore = null)
{
    Player authority = GetAuthority(ignore);
    Player me = LocalPlayer.PlayerObject;
    return authority != null && me != null && authority == me;
}

public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }
```

ローカルで状態を書き換える前に必ず `IsAuthority()` を確認し、受信側は `sender == GetAuthority()` が成立するときだけ状態を受け入れてください。`OnPlayerJoined` では、更新権限を持つプレイヤーが新しく参加したプレイヤーに現在の状態を送ります。`OnPlayerLeft` の時点では、退出したプレイヤーがまだ `GetAllPlayers()` の結果に含まれることがあるので、そのプレイヤーを `ignore` に渡してください。退出したプレイヤーが更新権限を持っていた場合、次に ID が小さいプレイヤーがすぐに判定を通り、手元の状態を再配信します。これで全員が同じ状態を保てます。`GetAllPlayers()` が返す順序はクライアントごとに違います。チームや手番を割り当てるときはリストの位置を使わず、ネットワーク ID で並べ替えるか、ID 同士を比較してください。[ネットワーク同期カウンター](examples/06-networked-counter.md)、[ターン制ゲーム](examples/world/turn-based.md)、[ネットワーク同期 RPG](examples/world/networked-rpg.md)のサンプルに、この方法の実装があります。

プロップの場合は、スポーンしたプレイヤーをそのままオーナーとして扱えます。`WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` で確認し、受信側では送信元を `Prop.GetCurrentProp().GetSpawner()` と照合してください。

2 つ目の方法は、各プレイヤーが自分の状態だけを書き換えることです。処理は軽くなりますが、タイミングによって更新が競合するので、タイムスタンプかシーケンス番号を付けてください。3 つ目は、個々の操作を信頼性ありで送り、各クライアントがその操作を適用する方法です。

どの方法でも、プロップやアバターのスクリプトは、そのコンテンツを読み込んだすべてのクライアントで動きます。プロップをスポーンしたプレイヤーだけが送信するなら、`WasmUtils.GetOwnerContext()` で確認してください。現在のゲームビルドでは、アバターでこの関数を呼ぶと `None` が返るため、`Avatar.GetCurrentAvatar().GetWearer()` を `LocalPlayer.PlayerObject` と比較してください。

## プロップ

現在のゲームビルドに、プロップ専用のネットワーク通信処理はありません。プロップの VM は、ワールドの VM と同じ `WasmScripting.WasmNetworkManager` のコードと定数を使います。インポートはアクセスチェックを行わないため、スポーンしたプレイヤー側からも、閲覧者側からも送信できます。

| 項目 | 現在のゲームビルドでの動作 |
| --- | --- |
| 送信量の上限 | VM ごとに適用されるため、読み込まれたプロップのインスタンスごとに、継続送信は毎秒 8192 バイト、バースト送信は 32768 バイト、キューは 262144 バイト、1 メッセージは 8113 バイトまでです。 |
| 受信先 | 他のクライアントにある同じプロップインスタンスです。バッチには、コンテンツのルート名をハッシュ化した VM の `NetworkId` が入ります。 |
| 途中参加したプレイヤー | 過去のメッセージは再送されません。ホストは履歴を保存しないため、あとから読み込まれたプロップが受け取るのは、読み込み後に送信されたメッセージだけです。`Start` で、スポーンしたプレイヤーに現在の状態を要求してください。 |
| プロップの移動 | ゲーム自体のプロップ同期は別の仕組みで、`WasmNetworkManager` を経由せず、ここで説明した送信量の上限も適用されません。スクリプトだけでルートを動かしたときに同期されるかは未確認です。スポーンした側でプロップの `CVRParameterStream` も動かすと同期されるという制作者の報告があるので、この挙動を前提にする前に実機で確認してください。 |
| エラーを出さずに破棄する条件 | クライアントが送信できない、メッセージが 8113 バイトを超える、キューが 262144 バイトを超える、指定したプレイヤー ID がすべて自分か未知の ID である、のいずれかの場合は、`SendMessage` がエラーを出さずに戻ります。接続が切れるとキューは空になります。 |

どのクライアント側からも送信できるので、更新権限が必要なメッセージを送るときは `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` を確認してください。受信側では、送信元を `Prop.GetCurrentProp().GetSpawner()` と照合してください。[サイコロ](examples/prop/dice-roller.md)のサンプルでは両方を確認しています。

## 参照元

| 参照元 | 内容 |
| --- | --- |
| `NetworkingBindings` | ホストのインポート |
| `WasmNetworkManager` | キュー、バッチ処理、送信量の上限、受信処理 |
| `SendType` | 配信モード |
| `WasmScripting.Networking` | ゲスト API |

## 関連ページ

[BufferWriter と BufferReader](api/buffer-reader-writer.md)では、ペイロードをバイト列にまとめる方法を説明しています。[イベント](events.md)には、更新権限の引き継ぎに使う `OnPlayerJoined` と `OnPlayerLeft` が載っています。上限値は[制限](limits.md)にまとまっています。
