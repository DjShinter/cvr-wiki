---
title: UdonSharp と CVR WASM の対応関係
description: "VRChat クリエイター向けの移植リファレンスです。UdonSharp の基底クラス、イベント、ネットワーク通信、オーナーの管理、入力に対応する CVR WASM の機能を紹介します。"
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "14198d6f7af2"
---

VRChat で UdonSharp を使ってきた経験の多くは、CVR WASM でも活かせます。UdonSharp は C# の限られた言語機能を使ったコードを VRChat の Udon バイトコードにコンパイルします。CVR WASM スクリプティングでは C# のほぼすべての機能を使って WebAssembly にコンパイルし、ゲームが呼び出しごとに実行時間の上限を設けたサンドボックス内で実行します。どちらも基底クラスを継承してスクリプトを作成し、`Player` に相当する API、プレイヤーやプロップ、ワールドのイベント、ネットワークメッセージを利用できます。

特に違いが大きいのは、状態の同期方法と利用できる言語機能です。Udon ではフィールドの同期を任せられますが、WASM では共有したい状態を明示的にメッセージで送信する必要があります。また、WASM では Udon で使えないジェネリクス、LINQ、継承、try/catch、バイナリシリアライズを利用できます。以下の対応表を参照しながら、スクリプトを処理ごとに移植できます。

比較の基準は UdonSharp (https://github.com/vrchat-community/UdonSharp) と、CCK の WASM モジュールに同梱され、CVR のスクリプトがコンパイル時に参照する `CVR` と `WasmScripting` のクラスです。

## アーキテクチャの概要 [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 基底クラス | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour`（`partial` が必須） |
| ランタイム | Udon VM（独自のスタックベース VM） | サンドボックス内の WebAssembly。呼び出しごとに実行時間の上限があります（[制限](limits.md#compute-budget)を参照） |
| 利用できる言語機能 | C# の一部。ジェネリクス、デリゲート（ほとんどの場合）、LINQ、try/catch は利用不可 | C# のほぼ全機能を事前コンパイル（ジェネリクス、LINQ、try/catch、単一スレッドでの非同期処理） |
| コンパイル結果 | `UdonSharpProgramAsset`（`.asset`）に保存された Udon アセンブリ | `Assets/WasmModule.wasm` |
| オブジェクトごとのスクリプト数 | コンポーネントごとに 1 つの `UdonSharpBehaviour` | コンテンツ（ワールド、プロップ、アバター）ごとに 1 つのスクリプトモジュールがあり、全ビヘイビアーが実行時間の上限とネットワークチャンネルを共有します |
| リフレクション | コンパイラーが生成するスタブで模倣 | 既定では無効です。`CCKWasmProjectDescriptor` の `enableReflection` を有効にすると利用できますが、モジュールの容量が増えます |
| スレッド | 単一スレッド | 単一スレッド。ワーカースレッドなし |

CVR 側の詳細は[アーキテクチャ](architecture.md)、[ランタイムのライフサイクル](runtime-lifecycle.md)、[WASM スクリプトの作成](authoring.md)で確認できます。

## 基底クラスの対応 [#base-class-mapping]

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

移植時に忘れやすいのが `partial` です。`WasmBehaviour` の派生クラスには必ず指定します。Inspector の値を復元し、イベントを配信するためのクラスの残りの部分を CCK が生成するためです（[WASM スクリプトの作成](authoring.md#create-a-behaviour)を参照）。

## 基本概念の対応 [#concepts]

| 概念 | UdonSharp | CVR WASM |
| --- | --- | --- |
| ローカルプレイヤー | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| リモートプレイヤー | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| プレイヤーの表示名 | `player.displayName` | `player.GetUsername()` |
| 永続的なユーザー ID | `player.userId`（public では非推奨。セッションをまたいで同じ値になる保証はありません） | `player.GetUserId()`。`AccessUserIdentity` ワールド権限が必要 |
| ネットワーク ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| 破棄済みオブジェクト | `VRC.SDKBase.Utilities.IsValid(...)` | `obj == null` または `obj.IsDestroyed()`。ワールドスクリプトは所属するワールドのシーン内にあるものを自由に変更できます。 |
| オーナーの判定 | `Networking.IsOwner(gameObject)` または `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | GameObject ごとのオーナーは存在しません。ワールドでは各クライアントがネットワーク ID の最も小さいプレイヤーを更新権限を持つプレイヤーとして選ぶことで、全クライアントで同じ判定ができます（[更新権限の管理方法](networking.md#authority-patterns)を参照）。現行のゲームビルドでは `Networking.GetInstanceOwner()` で実際のプレイヤーを取得できません。プロップの場合は `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`（スポーンしたプレイヤー）で判定します。 |
| オーナーの移譲 | `Networking.SetOwner(player, gameObject)` | 直接対応する API はありません。ネットワーク ID の最小値で更新権限を決める方式なら、そのプレイヤーが退出したときに `OnPlayerLeft` で自動的に引き継げます。 |
| ログ | `Debug.Log(...)` | `Debug.Log(...)`。ゲームの `Player.log` に記録されます（[コンパイルエラーとデバッグ](errors-and-debugging.md#where-the-log-is)を参照）。 |

プレイヤー API の全体は[CVR API の Player](api/cvr-bindings.md#player)、オーナーとスコープの規則は[スクリプトからアクセスできるもの](permissions.md)で確認できます。

## イベントコールバック [#event-callbacks]

| UdonSharp のイベント | CVR WASM での対応 | 補足 |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | 同じ名前 | WASM には Unity と CVR の各システムの処理後に実行される `PostUpdate`、`PostLateUpdate`、`PostFixedUpdate` もあります（[実行順序](events.md#execution-order)を参照）。 |
| `OnEnable`, `OnDisable`, `OnDestroy` | 同じ名前 | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | パラメーターの型が異なります。 |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | 末尾に `-ed` が付きます。 |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR では引数が 1 つなので、どのコライダーに入ったかは分かりません。プレイヤーのコライダーに対して Unity の `OnTriggerEnter(Collider)` は発火しません。トリガー領域ごとに別々の GameObject とスクリプトを用意します（[プレイヤーイベント](events.md#player-events)を参照）。 |
| `OnTriggerEnter(Collider)` | 同じ | Unity の物理演算イベントで、動作も同じです。 |
| `OnCollisionEnter(Collision)` | 同じ | |
| `OnPickup`, `OnDrop` (VRCPickup) | 直接対応するものはありません | CVR では `CVRPointer` / `CVRInteractable` と UnityEvent の永続呼び出しでインタラクションを接続します。 |
| `OnPreSerialization`, `OnDeserialization` | 対応するものはありません | Udon では自動同期があり、CVR では明示的に `Networking.SendMessage` / `OnReceiveMessage` を使います。 |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` は存在しますが、現行のゲームビルドでは `Networking.GetInstanceOwner()` が実際のプレイヤーを返しません。ネットワーク ID の最小値で更新権限を決め、`OnPlayerLeft` で引き継ぎます。 |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput` を使用。`Update` で `CVRInput.GetButtonDown(CVRButton.Jump)` を読み取るか、`OnInputReady` を購読します。 |
| `OnAvatarEyeHeightChanged` | 直接対応するものはありません | `LocalPlayer.PlayerObject.GetCurrentHeight()` を読み取り、前回の値との差を調べます。 |
| `OnStationEntered(VRCPlayerApi)` | 直接対応するものはありません | CVR では組み込みのステーション API に代わり、座席コンポーネントを使います。 |
| `VRCPlayerApi.IsUserInVR()` | 直接対応するものはありません。`LocalPlayer.GetPlaySpaceOffset()` の値からある程度判別できます。デスクトップモードでは常にオフセットが 0 で、VR のプレイヤーがプレイスペース内を移動すると 0 以外になります。ただし、トラッキングの中心にぴったり静止している VR のプレイヤーでも 0 になります。 |

CVR のイベントの全一覧は[イベント](events.md)で確認できます。

## ネットワーク通信 [#networking]

両者で最も違いが大きいのがネットワーク通信です。

### ネットワークでの状態共有（Udon） [#networked-state-udons-approach]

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

Udon は通信データの形式、シリアライズのタイミング、途中参加したプレイヤーへの同期まで処理します。CVR ではこれらをスクリプトで実装します。

### ネットワークでの状態共有（CVR） [#networked-state-cvrs-approach]

```csharp
// CVR WASM: explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    private int count;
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

通信プロトコルを設計し、SendType を選び、送信元のプレイヤーに更新権限があるかを確認します。CVR の開発チームは、通信量を予測でき、暗黙の通信が発生しない点を利点としていますが、その分定型的なコードは増えます。[ネットワーク同期カウンターのサンプル](examples/06-networked-counter.md)で完全な実装を、[BufferReader と BufferWriter](api/buffer-reader-writer.md)でデータのまとめ方を、[ネットワーク通信](networking.md)で通信上限とメッセージが破棄される条件を確認できます。

### オーナーの管理方式 [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 管理単位 | `GameObject` ごと | 組み込みの仕組みはなく、スクリプトでインスタンス全体の更新権限を持つプレイヤーを 1 人選びます。 |
| オーナー権限の取得 | `Networking.SetOwner(player, gameObject)` | 取得できません。ネットワーク ID が最も小さいプレイヤーが更新権限を持ちます。 |
| オーナー権限の解放 | 切断時に自動で解放 | 切断時に自動で解放され、`OnPlayerLeft` で次にネットワーク ID が小さいプレイヤーが権限を引き継ぎます。 |
| オーナーの確認 | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | `Player.GetAllPlayers()` を使った独自の補助メソッド `GetAuthority()` / `IsAuthority()` |
| 権限を引き継ぐイベント | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)` で退出するプレイヤーを判定対象から除外します。 |

CVR にもインスタンスオーナーは存在しますが、現行のゲームビルドではスクリプト API から取得できません。`Networking.GetInstanceOwner()` は仮実装で実際のプレイヤーを返さず、`OnInstanceOwnerChange` はオーナーが変わったときにしか発火しないため、どちらも更新権限の判定には使えません。[更新権限の管理方法](networking.md#authority-patterns)では、代わりにネットワーク ID の最小値を使う補助メソッドを解説しています。ネットワーク ID は全クライアントで一致しますが、`Player.GetAllPlayers()` の並び順は一致しないので、一覧内の位置に基づいて役割を割り当ててはいけません。

プロップでローカルプレイヤーがスポーンしたものかを判定するには `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` を使います。現行のクライアントではアバタースクリプトのオーナーコンテキストが `None` になります（[スクリプトからアクセスできるもの](permissions.md)を参照）。

### クライアント間のカスタムイベント [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM: wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

更新権限を持つプレイヤーだけに送信するには、補助メソッド `GetAuthority()` でプレイヤーを取得し、`playerIds` に `new short[] { owner.GetNetworkId() }` を渡します。

## 入力 [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)`（U# では動作しますが、VRC による制限があります） | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` の結果と `WasButtonDown` を比較して押下を検出します（現行の CCK モジュールでは `WasPressedThisFrame` がボタンを離したときにも発火します）。 |
| VRC の入力イベント（`OnInputJump`, `OnInputMoveHorizontal`, ...） | `Update` で `CVRInput.Movement`、`CVRInput.Look`、`CVRInput.InteractRight` などを読み取ります。 |
| `UdonInputEventArgs.floatValue` を介した入力の設定 | `CVRInput.SetMovement(...)` で書き込みます。ワールドスクリプトからの操作に限り反映されます。 |

[CVR Input](api/cvr-input.md)では入力値が更新されるタイミングと、書き込みが可能なスクリプトの種類を解説しています。

## ストレージ [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| ワールドの永続的なセーブ | 組み込み機能なし。外部サービスを経由して URL/VRCString を流用します。 | `WasmScripting.FileStorage`。ワールドスクリプト専用で、プレイヤーが許可したあと、プレイヤーが選んだ容量上限の範囲内で利用できます。 |
| プレイヤーごとの永続化 | 組み込み機能なし | 上記の機能に含まれます。各プレイヤーの PC にファイルを保存するため、セーブデータは最初からプレイヤーごとに分かれています。 |
| セッション中の状態 | `[UdonSynced]` フィールド | 通常のフィールドを各クライアントで個別に保持し、`Networking.SendMessage` で共有します。 |

単一のワールド内でデータを永続化できる点は、CVR のストレージの大きな利点です。[ファイルストレージ](file-storage.md)と[放置ゲーム](examples/world/idle.md)、[RPG](examples/world/rpg.md)のサンプルを参照してください。

## HTTP と外部入出力 [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Web リクエスト | `VRCImageDownloader` / `VRCStringDownloader`。機能や接続先ドメインに制限があります。 | 現行のゲームビルドにはスクリプト用の HTTP API がありません。ワールド権限の `HttpApiAllowed` と `HttpAllowedDomains` は存在しますが、設定値が保存されるだけです。[ワールド権限](world-permissions.md)を参照してください。 |
| URL からのテクスチャの読み込み | `VRCImageDownloader.DownloadImage` | まだ利用できません。テクスチャをワールドに同梱します。 |
| ローソケット | 利用不可 | 利用不可 |

## 言語機能 [#language-features]

| 機能 | UdonSharp | CVR WASM |
| --- | --- | --- |
| ジェネリクス（`List<T>`, `Dictionary<K,V>`） | 一部対応。組み込みのもののみで、独自のジェネリクスは利用できません。 | NativeAOT により全面対応 |
| LINQ | 非対応 | 全面対応 |
| `try` / `catch` / `finally` | 制限あり、または無効 | 全面対応。ゲームのエラーや Debug ビルドでは例外の型が変わるため、`Exception` を捕捉して `e.GetBaseException()` を読み取ります（[スクリプト内の例外](errors-and-debugging.md#exceptions-in-your-script)を参照）。 |
| `async` / `await` | 非対応 | コンパイルはできますが、全処理が単一スレッドで動作するので並列処理はできません。 |
| 独自クラス（ビヘイビアー以外） | 所定の規則に従って `[System.Serializable]` を指定 | クラスまたは構造体に `[System.Serializable]` と `partial` を指定します。含まれるフィールドがすべてシリアライズ可能である必要があり、そうでなければ型全体が対象外になります（[シリアライズ](serialization.md#your-own-classes-and-structs)を参照）。クラスに `[WasmSerialized]` を付けてもビルドできますが、Unity はそのフィールドを表示も保存もしません。 |
| インターフェース | 非対応 | 対応 |
| 継承 | `UdonSharpBehaviour` の直接の派生クラスのみ（途中に抽象型を挟めません） | 途中に抽象型を含めた任意の継承階層を利用可能 |
| `struct` | 一部対応 | 読み取り専用構造体やレコード構造体も含めて全面対応 |
| デリゲート / `Action` / `Func` | 非対応 | 対応 |
| アンセーフコードとポインター | 非対応 | 利用可能。ポインターが指すのはスクリプト自身のメモリ領域です。 |
| リフレクション | `GetProgramVariable` / `SendCustomEvent` に限り模倣 | 既定では無効。`CCKWasmProjectDescriptor` の `enableReflection` で有効にできます。 |
| `Span<T>` / `ReadOnlySpan<T>` | 非対応 | 全面対応。ネットワークメッセージとファイルの内容を Span として受け取ります。 |

UdonSharp の制約にぶつかった処理でも、通常の C# で書いたコードなら WASM で動く可能性は高いです。逆のケースはあまりありません。

## 属性 [#attributes]

| UdonSharp の属性 | CVR WASM での対応 |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | 対応するものはありません。明示的にネットワーク通信を行います。 |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | 対象外 |
| `[FieldChangeCallback("PropertyName")]` | フィールドをプロパティでラップし、セッターに値の変更に伴う処理を実装します。 |
| `[RecursiveMethod]` | 不要です。WASM は通常の再帰呼び出しに対応しています。 |
| `[SerializeField]` | Unity と同じように動作します。非公開フィールドが Inspector に表示され、その値がスクリプトに渡ります。 |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | 対応していますが、プロジェクトの定義シンボルに `UNITY_EDITOR_ATTRIBUTES` を追加しない限り WASM モジュールから除去されます。[利用可能な属性](api/available-attributes.md)を参照してください。 |
| `[ExternallyVisible]` | UnityEvent の永続リスナー（Button.onClick など）や `CVRInteractable` の Method Call アクションなど、ゲームが名前で呼び出すメソッドに必須です。引数なし、または `int`、`float`、`string`、`bool`、`Object` のいずれか 1 つを引数とする公開メソッドに付けます。省略すると呼び出しても何も起きません。アニメーションイベントは、少数の組み込みイベントを除いてゲームが除去するため、スクリプトを直接呼び出せません。イベントの名前を `CustomTrigger` とし、Animator のあるオブジェクトに `CVRInteractable` を追加して、On Custom Trigger アクションで Method Call を実行するように設定します。ライフサイクルイベント（`Start`, `Update`, ...）とゲームイベント（`OnPlayerJoined`, `OnPlayerLeft`, ...）は名前で検出されるため、この属性は不要です。[UnityEvent からのスクリプトの呼び出し](unity-events-rewiring.md#externallyvisible-is-required)を参照してください。 |

## よくある移植パターン [#common-porting-patterns]

### 手動同期カウンター [#manual-sync-counter]

Udon での実装例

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

CVR での実装例（ネットワーク ID が最も小さいプレイヤー 1 人に更新権限を割り当てる方式）

```csharp
using System;
using CVR;
using TMPro;
using WasmScripting;

// World script. Any player can call Bump; the authority applies it and sends the count to everyone.
public partial class Counter : WasmBehaviour
{
    public TMP_Text display;
    private int count;
    private const byte MsgCount = 1, MsgBump = 2;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (IsAuthority()) { count++; Broadcast(); return; }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgBump);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // Catch newcomers up, and let the next authority resend when the current one leaves.
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }

    void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        if (r.Remaining < 1) return;
        r.Read(out byte tag);
        if (tag == MsgBump && r.Remaining == 0 && IsAuthority()) { count++; Broadcast(); }
        else if (tag == MsgCount && r.Remaining == 4 && sender == GetAuthority()) { r.Read(out count); Refresh(); }
    }

    void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MsgCount);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
    }

    void Refresh() { if (display != null) display.text = $"{count}"; }

    // The lowest network id authority, as on the Networking page.
    static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
            if (p != null && p != ignore && (best == null || p.GetNetworkId() < best.GetNetworkId())) best = p;
        return best;
    }

    static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore), me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }
}
```

[ネットワーク同期カウンターのサンプル](examples/06-networked-counter.md)では、更新権限を持つプレイヤーを決める方式を順に解説しています。

### プレイヤー一覧のスコアボード [#player-list-scoreboard]

Udon での実装例

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

CVR での実装例

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` はワールド、プロップ、アバターのどれでも利用できます。一覧を保持しておく場合は、定期的に取得する代わりに `OnPlayerJoined` / `OnPlayerLeft` のゲームイベントで更新します。

### ステーションと座席 [#station--chair]

Udon には組み込みのステーション（`VRCStation`）があります。CVR では CCK 独自の座席コンポーネント（`CVRSeat`）を使い、UnityEvent で `WasmBehaviour` に接続します。着席の処理は座席コンポーネントに任せ、WASM スクリプトは UnityEvent を受け取ります。

## そのままでは移植しにくい機能 [#things-that-dont-port-cleanly]

| Udon の機能 | CVR での対応 |
| --- | --- |
| Udon の同期値の補間 | `[UdonSynced(UdonSyncMode.Linear)]` と `Smooth` は同期した浮動小数点数を補間します。CVR に同等の機能はないので、ローカルの時刻と受信した状態を使って補間を実装します。 |
| VRChat のインタラクション機能（`OnInteract`、`OnPickup`、`OnPickupUseDown`） | CVR では CCK の `CVRPointer` / `CVRInteractable` コンポーネントを使い、UnityEvent の永続呼び出しで接続します。 |
| ステーション | CVR には組み込みのステーションがありません。CCK の座席コンポーネントを使います。 |
| VRChat の Quest 対応 | WASM スクリプトは全プラットフォームに同じ形で配布されます。プラットフォーム別のスクリプトはありません。 |
| URL からの読み込み | CVR にはまだスクリプト用の HTTP API がなく、対応するワールド権限フラグのみ存在します。当面はダウンロード処理を同梱コンテンツの読み込みに置き換えます。 |
| `OnPlayerHeldItemPickupDrop` | 対応するものはありません。 |

## Udon にはない CVR の機能 [#things-cvr-has-that-udon-doesnt]

| 機能 | 利点 |
| --- | --- |
| `FileStorage` | ワールドごとにセーブデータを永続化できます。 |
| 幅広い C# 言語機能 | ジェネリクス、LINQ、非同期処理、try/catch の全機能が利用できます。 |
| 細かい実行タイミングを選べるイベント | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate` は Unity と CVR の全システムの処理後に実行されます。 |
| `BufferWriter` / `BufferReader` | ネットワークメッセージをコンパクトなバイナリ形式にまとめられます。 |
| `WorldPermissions` API | 実際のユーザー ID、ファイルストレージの利用と容量上限について、ワールドごとにプレイヤーが許可できます。 |
| 書き込み可能な `CVRInput`（ワールドスクリプト専用） | ローカルプレイヤーの入力をコードで操作できます。 |
| コンテンツごとに 1 つのスクリプトモジュール | 個々のコンポーネント用のプログラムを介さず、ワールド内のビヘイビアー同士で直接状態を共有できます。 |
| ビルド時に組み込まれる Inspector の値 | リフレクションを使わず、Inspector のフィールド値をスクリプトに渡せます。 |

## 自動変換の実現性 [#is-a-translation-layer-feasible]

UdonSharp と WASM ではランタイムの仕組みが根本的に異なるため、コードをそのまま自動変換するのは現実的ではありません。WASM には Udon の GameObject ごとのオーナーに直接対応する仕組みがなく、ネットワーク ID が最も小さいプレイヤー 1 人に更新権限を割り当てるのか、スポーンしたプレイヤーに割り当てるのか、ピアツーピアで分散するのかによって実装は変わります。`[UdonSynced]` の付いたフィールドごとに、配信頻度、差分とスナップショットのどちらを送るか、途中参加したプレイヤーへの対応を設計する必要があり、変換ツールにはその意図を判断できません。Udon ではジェネリクス、LINQ、try/catch が無効なので、Udon のコードにはこうした機能が登場せず、逆方向の移植では処理が動かなくなるおそれがあります。

このページを参考に、サンプルを参照しながら手作業で移植するのが現実的です。[サンプル](/wasm/examples/)ではクリックカウンター、ターン制、ネットワークでの状態共有、ファイルストレージなど、Udon でなじみのある実装パターンを確認できます。[スクリプトバリデーター](validator.mdx)は、UdonSharp からの移植時によくある誤りを検出します。たとえばプロパティ参照（`player.displayName` を `player.GetUsername()` に置き換えていない場合）、オーナー関連の API の呼び出し、バインディングのない型の使用などです。

## 関連ページ [#related]

[アーキテクチャ](architecture.md)では WASM ランタイムの構成を、[スクリプトからアクセスできるもの](permissions.md)ではワールド、プロップ、アバターから呼び出せる API とアクセス可能な対象を解説しています。[イベント](events.md)ではシグネチャを含むイベントの全一覧を、[ネットワーク通信](networking.md)ではメッセージの送受信方法を確認できます。[サンプル](/wasm/examples/)にはゲームでよく使う処理を試せる実装があり、[公開されていない API](api/not-exposed.md)には CVR のサンドボックスで許可されていない機能がまとまっています。
