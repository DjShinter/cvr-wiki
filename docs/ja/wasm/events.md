---
title: イベント
description: "ChilloutVR WASM の全イベントのシグネチャ、発火するタイミングと場所、発火しない Unity イベント、実行順序を解説します。"
tags: [wasm, events]
source: "WasmScripting.Enums.ScriptEvent (Assembly-CSharp.dll)"
sourceHash: "7af89165bcaf"
---

Unity が `Update` を `MonoBehaviour` 上で呼び出すのと同じように、イベントの名前とシグネチャに合ったメソッドを定義すると、スクリプトでそのイベントを受け取れます。ゲームが配信するすべてのイベントと、その発火条件や対象、コンパイルできても ChilloutVR では実行されない Unity イベントを紹介します。

## スクリプトでのイベントの受け取り方 [#how-your-script-receives-events]

以下の表にある名前とパラメーターに正確に合わせてインスタンスメソッドを定義します。`private` でも構いません。`override` を付けるとコンパイルに失敗します。名前が合っていればパラメーターの型が異なっていてもコンパイルできますが、実行時の呼び出しに失敗してログにエラーが出るため、シグネチャは正確に記述します。

複数のスクリプトで共有する基底クラスにもイベントメソッドを定義できます。その場合は `protected` にします。基底クラスの `private` メソッドは呼び出せず、ビルドが `CS0122` で失敗します。

イベントはネットワークで同期されません。各クライアントが、そのクライアント上のコンテンツのコピーに対して発火させます。どのクライアントで発火するかは以下の表に示します。特に記載がない限り、すべてのイベントはワールド、プロップ、アバタースクリプトで発火します。ただしアバタースクリプトでは、イベント内からほとんどの API を呼び出せません（[アバタースクリプト](permissions.md#avatar-scripts)を参照）。コンテンツ内のどのスクリプトにも定義されていないイベントはゲームが省略しますが、例外があります。コンテンツ内に有効なスクリプトが 1 つでもある間は、該当のメソッドが定義されているかどうかにかかわらず、ゲームは `Update`、`LateUpdate`、`FixedUpdate` と 3 つの `Post` イベントについて WASM モジュールを呼び出します。

## ライフサイクルイベント [#lifecycle-events]

| イベント | シグネチャ | 発火するタイミング |
| --- | --- | --- |
| `Awake` | `void Awake()` | オブジェクトが初めてアクティブになったときに 1 回発火します。コンテンツ内のすべてのスクリプトにはすでに Inspector の値が反映されています。 |
| `OnEnable` | `void OnEnable()` | アクティブなオブジェクト上でコンポーネントが有効になるたびに発火します。 |
| `Start` | `void Start()` | 有効なスクリプトの最初の `Update` の前に 1 回発火します。 |
| `OnDisable` | `void OnDisable()` | コンポーネントやそのオブジェクトが無効になるたびに発火します。`OnDestroy` の前にも発火します。 |
| `OnDestroy` | `void OnDestroy()` | オブジェクトが破棄されるか、コンテンツが削除されたときに発火します。 |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | ゲーム内で読み込み時に 1 回、Inspector の値が反映された直後、`Awake` の前に発火します。 |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Unity エディターでビルドする際、Inspector の値を保存する直前に発火します。ゲーム内では発火しません。 |

[スクリプトのライフサイクル](runtime-lifecycle.md)では、全体の実行順序とコンテンツの削除時の動作を説明しています。[シリアライズ](serialization.md#running-code-around-serialization)には 2 つのシリアライズ関連イベントのサンプルがあります。

## フレームイベント [#frame-events]

| イベント | シグネチャ | 発火するタイミング |
| --- | --- | --- |
| `Update` | `void Update()` | 1 フレームにつき 1 回発火します。 |
| `LateUpdate` | `void LateUpdate()` | 1 フレームにつき 1 回、アニメーションの処理後に発火します。 |
| `FixedUpdate` | `void FixedUpdate()` | 物理ステップごとに発火します。1 フレームにつき 0 回以上です。ステップの時間幅はプレイヤーのフレームレート設定やヘッドセットのリフレッシュレートによって変わるため、`Time.fixedDeltaTime` を参照します。 |
| `PostUpdate` | `void PostUpdate()` | ゲームとほかのすべてのスクリプトの `Update` が完了したあとに発火します。 |
| `PostLateUpdate` | `void PostLateUpdate()` | `LateUpdate` のあと、ゲームがそのフレームの全プレイヤーのポーズを確定した時点で発火します。最終的なボーンや視点の位置を取得するのに適しています。 |
| `PostFixedUpdate` | `void PostFixedUpdate()` | 各物理ステップのあと、すべての `FixedUpdate` が完了すると発火します。 |
| `OnInputReady` | `void OnInputReady()` | 1 フレームにつき 1 回、ゲームが入力を取得した時点で発火します。ここで `CVRInput` を読み取ります。このイベント内で設定した入力の上書きが適用されるのはワールドスクリプトからの場合に限ります（[CVR の入力](api/cvr-input.md)を参照）。 |

フレームイベントは、すべてのクライアントで、アクティブなオブジェクト上の有効なスクリプトすべてに配信されます。

## 物理演算のイベント [#physics-events]

Unity は、コライダーが付いたゲームオブジェクトか、そのコライダーが属する `Rigidbody` が付いたゲームオブジェクト上のスクリプトに、以下のイベントを配信します。Unity と同様に、無効なスクリプトにも配信されます。

| イベント | シグネチャ | 現在のゲームビルドでの発火 |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | 発火します。プレイヤーにもプロップにも属さないコライダーが対象です。 |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | 同じ条件のコライダーがトリガー内にいる間、物理ステップごとに発火します。 |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | 同じ条件のコライダーに対して発火します。 |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision collision)` | 発火します。プレイヤーにもプロップにも属さないコライダーが対象です。 |
| `OnCollisionStay` | `void OnCollisionStay(Collision collision)` | 同じ条件のコライダーに対して発火します。 |
| `OnCollisionExit` | `void OnCollisionExit(Collision collision)` | 同じ条件のコライダーに対して発火します。 |
| `OnTriggerEnter2D`、`OnTriggerStay2D`、`OnTriggerExit2D` | `void OnTriggerEnter2D(Collider2D other)`、ほかも同様 | 発火しません。 |
| `OnCollisionEnter2D`、`OnCollisionStay2D`、`OnCollisionExit2D` | `void OnCollisionEnter2D(Collision2D collision)`、ほかも同様 | 発火しません。 |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | 発火しません。 |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | 発火しません。 |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | 発火しません。 |
| `OnParticleTrigger` | `void OnParticleTrigger()` | 発火しません。 |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | 発火しません。 |

プレイヤーのコライダーやプロップ内のコライダーが接触した場合は、ゲームが以下の[プレイヤーイベント](#player-events)または[プロップイベント](#prop-events)を配信します。この接触では `OnTriggerEnter` や `OnCollisionEnter` は発火しません。

## レンダリングのイベント [#rendering-events]

| イベント | シグネチャ | 現在のゲームビルドでの発火 |
| --- | --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` | いずれかのカメラから見えるようになったとき、レンダラーが付いたオブジェクトで発火します。 |
| `OnBecameInvisible` | `void OnBecameInvisible()` | どのカメラからも見えなくなったときに発火します。 |
| `OnWillRenderObject` | `void OnWillRenderObject()` | オブジェクトを描画しようとするカメラごとに発火します。 |
| `OnRenderObject` | `void OnRenderObject()` | カメラがシーンを描画したあとに発火します。 |
| `OnPreCull`、`OnPreRender`、`OnPostRender` | `void OnPreCull()`、ほかも同様 | 発火しません。 |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` | 発火しません。 |

レンダリングのイベントはカメラごとに 1 回実行され、1 フレームで複数のカメラ（ミラーや携帯カメラ）が描画することもあるため、イベント内の処理はごく軽いものにします。

## アニメーション、音声、Transform のイベント [#animation-audio-and-transform-events]

| イベント | シグネチャ | 現在のゲームビルドでの発火 |
| --- | --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` | `Animator` が付いたオブジェクトで発火します。Unity と同様に、この場合は Animator がルートモーションを自動で適用しなくなります。 |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` | 発火しません。 |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` | 発火しません。 |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` | 発火しません。 |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` | 発火しません。 |

## マウスイベント [#mouse-events]

`OnMouseEnter`、`OnMouseOver`、`OnMouseExit`、`OnMouseDown`、`OnMouseUp`、`OnMouseUpAsButton`、`OnMouseDrag` はコンパイルできますが、どのコンテンツでも発火せず、デスクトップでも VR でも同じです。クリックに反応させるには、UI の `Button` や CVR Interactable からスクリプトのメソッドを呼び出すように設定するか（[UnityEvent からのスクリプトの呼び出し](unity-events-rewiring.md)を参照）、`CVRInput` を読み取ってレイキャストを実行します（[プロップのスクリプティングガイド](prop-scripting.md#raycasting-from-a-prop)を参照）。

## プレイヤーイベント [#player-events]

| イベント | シグネチャ | 発火するタイミング |
| --- | --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` | プレイヤーがインスタンスに参加すると、全クライアントで発火します。クライアントはインスタンスに接続する前にワールドを読み込むため、ワールドスクリプトはローカルプレイヤーとインスタンスにすでに参加していた全プレイヤーについても受け取ります。プロップやアバタースクリプトが受け取るのは、コンテンツの読み込み後に参加したプレイヤーについてのみです。それ以外のプレイヤーは `Player.GetAllPlayers()` を `Start` で呼び出して取得し、すでに取得済みのプレイヤーは除外します。 |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` | プレイヤーが退出すると、全クライアントで発火します。ローカルクライアントがインスタンスから切断すると、ローカルプレイヤーについても発火します。 |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` | いずれかのプレイヤーがリスポーンすると、全クライアントで発火します。 |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` | プレイヤーのコライダーがスクリプトと同じゲームオブジェクト上のトリガーに進入し、Unity がそれを検出した各クライアントで発火します。 |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` | プレイヤーがトリガー内にいる間、物理ステップごとに発火します。スクリプトに `OnTriggerStay(Collider)` も定義する必要があり、空のメソッドでも構いません。定義しない場合は発火しません。 |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` | プレイヤーがトリガーから出たときに発火します。 |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` | プレイヤーのコライダーがスクリプトと同じゲームオブジェクト上のコライダーに衝突したときに発火します。 |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` | 接触している間に発火します。スクリプトには `OnCollisionStay(Collision)` も定義する必要があります。 |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` | 接触が終わったときに発火します。 |

最初の 3 つは、対応するメソッドを定義したすべての有効なスクリプトに配信されます。トリガーと衝突のイベントは、接触したゲームオブジェクト上のスクリプトにのみ配信され、どのコライダーに接触したかは分かりません。区別する必要がある場合は、領域ごとに別のゲームオブジェクトを用意します。受け取った `Player` を使用する時点では、そのプレイヤーがすでに退出していることがあるため、ハンドラーの先頭に `if (player == null) return;` を記述します。

## プロップイベント [#prop-events]

| イベント | シグネチャ | 発火するタイミング |
| --- | --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` | インスタンス内でいずれかのプロップのスポーンが完了すると、全クライアントで発火します。 |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` | いずれかのプロップが削除されると、全クライアントで発火します。 |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` | プロップ内のコライダーがスクリプトと同じゲームオブジェクト上のトリガーに進入したときに発火します。`other` はプロップ側のコライダーです。 |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` | コライダーがトリガー内にいる間に発火します。スクリプトには `OnTriggerStay(Collider)` も定義する必要があります。 |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` | コライダーがトリガーから出たときに発火します。 |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision collision)` | プロップ内のコライダーがスクリプトと同じゲームオブジェクト上のコライダーに衝突したときに発火します。 |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision collision)` | 接触している間に発火します。スクリプトには `OnCollisionStay(Collision)` も定義する必要があります。 |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision collision)` | 接触が終わったときに発火します。 |

プレイヤー、プロップ、それ以外のコライダーを処理する、ワールドまたはプロップ向けのトリガースクリプトです。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

// Put this on the GameObject that has the trigger collider.
public partial class TriggerZone : WasmBehaviour
{
    void OnPlayerTriggerEnter(Player player)
    {
        if (player == null) return;   // the player may already be gone
        Debug.Log("[Zone] player entered: " + player.GetNetworkId());
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player == null) return;
        Debug.Log("[Zone] player left: " + player.GetNetworkId());
    }

    void OnPropTriggerEnter(Prop prop, Collider other)
    {
        Debug.Log("[Zone] prop " + prop.GetName() + " entered with " + other.name);
    }

    // Only colliders that belong to neither a player nor a prop arrive here.
    void OnTriggerEnter(Collider other)
    {
        Debug.Log("[Zone] collider entered: " + other.name);
    }

    // Needed as well when you use OnPlayerTriggerStay or OnPropTriggerStay.
    void OnTriggerStay(Collider other) { }

    void OnPlayerTriggerStay(Player player) { }
}
```

## ポータルイベント [#portal-events]

| イベント | シグネチャ | 発火するタイミング |
| --- | --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` | インスタンスにポータルが現れると、全クライアントで発火します。 |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` | ポータルが閉じると、全クライアントで発火します。 |

## インスタンスのオーナーとネットワークメッセージ [#instance-owner-and-network-messages]

| イベント | シグネチャ | 発火するタイミング |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | ゲームサーバーがインスタンスのオーナーの変更を通知すると、全クライアントで発火します。 |

処理を担当するクライアントを決めるために `OnInstanceOwnerChange` や `Networking.GetInstanceOwner()` を使ってはいけません。現在のゲームビルドでは `GetInstanceOwner()` が実際のプレイヤーを返さず、イベントもゲームサーバーが通知した変更しか伝えないため、スクリプトがオーナーを特定できないことがあります。動作する方法は[ネットワーク通信](networking.md#authority-patterns)に掲載しています。

ネットワークメッセージ用のイベントメソッドはありません。スクリプトから `Networking.OnReceiveMessage` を購読し、スクリプトが破棄されるときに購読を解除します。

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class NetListener : WasmBehaviour
{
    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        BufferReader reader = new BufferReader(message);
        reader.Read(out int value);
        Debug.Log("[Net] " + sender.GetNetworkId() + " sent " + value);
    }
}
```

購読しているスクリプトが有効かどうかにかかわらず、コンテンツがメッセージを受信するたびにデリゲートが呼び出されます。[ネットワーク通信](networking.md)では送信方法、制限、途中参加したプレイヤーへの対応を説明しています。

## ワールド権限のイベント [#world-permissions-event]

| イベント | シグネチャ | 発火するタイミング |
| --- | --- | --- |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` または `void OnWorldPermissionsChanged(WorldPermissions permissions)` | ワールドスクリプトで発火します。ワールドを読み込む際、プレイヤーが保存した選択内容で 1 回発火し、プレイヤーが新しい選択内容を適用するたびに再び発火します。現在のゲームビルドでは、アバターを使用しているプレイヤーのクライアント上のコピーも受け取りますが、プロップとほかのプレイヤーのクライアント上のアバターのコピーには配信されません（[ワールド権限](world-permissions.md#props-and-avatars)を参照）。 |

`OnWorldPermissionsChanged` は、有効かどうかにかかわらず、ワールド内の全スクリプトに配信されます。モジュールはこのイベント内で発生した例外を捕捉しません。例外が発生すると呼び出しが終了し、ログに `TrapException` が出力されるため、イベント内で例外を捕捉します。確認ダイアログとその項目については[ワールド権限](world-permissions.md)で説明しています。

```csharp
using UnityEngine;
using WasmScripting;

public partial class PermissionsWatcher : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true });
    }

    // Also allowed without the parameter: void OnWorldPermissionsChanged()
    void OnWorldPermissionsChanged(WorldPermissions permissions)
    {
        Debug.Log("[Perms] file storage allowed: " + permissions.FileStorageApiAllowed);
    }
}
```

## 実行されないイベント [#events-that-never-run]

`OnServerInitialized()`、`OnConnectedToServer()`、`OnGUI()`、`OnApplicationQuit()`、`OnApplicationFocus(bool)`、`OnApplicationPause(bool)` は `WasmBehaviour` では空の実装になっているため、定義しても効果がありません。`OnValidate`、`Reset`、`OnDrawGizmos` などのエディターコールバックは、スクリプトが通常のコンポーネントとして扱われる Unity エディター内で実行されますが、ゲーム内では実行されません。

## 実行順序 [#execution-order]

`[DefaultExecutionOrder]` はコンパイルできますが、現在の CCK では効果がありません。ビルド時にすべてのスクリプトに同じ実行順序が割り当てられるため、同じイベント内でのスクリプト間の実行順序は保証されません。フレームイベント、`Post` イベント、`OnInputReady`、`OnInstanceOwnerChange`、全スクリプトに配信されるプレイヤー、プロップ、ポータルのイベントのほか、Unity がオブジェクトごとに呼び出す `Awake`、`OnEnable`、`Start`、`OnDisable`、`OnDestroy`、トリガーや衝突のイベントも同様です。ゲーム自体のシステムやほかのコンテンツとの実行順序も保証されません。あるスクリプトを別のスクリプトより先に実行する必要がある場合は、先に実行する側から後のスクリプトを呼び出すか、後半の処理を対応するフェーズが全スクリプトで終了したあとに実行される `Post` イベントに記述します。次のワールドまたはプロップ向けの例では、管理用のスクリプトが配下のスクリプトを直接実行します。

```csharp
using UnityEngine;
using WasmScripting;

// For a world or prop. The manager calls its followers itself, so they always
// run after it, whatever order the game sends Update in.
public partial class OrderedManager : WasmBehaviour
{
    public Follower[] followers;   // drag the objects with a Follower here
    public static int Tick;

    void Update()
    {
        Tick++;
        foreach (Follower follower in followers)
        {
            if (follower != null) follower.Step();
        }
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

// Has no Update of its own: OrderedManager calls Step once per frame.
public partial class Follower : WasmBehaviour
{
    public int lastTick;

    public void Step()
    {
        lastTick = OrderedManager.Tick;
    }
}
```

共有イベント内でスクリプトが例外をスローし、捕捉しなかった場合、そのフレームでまだ実行順が回ってきていないスクリプトにはイベントが配信されません（[スクリプトの実行の仕組み](architecture.md#when-your-script-throws)を参照）。

## UnityEvent からのメソッドの呼び出し [#calling-your-methods-from-unity-events]

ワールドやプロップでは、Inspector で呼び出し先を設定すると、UI の `Button`、`Toggle`、`Slider` や CVR Interactable からスクリプトのメソッドを呼び出せます。メソッドは `public` として宣言して `[ExternallyVisible]` を付け、引数を取らないか、`int`、`float`、`string`、`bool`、`UnityEngine.Object` のいずれかの引数を 1 つ取る必要があります。アニメーションイベントからは直接呼び出せません。[UnityEvent からのスクリプトの呼び出し](unity-events-rewiring.md)では、設定方法と呼び出しても何も起きない場合の確認箇所を説明しています。

## 関連ページ [#related]

[スクリプトのライフサイクル](runtime-lifecycle.md)では読み込みから削除までのイベントの順序、[スクリプトからアクセスできるもの](permissions.md)ではイベント内での呼び出しによって例外が発生する理由、[パフォーマンス](performance.md)ではフレームイベントの処理負荷を抑える方法を説明しています。
