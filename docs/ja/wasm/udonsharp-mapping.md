---
title: UdonSharp と CVR WASM の対応表
description: "VRChat クリエイター向けの移植リファレンスです。UdonSharp の基底クラス、イベント、ネットワーク通信、オーナーの扱い、入力が CVR WASM スクリプティングでどう置き換わるかを説明します。"
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

VRChat で UdonSharp を使ってきたなら、その知識の多くを CVR WASM でも活かせます。UdonSharp は C# の一部を VRChat の Udon バイトコードにコンパイルします。CVR WASM スクリプティングでは、より広い範囲の C# を NativeAOT で WebAssembly にコンパイルし、Wasmtime で実行します。どちらも基底クラスを継承してスクリプトを書き、`Player` に相当する API、プレイヤー、プロップ、ワールドのイベント、ネットワークメッセージを利用できます。

大きな違いは 2 つあります。Udon はフィールドを同期しますが、WASM で状態を共有するにはメッセージを明示的に送信します。また、WASM ではジェネリクス、LINQ、継承、try/catch、バイナリシリアライズを利用できますが、Udon はこれらに対応していません。以下の表で対応を確認しながら、スクリプトを少しずつ移植できます。

比較には、UdonSharp (https://github.com/vrchat-community/UdonSharp) と、CCK の Wasm パッケージに含まれる `CVR` と `WasmScripting` のスタブクラス（`Assembly-CSharp.dll`）を使っています。

## アーキテクチャの概要

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 基底クラス | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour`（`partial` が必須） |
| ランタイム | Udon VM（独自のスタックベース VM） | Wasmtime 34（エポックによる実行中断） |
| 使える言語機能 | C# の一部。ジェネリクス、大半のデリゲート、LINQ、try/catch は使えません。 | NativeAOT による C# 全般。ジェネリクス、LINQ、try/catch、単一スレッドでの非同期処理が使えます。 |
| コンパイルの出力 | `UdonSharpProgramAsset`（`.asset`）に格納される Udon アセンブリ | `Assets/WasmModule.wasm` |
| オブジェクトあたりのスクリプト数 | コンポーネント 1 つにつき `UdonSharpBehaviour` が 1 つ | コンテンツのルート（アバター、プロップ、ワールド）ごとに VM が 1 つあり、複数のビヘイビアーで共有します。 |
| リフレクション | コンパイラーが生成するスタブで模倣します。 | 既定では無効です（`<IlcDisableReflection>true</IlcDisableReflection>`）。プロジェクトごとに有効にできます。 |
| スレッド | 単一スレッド | 単一スレッド（WASM のスレッドは無効） |

CVR 側の詳細は、[アーキテクチャ](architecture.md)、[ランタイムのライフサイクル](runtime-lifecycle.md)、[WASM スクリプトの作成](authoring.md)を参照してください。

## 基底クラスの対応

```csharp
// UdonSharp (VRChat)
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Foo : UdonSharpBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

```csharp
// CVR WASM (equivalent shape)
using UnityEngine;
using WasmScripting;

public partial class Foo : WasmBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

`partial` は忘れやすいので注意してください。ソースジェネレーターがシリアライズ処理を同じクラスの別の部分定義として生成するため、`WasmBehaviour` の派生クラスには必須です（[WASM スクリプトの作成](authoring.md#create-a-behaviour)を参照）。

## 基本概念

| 項目 | UdonSharp | CVR WASM |
| --- | --- | --- |
| ローカルプレイヤー | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| リモートプレイヤー | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` ／ `GetRemotePlayers()` |
| プレイヤーの表示名 | `player.displayName` | `player.GetUsername()` |
| 永続的なユーザー ID | `player.userId`（公開 API では非推奨で、セッションをまたぐと変わることがあります） | `player.GetUserId()`。ワールド権限の `AccessUserIdentity` が必要です。 |
| ネットワーク ID | `player.playerId`（int） | `player.GetNetworkId()`（short） |
| ワールド／シーン | `VRC.SDKBase.Utilities.IsValid(...)` | ワールドスクリプトから見たシーンのスコープは常に「Self」です。ワールドのゲッターは `CVR.World` にあります。 |
| オーナーの判定 | `Networking.IsOwner(gameObject)` または `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | GameObject 単位のオーナーはありません。ワールドでは、各クライアントが最小のネットワーク ID を持つプレイヤーを選び、同じプレイヤーに更新権限を持たせます（[更新権限の決め方](networking.md#authority-patterns)を参照）。現行のゲームビルドでは `Networking.GetInstanceOwner()` は実在するプレイヤーを返しません。プロップでは `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` で判定できます（スポーンしたプレイヤー）。 |
| オーナーの変更 | `Networking.SetOwner(player, gameObject)` | 直接対応する API はありません。最小のネットワーク ID を基準にすれば、更新権限を持つプレイヤーが退出したときに `OnPlayerLeft` で自動的に引き継げます。 |
| ログ出力 | `Debug.Log(...)` | `Debug.Log(...)`（`WasmScripting.Bindings.Manual.DebugLinks` で手動バインド） |

プレイヤー API の全体は [CVR のホスト関数の Player](api/cvr-bindings.md#player)にあります。オーナーとスコープの判定方法は[権限](permissions.md)を参照してください。

## イベントコールバック

| UdonSharp のイベント | 対応する CVR WASM の処理 | 補足 |
| --- | --- | --- |
| `Start`、`Update`、`LateUpdate`、`FixedUpdate` | 同じ名前 | WASM では `PostUpdate`、`PostLateUpdate`、`PostFixedUpdate` も使えます。Unity と CVR のシステムが処理を終えたあとに実行されます（[実行順序](events.md#execution-order)を参照）。 |
| `OnEnable`、`OnDisable`、`OnDestroy` | 同じ名前 | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | パラメーターの型が異なります。 |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | 末尾に `-ed` が付きます。 |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR では引数が 1 つなので、どのトリガーに入ったかは分かりません。トリガーごとに処理するには、Unity の `OnTriggerEnter(Collider)` を使ってください（[プレイヤーイベント](events.md#player-events)を参照）。 |
| `OnTriggerEnter(Collider)` | 同じ | Unity の物理イベントです。動作も同じです。 |
| `OnCollisionEnter(Collision)` | 同じ | |
| `OnPickup`、`OnDrop`（VRCPickup） | 直接対応するものはありません | CVR のインタラクションは `CVRPointer` や `CVRInteractable` を使い、UnityEvent の永続呼び出しで接続します。 |
| `OnPreSerialization`、`OnDeserialization` | 対応するものはありません | Udon では自動で同期します。CVR では `Networking.SendMessage` で明示的に送り、`OnReceiveMessage` で受け取ります。 |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` はありますが、現行のゲームビルドでは `Networking.GetInstanceOwner()` は実在するプレイヤーを返しません。最小のネットワーク ID を基準に更新権限を決め、`OnPlayerLeft` で引き継いでください。 |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput` を使います。`CVRInput.GetButtonDown(CVRButton.Jump)` を `Update` 内で読み取るか、`OnInputReady` を購読してください。 |
| `OnAvatarEyeHeightChanged` | 直接対応するものはありません | `LocalPlayer.PlayerObject.GetCurrentHeight()` を読み取り、前回の値との差を自分で求めてください。 |
| `OnStationEntered(VRCPlayerApi)` | 直接対応するものはありません | CVR では組み込みのステーション API の代わりに、椅子や座席のコンポーネントを使います。 |
| `VRCPlayerApi.IsUserInVR()` | 直接対応するバインディングはありません。目安として `LocalPlayer.GetPlaySpaceOffset()` が使えます。`PlayerSetup.GetPlayerPlaySpaceOffset` は `isUsingVr == false` のときに `Vector3.zero` を返すため、デスクトップでは常にゼロです。VR ではプレイスペース内で移動するとゼロ以外になりますが、トラッキングの中心にぴったり立って動いていないときもゼロになります。 |

CVR のイベント一覧は[イベント](events.md)を参照してください。

## ネットワーク通信

ネットワーク通信は、両者の違いが最も大きい部分です。

### ネットワークでの状態共有（Udon の場合）

```csharp
// UdonSharp
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced(UdonSyncMode.None)] public int count;

    public override void OnDeserialization() { UpdateUi(); }

    public void Increment()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

Udon では、バイト列の形式、シリアライズのタイミング、途中参加したプレイヤーへの同期を仕組み側が処理します。CVR では、この部分を自分で実装します。

### ネットワークでの状態共有（CVR の場合）

```csharp
// CVR WASM — explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    private const byte MSG_COUNT = 1;

    void Start()   { Networking.OnReceiveMessage += OnNet; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;              // only the authority writes
        count++;
        Broadcast();
    }

    // The authority sends the count to newcomers, and the next one takes over
    // when it leaves (the leaving player can still be listed here).
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player)   { if (IsAuthority(player)) Broadcast(); }

    // GetInstanceOwner() returns no real player in the current game build,
    // so every client picks the player with the lowest network id.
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
        Networking.SendMessage(w, null, SendType.Reliable);
    }

    private void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        Player authority = GetAuthority();
        if (authority == null || sender != authority) return;
        r.Read(out count);
    }
}
```

メッセージプロトコルを設計し、SendType を選び、送信元に更新権限があるか確認します。CVR チームは、帯域の使用量を予測でき、意図しない通信が裏で発生しないことを利点としています。その分、自分で書く定型処理は増えます。[ネットワーク同期カウンターのサンプル](examples/06-networked-counter.md)で全体の実装を確認できます。データをバイト列にまとめる方法は [BufferWriter と BufferReader](api/buffer-reader-writer.md)、送信上限やメッセージが破棄される条件は[ネットワーク通信](networking.md)を参照してください。

### オーナーの仕組み

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 管理単位 | `GameObject` ごと | 組み込みの仕組みはありません。スクリプトでインスタンス全体の更新権限を持つプレイヤーを 1 人選びます。 |
| オーナーになる | `Networking.SetOwner(player, gameObject)` | 手動では変更できません。最小のネットワーク ID を持つプレイヤーに更新権限が付きます。 |
| オーナーでなくなる条件 | 切断時に自動で解除されます。 | 切断時に自動で解除されます。`OnPlayerLeft` で、次に小さいネットワーク ID を持つプレイヤーが引き継ぎます。 |
| オーナーを調べる | `Networking.GetOwner(gameObject)` ／ `IsOwner(gameObject)` | `GetAuthority()` や `IsAuthority()` を自分で実装し、`Player.GetAllPlayers()` の結果から判定します。 |
| 引き継ぎ時のイベント | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)` で退出したプレイヤーを判定の対象外にします。 |

CVR にもインスタンスのオーナーはいますが、現行のゲームビルドではスクリプト API から取得できません。`Networking.GetInstanceOwner()` は実在するプレイヤーを返さないプレースホルダーで、`OnInstanceOwnerChange` はオーナーが変わったときにしか発火しません。このため、どちらも更新権限の判定には使えません。[更新権限の決め方](networking.md#authority-patterns)では、代わりに最小のネットワーク ID を使うヘルパーを説明しています。ネットワーク ID は全クライアントで同じですが、`Player.GetAllPlayers()` の順番はクライアントごとに異なります。リストの位置で役割を割り当てないでください。

自分がスポーンしたプロップかどうかは、`WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` で判定できます。現行のクライアントでは、アバタースクリプトのオーナーコンテキストは `None` になります（[権限](permissions.md)を参照）。

### クライアント間のカスタムイベント

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM — wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

更新権限を持つプレイヤーにだけ送るには、自分で実装した `GetAuthority()` でそのプレイヤーを取得し、`new short[] { owner.GetNetworkId() }` を `playerIds` に渡してください。

## 入力

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)`（U# では動きますが、VRC では制限があります） | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` ／ `.WasPressedThisFrame(...)` |
| VRC の入力イベント（`OnInputJump`、`OnInputMoveHorizontal` など） | `CVRInput.Movement`、`CVRInput.Look`、`CVRInput.InteractRight` などを `Update` 内で読み取ります。 |
| `UdonInputEventArgs.floatValue` で設定する入力 | `CVRInput.SetMovement(...)` で書き込みます。ワールドスクリプトから呼び出した場合にだけ反映されます。 |

[CVR の入力](api/cvr-input.md)では、メモリのダブルバッファリングの仕組みと、書き込みが許可されているスクリプトを説明しています。

## ストレージ

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| ワールドのデータを永続化する | 組み込みの機能はありません。外部サービスと URL や VRCString を組み合わせて代用します。 | `WasmScripting.FileStorage` はワールド専用です。ワールドごとに容量上限があり、ディスクには暗号化して保存されます。 |
| プレイヤーごとのデータを永続化する | 組み込みの機能はありません。 | 上と同じ仕組みを使い、セーブファイル内で `Player.GetUserId()` ごとにデータを分けます。 |
| セッション中の状態 | `[UdonSynced]` を付けたフィールド | 非公開フィールドに `[WasmSerialized]` を付け、`Networking.SendMessage` でクライアント間の状態を同期します。 |

1 つのワールド内でデータを永続化するときは、CVR の組み込みストレージが役立ちます。[ファイルストレージ](file-storage.md)と、[放置ゲーム](examples/world/idle.md)、[RPG](examples/world/rpg.md)のサンプルを参照してください。

## HTTP と外部 I/O

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Web リクエスト | `VRCImageDownloader` ／ `VRCStringDownloader`。機能と接続先ドメインに制限があります。 | このビルドには HTTP のホスト関数がありません。ワールド権限の `HttpApiAllowed` と `HttpAllowedDomains` はすでに保存されます。[ワールド権限](world-permissions.md)を参照してください。 |
| URL からテクスチャを読み込む | `VRCImageDownloader.DownloadImage` | 現時点では使えません。テクスチャをワールドに同梱してください。 |
| raw ソケット | 使えません。 | 使えません。 |

## 言語機能

| 機能 | UdonSharp | CVR WASM |
| --- | --- | --- |
| ジェネリクス（`List<T>`、`Dictionary<K,V>`） | 組み込みの型に限り対応しています。独自のジェネリック型は使えません。 | NativeAOT で全面的に対応しています。 |
| LINQ | 使えません。 | 全面対応しています。 |
| `try` ／ `catch` ／ `finally` | 制限付き、または無効です。 | 全面対応しています。例外は WASM の境界を越えてホストに伝わります。 |
| `async` ／ `await` | 使えません。 | C# の機能として使えますが、単一スレッドで動きます。継続処理は同じ呼び出しの中で実行されます。 |
| ビヘイビアー以外の独自クラス | `[System.Serializable]` を使います。固有のルールがあります。 | クラスに `[WasmSerialized]` を付けます。フィールドは通常のルールに従ってシリアライズされます。 |
| インターフェース | 使えません。 | 使えます。 |
| 継承 | `UdonSharpBehaviour` を直接継承する場合に限ります。途中に抽象型は挟めません。 | 継承階層を自由に構成できます。途中に抽象型を挟むこともできます。 |
| `struct` | 一部対応しています。 | 読み取り専用の構造体やレコード構造体を含め、全面対応しています。 |
| デリゲート／`Action` ／ `Func` | 使えません。 | 使えます。 |
| アンセーフコードとポインター | 使えません。 | WASM で制限されているため使えません。生のポインターも使えません。 |
| リフレクション | `GetProgramVariable` と `SendCustomEvent` に限り模倣します。 | 既定では無効です（`IlcDisableReflection=true`）。プロジェクトごとに有効にできます。 |
| `Span<T>` ／ `ReadOnlySpan<T>` | 使えません。 | 全面対応しています。サンドボックスのさまざまな箇所で使われています。 |

UdonSharp の制約に引っかかった処理も、多くの場合は普通の C# で書けば WASM で動きます。逆に、WASM の制約に引っかかった処理が UdonSharp でそのまま動くことはまれです。

## 属性

| UdonSharp の属性 | CVR WASM での扱い |
| --- | --- |
| `[UdonSynced]` ／ `[UdonSynced(UdonSyncMode.Linear)]` ／ `[UdonSynced(UdonSyncMode.Smooth)]` | 対応する属性はありません。ネットワークメッセージで明示的に同期してください。 |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | 該当なし |
| `[FieldChangeCallback("PropertyName")]` | フィールドをプロパティで包み、値を変更したときの処理をセッターに書いてください。 |
| `[RecursiveMethod]` | WASM は通常の再帰呼び出しに対応しているため不要です。 |
| `[SerializeField]` | Unity と同じように動作します。 |
| `[HideInInspector]`、`[Header]`、`[Tooltip]`、`[Range]`、`[Space]` | 使用できますが、プロジェクトのプリプロセッサー定義に `UNITY_EDITOR_ATTRIBUTES` を追加しないと WASM モジュールから取り除かれます。[利用できる属性](api/available-attributes.md)を参照してください。 |
| `[ExternallyVisible]` | UnityEvent の永続リスナー（Button.onClick など）、`CVRInteractable`、アニメーションイベントなど、ホストが名前で呼び出すメソッドには必須です。付け忘れると、呼び出してもエラーは出ず、処理も実行されません。ライフサイクルイベント（`Start`、`Update` など）とゲームイベント（`OnPlayerJoined`、`OnPlayerLeft` など）は列挙値の名前から検索されるので不要です。[UnityEvent の接続の書き換え](unity-events-rewiring.md#externallyvisible-is-required)を参照してください。 |

## よくある移植パターン

### 手動で同期するカウンター

Udon の場合。

```csharp
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced] public int count;
    public override void OnDeserialization() => display.text = $"{count}";
    public void Bump()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

CVR では最小のネットワーク ID を持つ 1 人に更新権限を持たせます。

```csharp
public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    public TMPro.TMP_Text display;
    private const byte MSG = 1;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (!IsAuthority()) return;   // lowest network id helper from the Networking page
        count++;
        Broadcast();
        Refresh();
    }

    void OnNet(Player sender, System.Span<byte> msg) { /* accept only from GetAuthority(), then apply */ }
    void Broadcast() { /* pack + Networking.SendMessage */ }
    void Refresh()   { display.text = $"{count}"; }
}
```

[ネットワーク同期カウンターのサンプル](examples/06-networked-counter.md)に CVR 版のコード全体があるので、見比べてください。

### プレイヤー一覧のスコアボード

Udon の場合。

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

CVR の場合。

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` はワールド、プロップ、アバターで使えます。プレイヤー一覧を保持する場合は、繰り返し取得する代わりに、`OnPlayerJoined` と `OnPlayerLeft` のゲームイベントで更新してください。

### ステーションと椅子

Udon には組み込みのステーション（`VRCStation`）があります。CVR では独自の椅子や座席のコンポーネント（CCK の `CVRSeat`）を使い、UnityEvent で `WasmBehaviour` に接続します。着席そのものはコンポーネントに任せ、WASM スクリプトでは UnityEvent を受け取るだけです。

## そのまま移植しにくい機能

| Udon の機能 | CVR での対応 |
| --- | --- |
| Udon の同期値の補間 | `[UdonSynced(UdonSyncMode.Linear)]` と `Smooth` は同期した浮動小数点数を補間します。CVR に同等の機能はないので、ローカル側の時刻と受信した状態を使って自分で補間してください。 |
| VRChat のインタラクション機能（`OnInteract`、`OnPickup`、`OnPickupUseDown`） | CCK の `CVRPointer` や `CVRInteractable` を使い、UnityEvent の永続呼び出しで接続します。 |
| ステーション | CVR に組み込みのステーションはありません。CCK の座席コンポーネントを使ってください。 |
| VRChat の Quest 対応 | WASM スクリプトは全プラットフォームに同じ形で配布されます。プラットフォーム別のスクリプトはありません。 |
| URL からの読み込み | CVR には HTTP 用のワールド権限フラグがありますが、HTTP のバインディングはまだありません。当面は、ダウンロードしていたコンテンツをワールドに同梱してください。 |
| `OnPlayerHeldItemPickupDrop` | 対応するものはありません。 |

## CVR で使えて Udon では使えない機能

| 機能 | できること |
| --- | --- |
| `FileStorage` | ワールドごとにセーブデータを永続化できます。 |
| 幅広い C# 言語機能 | ジェネリクス、LINQ、非同期処理、try/catch の全機能が使えます。 |
| 細かい実行タイミングを選べるイベント | `PostUpdate`、`PostLateUpdate`、`PostFixedUpdate` は Unity と CVR の各システムの処理後に実行されます。 |
| `BufferWriter` ／ `BufferReader` | ネットワークメッセージを小さなバイト列にまとめられます。 |
| `WorldPermissions` API | ユーザーの承認を得たうえで、ユーザーの識別情報、HTTP、ストレージの容量上限に関する権限を扱えます。 |
| `CVRInput` への書き込み（ワールドスクリプト専用） | ローカルプレイヤーの入力をコードで操作できます。 |
| コンテンツのルートごとに VM が 1 つ | コンポーネントごとに VM を持つ負荷がないため、ワールド内で数百のビヘイビアーが状態を共有して連携できます。 |
| ソースジェネレーターによるシリアライズ | Udon がリフレクションで行う同期処理を、生成したコードでより効率よく行えます。 |

## 自動変換の仕組みは現実的か

UdonSharp のコードをそのまま WASM 用に変換するのは、ランタイムの仕組みが根本から異なるため現実的ではありません。Udon の GameObject 単位のオーナーシップに直接対応する仕組みは WASM にありません。置き換え方は、最小のネットワーク ID を持つ 1 人に更新権限を持たせるか、スポーンしたプレイヤーに持たせるか、ピア間で分散させるかによって変わります。`[UdonSynced]` を付けたフィールドごとに、配信頻度、差分とスナップショットのどちらを送るか、途中参加したプレイヤーをどう扱うかを決める必要があり、変換ツールだけでその意図は判断できません。さらに Udon ではジェネリクス、LINQ、try/catch を使えないため、Udon のコードにこれらの機能は登場しません。WASM から Udon へ逆に移植すると、これらの機能を使っている処理が動かなくなるおそれがあります。

このページとサンプルを参照しながら、手作業で移植するのが現実的です。[サンプル](/wasm/examples/)では、クリックカウンター、ターン制ゲーム、ネットワークでの状態共有、ファイルストレージなど、Udon に慣れた人にもなじみのある実装を確認できます。[スクリプトバリデーター](validator.mdx)は、UdonSharp からの移植でよくある間違いを指摘します。たとえば、`player.displayName` のままプロパティを参照して `player.GetUsername()` に置き換えていない箇所や、オーナーを扱う API の呼び出し、バインディングのない型の使用を検出できます。

## 関連ページ

WASM ランタイムの構成は[アーキテクチャ](architecture.md)、リンカーの違いとオーナーやスコープのチェックは[権限](permissions.md)を参照してください。[イベント](events.md)にはシグネチャ付きのイベント一覧があり、[ネットワーク通信](networking.md)ではメッセージの送受信を説明しています。[サンプル](/wasm/examples/)には、ゲームによく使う処理をそのまま試せる実装があり、[公開されていない API](api/not-exposed.md)には、CVR 側のサンドボックスで許可されていない機能がまとまっています。
