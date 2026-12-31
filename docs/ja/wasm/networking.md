---
title: ネットワーク通信
description: "ChilloutVR WASM の他クライアント上のスクリプトの複製間でバイト列を送る方法、配信の信頼性の有無、制限、更新権限、途中参加を解説します。"
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "253f04f45663"
---

インスタンスにいる各プレイヤーのクライアントでは、それぞれのスクリプトのコピーが実行されます。スクリプトで変更した状態が自動で共有されることはありません。`Networking.SendMessage` を使うと、ローカルのコピーからほかのプレイヤーのクライアントにある同じスクリプトへバイト列を送信でき、`Networking.OnReceiveMessage` でほかのコピーから送信された内容を受け取れます。何を送るか、どの状態を誰が管理するか、途中参加したプレイヤーに現在の状態をどう伝えるかは、スクリプトで決めます。ワールド、プロップ、アバターで共通して使え、権限も不要ですが、アバターについては[アバタースクリプト](#avatar-scripts)で説明する問題があります。

## API [#the-api]

ゲームでは `CVR.Networking` の静的メンバーとして提供され、`SendType` も `CVR` 名前空間にあります。Unity がスクリプトのコンパイルに使う CCK 版の API では、両方とも `WasmScripting` 名前空間にあります。そのため、ネットワーク通信を使うスクリプトの先頭には `using CVR;` と `using WasmScripting;` を記述し、メンバーを参照するときはどちらの名前空間も明示しないようにします。

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
public static Player GetInstanceOwner();

public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

| メンバー | 動作 |
| --- | --- |
| `SendMessage` | ほかのコピーへ送るバイト列をキューに追加します。`BufferWriter` を受け取るオーバーロードでは、そこまでに書き込んだ内容を送ります。戻り値はなく、メッセージが破棄されても例外は発生しません。 |
| `OnReceiveMessage` | メッセージが届くたびに 1 回呼び出され、送信元のプレイヤーも渡されます。 |
| `WillMessageBeDropped(size)` | 戻り値が `true` になるのは、`size` バイトのメッセージが大きすぎる場合や、現時点でキューに追加すると容量を超える場合です。 |
| `NetworkCloggedPercentage()` | バースト上限のうち、どの程度を消費しているかを 0～1 の値で返します。 |
| `Ping` | ゲームサーバーへのローカルクライアントの ping 値です。単位はミリ秒です。 |
| `GetServerStartTime()` | 現在のゲームビルドでは 0 を返します。 |
| `GetServerUptime()` | 現在のゲームビルドでは、各プレイヤーのクライアントの時計に基づく現在の Unix 時刻をミリ秒単位で返します。そのため共通の時計としては使えません。 |
| `GetInstanceOwner()` | 現在のゲームビルドではプレースホルダーで、実際のプレイヤーを参照しないオブジェクトを返します。[更新権限の決め方](#authority-patterns)を参照してください。 |

ペイロードの書き込みと読み取りには [BufferWriter と BufferReader](api/buffer-reader-writer.md) を使います。`BufferWriter.Position` は書き込んだバイト数、`Length` は内部バッファのサイズで、通常は後者のほうが大きくなります。メッセージのサイズは `Position` で確認します。

## メッセージの送受信 [#sending-and-receiving]

`Start` でイベントに登録し、`OnDestroy` で登録を解除します。すべてのメッセージの先頭に 1 バイトのタグを付け、受信側でそれ以降のデータの種類を判別できるようにします。

```csharp
const byte MsgScore = 1;

void Start()  { Networking.OnReceiveMessage += OnMessage; }
void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

void SendScore(int score)
{
    using var w = new BufferWriter(8);
    w.Write(MsgScore);
    w.Write(score);
    Networking.SendMessage(w, null, SendType.Reliable);
}

void OnMessage(Player sender, Span<byte> message)
{
    var r = new BufferReader(message);
    if (r.Remaining < 5) return;
    r.Read(out byte tag);
    if (tag != MsgScore) return;
    r.Read(out int score);
    Debug.Log("[Score] " + sender.GetUsername() + " sent " + score);
}
```

`OnReceiveMessage` はコンテンツ全体で共有する 1 つの通信チャンネルです。ワールドではイベントに登録したすべてのビヘイビアーに、そのワールドが受信したメッセージがすべて届きます。この点でも先頭のタグが役立ちます。プロップやアバターには、それぞれワールドとは別のチャンネルがあります。

`message` のスパンは、ハンドラーの実行中だけ有効です。ハンドラーから戻ると参照先のメモリが解放されるため、必要なデータはすぐに読み取るか、`message.ToArray()` でコピーを保持します。ハンドラーで例外が発生すると捕捉されてログに記録され、そのメッセージに対するほかのハンドラーの呼び出しは省略されます。受信側のクライアントがまだ認識していないプレイヤーからのメッセージは、ハンドラーに届く前に破棄されます。

## メッセージの宛先 [#who-receives-a-message]

メッセージは同じインスタンスにいるほかのクライアントの対応するコンテンツに届きます。ワールドならそのワールドのスクリプト、プロップならスポーンされたそのプロップのコピーが宛先です。同じプロップでも別々にスポーンしたものの間では、メッセージは届きません。

| `playerIds` | 受信するプレイヤー |
| --- | --- |
| `null` または空の配列 | 同じインスタンスで、そのコンテンツを読み込んでスクリプトを実行している送信元以外の全プレイヤー。 |
| `Player.GetNetworkId()` で取得したネットワーク ID | 指定したプレイヤーのみ。まず送信元の ID とインスタンスにいないプレイヤーの ID が除外され、1 件も残らなければメッセージは破棄されます。ID が 28 件を超える場合は複数に分けて同じメッセージを送り、それぞれが通信上限に計上されます。 |

コンテンツフィルターの Scripts によってアバターやプロップのスクリプトが除去されたクライアントには配信先のコピーがないため、メッセージは届きません（[コードを実行するクライアント](runtime-lifecycle.md#who-runs-your-code)を参照）。スクリプトがなくても、プロップやアバターの見た目と動作に大きな支障が出ないように作ります。

送信元のコピーは、`loopback: true` を渡した場合に限ってメッセージを受け取ります。ループバックでは、`SendMessage` の呼び出し中に `LocalPlayer.PlayerObject` を送信元としてハンドラーが即座に呼び出されます。ほかのプレイヤー宛てのメッセージが破棄された場合でも実行されます。

## 信頼性ありと信頼性なしの送信 [#reliable-or-unreliable]

| `SendType` | 現在のゲームビルドでの配信モード |
| --- | --- |
| `Reliable` | ゲームの信頼性ありの配信です。ボタンの押下、ラウンドの結果、途中参加したプレイヤーへの状態の送信など、確実に届く必要があるイベントや状態に使います。 |
| `Unreliable` | 信頼性なしの配信で、メッセージが失われることがあります。1 秒に数回送る位置情報のように、新しい値が古い値を置き換える頻繁な更新に使います。 |
| `UnreliableSequenced` | `Unreliable` とまったく同じ方法で送信され、順序を保証する処理はありません。 |

信頼性なしで送るデータの順序が重要な場合は、メッセージごとにカウンターを付け、すでに受け取った値より古いものは無視します。

## サイズと送信速度の制限 [#size-and-rate-limits]

通信上限は、ワールド、スポーンされた各プロップ、各アバターなど、読み込まれたコンテンツのコピーごとに適用されます。

| 制限 | 値 | 上限を超えた場合 |
| --- | --- | --- |
| メッセージのサイズ | ペイロード 8113 バイト | `SendMessage` の呼び出し時にメッセージが破棄され、エラーもログも出ません。 |
| 継続送信速度 | 毎秒 8 KB | 送信できるようになるまでメッセージはキューで待機します。 |
| バースト上限 | 32 KB | 同様に、送信可能な容量が回復するまで送信が一時停止します。 |
| キュー | 256 KB | `SendMessage` の呼び出し時に新しいメッセージが通知なしで破棄されます。 |

待機中のメッセージは順序を保つため、頻繁に送る更新がたまると、そのあとにキューに追加した信頼性ありのイベントの配信も遅れます。`WillMessageBeDropped(size)` で事前に確認できるのは表の最初と最後の行の制限で、バースト上限は対象外です。バースト上限については `NetworkCloggedPercentage()` を確認し、値が高い間は必須でない更新を省きます。接続が切れたときやコンテンツがアンロードされたときも、キューは空になります。

頻繁に送るメッセージは小さくして信頼性なしで送り、状態は毎フレームではなく変化したときに送ります。約 8 KB を超えるデータは番号付きの断片に分け、受信側で元のデータに組み立てます。

## バッチ処理とキューの送信 [#batching-and-flushing]

`SendMessage` はメッセージをキューに追加するだけです。ゲームはネットワークティックごとに 1 回（インスタンスが別の頻度で動作していない限り、毎秒 40 回）、キューにたまったメッセージを送信します。その際、配信モードと宛先が同じ連続したメッセージを、最大約 8 KB のバッチにまとめます。メッセージごとに 4 バイト、バッチごとに 11 バイトの追加データがあり、通信上限に計上されます。

各バッチはほかのクライアントにある同じコンテンツ宛てに送られ、コンテンツのルートオブジェクト名で照合されます。ワールドとプロップはどのクライアントでもルート名が同じなので、対応するコピーを特定できます。

### アバタースクリプト [#avatar-scripts]

現在のゲームビルドでは、この照合方法でアバターのコピー同士を特定できません。アバターは使用しているプレイヤーのプレイヤーオブジェクトの子にあり、ほかのクライアントではそのオブジェクト名がアバターを使用しているプレイヤーのユーザー ID になります。しかし、アバターを使用しているプレイヤー自身のクライアントでは `_PLAYERLOCAL` という名前になるため、そのコピーの宛先情報はほかのコピーと一致しません。アバターを使用しているプレイヤーのクライアントから送信しても、ほかのコピーには届かず、そのプレイヤーのクライアントにあるコピー宛てのメッセージも届きません。同じアバターを表示する 2 人のプレイヤーのクライアント間では宛先情報が一致し、互いに通信できます。

どのクライアントでもローカルのプレイヤーオブジェクトは同じ名前なので、アバターを使用しているプレイヤーのコピーから送ったメッセージには別の受信先があります。ほかのクライアントでは、そのクライアントのローカルプレイヤーが使用しているアバターにスクリプトがあれば、別のアバターであってもそちらに届きます。そのため、`OnReceiveMessage` に登録したアバタースクリプトには、ほかのプレイヤーが使用するアバターからのメッセージが届くことがあります。すべてのメッセージの先頭にそのアバター専用のタグを付け、長さを確認し、認識できないメッセージは無視します。アバターの処理にネットワーク通信が必要なら、[アクセサリーの切り替え](/wasm/examples/avatar/accessory-toggle/)のサンプルのように、アバターがスポーンするプロップで実装します。

## 更新権限の決め方 [#authority-patterns]

共有状態は、1 人のプレイヤーに更新権限を任せ、ほかのプレイヤーは読み取りだけを行う構成が最も簡単です。ワールドではインスタンスのオーナーが自然な候補ですが、現在のゲームビルドでは `Networking.GetInstanceOwner()` が実際のプレイヤーを参照しないオブジェクトを返すため、どのクライアントでも `GetInstanceOwner() == LocalPlayer.PlayerObject` は成立しません。`OnInstanceOwnerChange` もオーナーが交代したときにしか発火せず、交代前のオーナーをスクリプトから知る手段がないため使えません。

代わりに、各クライアントが同じ基準で更新権限を持つプレイヤーを選ぶ方法が使えます。`Player.GetAllPlayers()` にはリモートプレイヤーとローカルプレイヤーがすべて含まれ、ネットワーク ID はサーバーが割り当てるので、どのクライアントでも共通です。最小のネットワーク ID を持つプレイヤーを選べば、メッセージを送り合わなくても、すべてのクライアントで同じ結果になります。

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

public void OnPlayerJoined(Player player) { if (IsAuthority()) SendState(new short[] { player.GetNetworkId() }); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) SendState(null); }
```

状態を書き換えるたびに `IsAuthority()` で更新権限を確認し、受信側では `sender == GetAuthority()` が成立する場合だけ状態を反映します。`OnPlayerLeft` の時点では退出するプレイヤーがまだ一覧に含まれることがあるので、そのプレイヤーを `ignore` に渡します。退出したプレイヤーに更新権限があった場合は、次に小さい ID を持つプレイヤーが即座に判定を通り、保持している状態を送信することで全員が同じ状態を保てます。`GetAllPlayers()` が返す一覧の順序はクライアントごとに異なるため、チームや手番などの役割を一覧内の位置で割り当ててはいけません。ネットワーク ID で並べ替えるか、ID 同士を比較します。

| コンテンツ | 更新権限を持つプレイヤー | 確認方法 |
| --- | --- | --- |
| ワールド | 最小のネットワーク ID を持つプレイヤー | 上記の補助メソッドを使用します。 |
| プロップ | スポーンしたプレイヤー | スポーンした側のクライアントでは `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` で判定し、受信時には `sender` と `Prop.GetCurrentProp().GetSpawner()` を比較します。 |
| アバター | アバターを使用しているプレイヤー（前述のアバターの問題に注意） | 現在のゲームビルドではアバターで `WasmUtils.GetOwnerContext()` を呼び出すと `None` が返るため、`Avatar.GetCurrentAvatar().GetWearer()` と `LocalPlayer.PlayerObject` を比較します。 |

状態の種類によっては、ほかの 2 つの構成も適しています。各プレイヤーが自分の項目（スコアや座席）だけを書き換える場合は、更新権限を 1 人に任せる必要はありません。各プレイヤーが自分の値を送信し、受信側はその項目の持ち主から受け取った値だけを反映します。プレイヤーが個々の操作（「1 点加算する」など）を送る場合は、更新権限を持つプレイヤーへ信頼性ありで送信し、受信した順に操作を適用して結果を送り返すようにします。ページ末尾のサンプルではこの方式を使っています。

## 途中参加したプレイヤーへの対応 [#late-joiners]

過去のメッセージは再送されません。途中参加したクライアントや、あとから読み込まれたプロップのコピーには、読み込みが完了したあとに送信されたメッセージだけが届きます。クライアントがまだ読み込んでいないコンテンツ宛てのメッセージは破棄されます。そのため、途中参加したプレイヤーには誰かが現在の状態を送る必要があります。

ワールドでは、上記の補助メソッドの例のように、更新権限を持つプレイヤーが `OnPlayerJoined` で状態を送信します。このイベントはプレイヤーが参加すると、その時点ですでにインスタンスにいるすべてのクライアントで実行されます。途中参加したクライアントにあるプロップのコピーは、多くの場合、参加から少し遅れて読み込まれるため、このタイミングには間に合いません。そこで、遅れて読み込まれたコピーから要求します。`Start` でスポーンしたプレイヤーに要求を送り、そのプレイヤーが送信元に状態を返すようにします。後述のプロップのサンプルもこの方式です。

## 受信内容の検証 [#checking-what-you-receive]

コンテンツを読み込んだインスタンス内のプレイヤーは誰でも、任意のバイト列を送信できます。そのため、受信するすべてのメッセージを検証が必要な入力として扱います。

| 確認項目 | 理由 |
| --- | --- |
| 送信元 | 共有状態は更新権限を持つプレイヤーかプロップをスポーンしたプレイヤーから受け取ったものだけを反映し、個々のプレイヤーの項目はその本人から届いたものだけを反映します。 |
| 長さとタグ | メッセージが想定より短いと、`BufferReader` が `IndexOutOfRangeException`（"Cannot read 4 byte(s) at position 1; only 0 byte(s) remain."）をスローします。読み取り前に `Remaining` を確認するか、読み取り処理を `try`/`catch (Exception)` で囲みます。 |
| すべての値 | 数値を使用する範囲内に収め、配列の範囲外のインデックスは拒否します。メッセージ内の個数を使って配列や文字列を確保する場合は、上限を設けます。 |
| メッセージで許可する操作 | その送信元に本来許可しない操作を、メッセージによって許可してはいけません。 |

## テスト [#testing]

ワールドの Build & Test はオフラインで動作します。ゲームは読み込み前に接続を切り、ローカルのテストインスタンスに移動します（インスタンス詳細には "You are currently in a local test instance." と表示されます）。ほかのプレイヤーは参加できず、送信内容もクライアントの外には出ません。ネットワーク通信はアップロードしたワールドでテストします。

同じインスタンスに 2 つのクライアントで参加し、2 つ目は別のアカウントを使います。送信元のネットワーク ID（`sender.GetNetworkId()`）とともにすべての送受信をログに記録し、ネットワーク通信を使うスクリプトで問題が起きやすい状況をテストします。状態が変わったあとでの途中参加、更新権限を持つプレイヤーの退出、2 つ目のクライアントが参加する前にスポーンしたプロップを確認します。アバタースクリプトでは、アバターを使用しているプレイヤーのクライアントにあるコピーが通信に参加できるかどうかも確認します。

## サンプル [#examples]

このワールドスクリプトは、1 つのスコアを共有します。どのプレイヤーでもボタンを押せます。更新権限を持つプレイヤーが変更を適用して新しいスコアを全員に送信し、途中参加したプレイヤーにも現在のスコアを伝えます。退出時には更新権限を引き継ぎます。

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// World script. One authority (the player with the lowest network ID) owns the score.
// Anyone can ask it to add a point; it applies the change and sends the new score to everyone.
public partial class SharedScore : WasmBehaviour
{
    const byte MsgScore = 1;      // authority -> everyone: the current score
    const byte MsgAddPoint = 2;   // anyone -> authority: please add a point

    int score;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a button.
    [ExternallyVisible]
    public void AddPoint()
    {
        if (IsAuthority())
        {
            score++;
            SendScore(null);
            return;
        }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgAddPoint);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // The authority catches newcomers up. In OnPlayerLeft the leaving player can
    // still be listed, so ignore them: if they were the authority, the next one
    // takes over and sends what it has.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) SendScore(new short[] { player.GetNetworkId() });
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) SendScore(null);
    }

    void SendScore(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgScore);
        w.Write(score);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MsgScore:
                // Only the authority may set the score, and the message must be complete.
                if (sender != GetAuthority() || r.Remaining != 4) return;
                r.Read(out int value);
                if (value >= 0) score = value;
                break;
            case MsgAddPoint:
                if (!IsAuthority() || r.Remaining != 0) return;
                score++;
                SendScore(null);
                break;
        }
    }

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
}
```

このプロップスクリプトでは、スポーンしたプレイヤーが表示する子オブジェクトを切り替えられます。状態を変更するのはスポーンしたプレイヤーのクライアントにあるコピーだけで、遅れて読み込まれたコピーはそのプレイヤーに現在の状態を要求します。

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// Prop script. The spawner decides which variant (a child object) is shown. A copy
// that loads late asks the spawner, because nothing sent before it loaded is replayed.
public partial class PropVariant : WasmBehaviour
{
    const byte MsgState = 1;    // spawner -> others: the variant index
    const byte MsgRequest = 2;  // late copy -> spawner: please send the state

    public GameObject[] variants; // children of this prop

    int index;
    bool isSpawner;

    void Start()
    {
        isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += OnMessage;
        Apply();
        if (!isSpawner) AskSpawner();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a CVRInteractable on the prop. Only the spawner's click changes it.
    [ExternallyVisible]
    public void NextVariant()
    {
        if (!isSpawner || variants == null || variants.Length == 0) return;
        index = (index + 1) % variants.Length;
        Apply();
        SendState(null);
    }

    void AskSpawner()
    {
        Player spawner = Prop.GetCurrentProp().GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgRequest);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    void SendState(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgState);
        w.Write(index);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag == MsgRequest && isSpawner && sender != null)
        {
            SendState(new short[] { sender.GetNetworkId() });
        }
        else if (tag == MsgState && !isSpawner && r.Remaining == 4)
        {
            Player spawner = Prop.GetCurrentProp().GetSpawner();
            if (spawner == null || sender != spawner) return;
            r.Read(out int value);
            if (variants != null && value >= 0 && value < variants.Length)
            {
                index = value;
                Apply();
            }
        }
    }

    void Apply()
    {
        if (variants == null) return;
        for (int i = 0; i < variants.Length; i++)
            if (variants[i] != null) variants[i].SetActive(i == index);
    }
}
```

[ネットワーク同期カウンター](examples/06-networked-counter.md)、[ターン制ゲーム](examples/world/turn-based.md)、[ネットワーク同期 RPG](examples/world/networked-rpg.md)、[サイコロのプロップ](examples/prop/dice-roller.md)のサンプルでは、同じ構成をより規模の大きいスクリプトで使っています。

## 関連ページ [#related]

[BufferWriter と BufferReader](api/buffer-reader-writer.md)ではペイロードの書き込みと読み取り、[イベント](events.md)では `OnPlayerJoined` と `OnPlayerLeft`、[プロップスクリプトの実装ガイド](prop-scripting.md)ではスポーンしたプレイヤーとプロップのほかのコピーについて確認できます。各種上限は[制限](limits.md)にまとまっています。
