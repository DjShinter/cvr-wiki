---
title: ネットワーク通信
description: CVR の WASM スクリプトから他のプレイヤーにバイト列を送る方法と、ゲームがメッセージをまとめて送信する仕組み、送信量の上限、破棄の条件を説明します。
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

`Networking.SendMessage` を使うと、他のクライアントに読み込まれた同じスクリプトのコピーと通信できます。送信元以外の全プレイヤー、またはネットワーク ID の一覧で指定したプレイヤー宛てにバイト列のペイロードをキューに追加すると、CVR はネットワークティックごとに一度、各 VM のキューを処理して mod 用のネットワークメッセージにまとめます。VM ごとに継続送信は 8 KB/s、バースト送信は 32 KB、キューの容量は 256 KB に制限され、1 メッセージに含められるペイロードは最大 8113 バイトです。

ワールド用とプロップ用の両方のリンカーにこの API があるため、ワールド、プロップ、アバターのいずれからも呼び出せます。ただし、現在のゲームビルドでは、アバターを使用しているプレイヤーのクライアントでアバタースクリプトからメッセージを送っても、他のクライアントにある同じアバターのコピーには届きません。詳しくは[バッチ処理とキューの送信](#batching-and-flushing)で説明します。

## ゲスト API [#guest-api]

ゲストからメッセージを送受信するには `WasmScripting.Networking` を使います。`WasmScripting.Networking` の公開メンバーは次のとおりです。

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

通常は [BufferWriter と BufferReader](api/buffer-reader-writer.md) を組み合わせ、送信側でペイロードをバイト列にまとめ、受信側で読み取ります。

## ホストのインポート [#host-imports]

次のインポートはすべて `CVR` モジュールに属し、`NetworkingBindings` が提供します。いずれの関数でも `CheckAccess` は実行されません。

| インポート | シグネチャ | 補足 |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` は `short` 型のネットワーク ID の配列です。長さが 0 なら全員に配信します。 |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | [送信サイズの上限](#size-budget)を参照してください。 |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | 現在のビルドではプレースホルダーで、生のハンドル `0` を返します。ゲストには実在するプレイヤーを指さない `Player` ラッパーが渡されます。代わりの方法は[更新権限の決め方](#authority-patterns)を参照してください。 |
| `Networking_get_Ping_1` | `() -> i32` | ゲームサーバーとの接続で計測した ping の値です。単位はミリ秒です。 |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | 現在のビルドでは 0 を返します。 |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | 現在の UNIX 時刻（ミリ秒）から開始時刻を引いた値です。現在のビルドではそのまま現在時刻になります。 |

`loopback` フラグを処理するのはゲストモジュールで、ホストにはこの値が渡りません。

## 配信モード [#delivery-modes]

送信時の配信モードは、列挙型 `SendType` の値で指定します。

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

ホストが扱う配信モードは信頼性ありと信頼性なしの 2 種類で、`Reliable` を指定した場合だけ信頼性ありで送信し、残りの 2 つはどちらも信頼性なしで送信します。周回の完了やボタンの押下など、個々のイベントを伝える場合は `Reliable` を使い、最新値だけが必要な状態を頻繁に送る場合は `Unreliable` を使います。信頼性なしで送るデータの順序が重要なら、送信側でシーケンス番号を付けます。

## メッセージの送信 [#sending]

`WasmNetworkManager.SendMessage` がメッセージを通知なしで破棄する条件は 4 つあります。クライアントがその時点で送信できない（`TempNetworkManager.CanSendMessage()` が false）、ペイロードに 15 バイトのヘッダーを加えると 8128 バイトを超える、メッセージを追加すると VM のキューが 262144 バイトを超える、指定した宛先リストに送信元クライアントが認識しているリモートプレイヤーの ID が一つもない、のいずれかです。

送信元クライアントの ID は宛先リストから除かれます。宛先が 28 人を超える場合は複数のグループに分け、グループごとに同じメッセージをキューに追加します。

## バッチ処理とキューの送信 [#batching-and-flushing]

`FlushMessages` は Unity のプレイヤーループの `Initialization` フェーズで実行されます。各 VM のキューを処理する順序は次のとおりです。

1. 経過時間に応じて、送信済みバイト数のカウンターを毎秒 8192 バイトの割合で減らします。
2. 前回のキュー送信時刻から `1 / MetaPort.SystemTickRate` 秒後にあたる、次の送信時刻まで待ちます。
3. クライアントが送信できない状態なら、キューの内容をすべて破棄します。
4. キューで隣り合うメッセージのうち、信頼性の設定と宛先が同じものを、最大 8128 バイトのバッチにまとめます。この上限には、バッチヘッダーの 11 バイトと、メッセージごとに加わる 4 バイトも含まれます。
5. バッチの送信分を加えるとカウンターが 32768 バイトを超える場合は、そのバッチを保留して今回のネットワークティックの処理を終えます。

バッチには送信元 VM の `NetworkId` が含まれ、他のクライアントでは同じ ID を持つ VM だけが受け取ります。この ID には、`ABI_RC.Systems.WasmScripting.WasmScriptingBridge`（`Assembly-CSharp.dll`）がコンテンツのルートオブジェクト名から求めたハッシュを使います。ワールドとプロップでは、どのクライアントでもルート名が同じなので、対応するコピーの ID が一致します。

現在のゲームビルドでは、同じアバターでも、使用しているプレイヤーのクライアントと、それを表示する側のクライアントとで ID が異なります。アバターのルートは親にあたるプレイヤーオブジェクトで、他のクライアントではその名前にアバターを使用しているプレイヤーのユーザー ID が使われます。アバターを使用しているプレイヤーのクライアントでは、オブジェクト名が `_PLAYERLOCAL` で、アバターが読み込まれるまでにタグも `Player` から `LocalPlayer` に変わるため、ユーザー ID を使う分岐は実行されません。

この違いにより、アバターを使用しているプレイヤーのクライアントで、アバタースクリプトからメッセージを送ると、他のクライアントではメッセージが破棄されます。受信側のローカルプレイヤーが使用するアバターにスクリプトがある場合は、そちらに届くこともあります。逆方向でも、アバターを使用しているプレイヤーのクライアントにあるコピーにはメッセージが届きません。同じアバターを表示する側のクライアント間ではコピーの ID が一致するため、相互に通信できます。アバターの機能にネットワーク通信が必要な場合は、[アバター用アクセサリーの切り替え](/wasm/examples/avatar/accessory-toggle/)のサンプルのように、通信が必要な処理をアバターに取り付けたプロップで実装します。

## メッセージの受信 [#receiving]

受信側のクライアントでは、ゲームが `NetworkId` で宛先の VM を特定し、送信元のプレイヤーに対応する `Player` を取得します。続いてメッセージごとに、ゲストがエクスポートした `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` を一度呼び出します。この関数がゲスト内で `Networking.OnReceiveMessage` を発火させます。

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

送信元のプレイヤーを受信側のクライアントがまだ認識していなければ、そのメッセージは無視されます。

## 送信サイズの上限 [#size-budget]

送信レートやキューの容量は、`WasmNetworkManager` の次の定数で決まります。

| 定数 | 値 | 意味 |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | VM ごとの継続送信レート |
| `MaxBytesSendSpike` | 32768 | 送信済みバイト数のカウンターに対するバースト上限 |
| `MaxBytesQueued` | 262144 | VM ごとのキューの上限 |
| `MaxBatchBytes` | 8128 | バッチサイズの上限。1 メッセージのペイロードは 8113 バイトまでです。 |

`WillMessageBeDropped(size)` は、メッセージを追加するとキューの上限を超える場合や、`size + 15 > 8128` の場合に true を返します。この判定では送信済みバイト数のカウンターを参照しないため、バースト上限にどの程度近づいているかは `NetworkCloggedPercentage()` で確認し、値が高い間は送信を控えます。戻り値を 1 以下に制限する処理はないため、1 を超えることもあります。

頻繁に送るメッセージはペイロードを小さくし、信頼性なしで送信します。約 8 KB を超えるデータはタグを付けた断片に分けて送り、受信側で元のデータに組み立てます。`NetworkCloggedPercentage()` の値が上がり続けている間は、必須でない更新の送信を省きます。

## 宛先の指定 [#addressing]

宛先は `short` 型のネットワーク ID で指定します。`Player.GetNetworkId()` で各プレイヤーの ID を取得でき、プレイヤーの一覧は `Player.GetAllPlayers()` または `Player.GetRemotePlayers()` で取得できます。ID のリストが空か null なら、同じインスタンスにいる送信元以外の全プレイヤーに配信されます。送信元のクライアントにもメッセージが届くのは、`loopback: true` を渡した場合に限ります。

## 更新権限の決め方 [#authority-patterns]

共有状態を扱う最も単純な方法は、1 人のプレイヤーに更新権限を割り当て、他のプレイヤーは状態の読み取りだけを行う構成です。ワールドではインスタンスのオーナーが候補になりますが、現在のゲームビルドでは `Networking.GetInstanceOwner()` はプレースホルダーです。`WasmScripting.NetworkingBindings`（`Assembly-CSharp.dll`）のホスト関数が生のハンドル `0` を返すため、ゲストが受け取る `Player` ラッパーは実際のプレイヤーを参照せず、どのクライアントでも `GetInstanceOwner() == LocalPlayer.PlayerObject` は成立しません。`OnInstanceOwnerChange` が発火するのもオーナーが交代したときだけで、交代前に誰がオーナーかをスクリプトから知る手段はありません。

代わりに、各クライアントが共通の基準で更新権限を持つプレイヤーを選べます。`Player.GetAllPlayers()` にはリモートプレイヤーとローカルプレイヤーの両方が含まれ、ネットワーク ID はサーバーが割り当てるため、どのクライアントでも同じプレイヤーに同じ ID が対応します。最小のネットワーク ID を持つプレイヤーを選ぶようにすれば、メッセージをやり取りせずに全クライアントで同じ結果が得られます。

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

ローカルで状態を書き換えるたびに `IsAuthority()` で更新権限を確認し、受信側では `sender == GetAuthority()` が成立する場合に限って受け取った状態を反映します。`OnPlayerJoined` では、更新権限を持つプレイヤーのクライアントが、参加したプレイヤーに現在の状態を送ります。`OnPlayerLeft` の時点では、退出したプレイヤーがまだ `GetAllPlayers()` の結果に含まれることがあるため、そのプレイヤーを `ignore` に渡して判定から除外します。退出したプレイヤーに更新権限があった場合は、次に ID が小さいプレイヤーがすぐに判定を通り、そのクライアントが保持している状態を再配信することで、全員が同じ状態を保てます。

`GetAllPlayers()` が返すプレイヤーの順序はクライアントごとに異なるため、チームや手番の割り当てにリスト内の位置を使ってはいけません。ネットワーク ID 順に並べ替えるか、ID 同士を比較します。この一連の処理は、[ネットワーク同期カウンター](examples/06-networked-counter.md)、[ターン制ゲーム](examples/world/turn-based.md)、[ネットワーク同期 RPG](examples/world/networked-rpg.md)の各サンプルで確認できます。

プロップでは、スポーンしたプレイヤーをオーナーとして扱えるため、この選出処理は不要です。送信側では `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` でオーナーかどうかを確認し、受信側では送信元のプレイヤーを `Prop.GetCurrentProp().GetSpawner()` の結果と照合します。

2 つ目の方法では、各クライアントがローカルプレイヤーの状態だけを書き換えます。処理は軽くなりますが、タイミングによって更新が競合するため、更新にタイムスタンプかシーケンス番号を付けます。3 つ目の方法では、個々の操作を信頼性ありで送信し、各クライアントでその操作を適用します。

いずれの方法でも、プロップやアバターのスクリプトは、そのコンテンツを読み込んだすべてのクライアントで実行されます。プロップで送信元をスポーンしたプレイヤーのクライアントに限る場合は、`WasmUtils.GetOwnerContext()` で判定します。現在のゲームビルドでは、アバタースクリプトからこの関数を呼ぶと `None` が返るため、ローカルプレイヤーがそのアバターを使用しているかどうかは、`Avatar.GetCurrentAvatar().GetWearer()` を `LocalPlayer.PlayerObject` と比較して判定します。

## プロップのネットワーク通信 [#props]

現在のゲームビルドでは、プロップとワールドの VM はネットワーク通信に同じ `WasmScripting.WasmNetworkManager` の処理と定数を使います。どのインポートでもアクセスチェックを行わないため、プロップをスポーンしたプレイヤーのクライアントでも、プロップを表示する側の各クライアントでも、読み込んだコピーから送信できます。

| 項目 | 現在のゲームビルドでの動作 |
| --- | --- |
| 送信量の上限 | VM ごとに適用されるため、読み込まれたプロップのインスタンスごとに、継続送信は毎秒 8192 バイト、バースト送信は 32768 バイト、キューは 262144 バイト、1 メッセージは 8113 バイトまでです。 |
| 受信先 | 他のクライアントにある同じプロップインスタンスです。バッチには、コンテンツのルート名をハッシュ化した VM の `NetworkId` が入ります。 |
| 途中参加したプレイヤー | 過去のメッセージは再送されません。ホストは履歴を保存しないため、あとから読み込まれたプロップが受け取るのは、読み込み後に送信されたメッセージだけです。`Start` で、スポーンしたプレイヤーに現在の状態を要求してください。 |
| プロップの移動 | ゲーム自体のプロップ同期は別の仕組みで、`WasmNetworkManager` を経由せず、ここで説明した送信量の上限も適用されません。スクリプトだけでルートを動かしたときに同期されるかは未確認です。スポーンした側でプロップの `CVRParameterStream` も動かすと同期されるという制作者の報告があるので、この挙動を前提にする前に実機で確認してください。 |
| エラーを出さずに破棄する条件 | クライアントが送信できない、メッセージが 8113 バイトを超える、キューが 262144 バイトを超える、指定したプレイヤー ID がすべて自分か未知の ID である、のいずれかの場合は、`SendMessage` がエラーを出さずに戻ります。接続が切れるとキューは空になります。 |

どのコピーからも送信できるため、更新権限が必要なメッセージは `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` が成立する場合にだけ送信し、受信側では送信元のプレイヤーを `Prop.GetCurrentProp().GetSpawner()` の結果と照合します。[サイコロのプロップ](examples/prop/dice-roller.md)のサンプルには両方の判定が含まれています。

## 実装の参照先 [#source]

| 参照元 | 内容 |
| --- | --- |
| `NetworkingBindings` | ホストのインポート |
| `WasmNetworkManager` | キュー、バッチ処理、送信量の上限、受信処理 |
| `SendType` | 配信モード |
| `WasmScripting.Networking` | ゲスト API |

## 関連ページ [#related]

[BufferReader と BufferWriter](api/buffer-reader-writer.md)ではペイロードをバイト列にまとめる方法を、[イベント](events.md)では更新権限の引き継ぎに使う `OnPlayerJoined` と `OnPlayerLeft` を説明しています。通信上限の一覧は[制限](limits.md)で確認できます。
