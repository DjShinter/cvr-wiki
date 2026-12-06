---
title: "イベント"
description: "Unity の MonoBehaviour イベントと ChilloutVR のゲームイベントに応じて呼び出される Lua コールバックの一覧です。"
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

処理したいイベントと同じ名前でグローバル関数を定義すると、イベントの発火時にゲームがその関数を呼び出します。イベントは、プレイヤーやアバター、インスタンスへの接続、プロップ、VR モードの切り替えを扱うゲームイベントと、`CVRLuaClientBehaviour` が配信する Unity イベントの 2 種類です。Unity イベントが発火するのは、そのコンポーネントがアクティブかつ有効な間に限られます。

イベントハンドラーはグローバル関数として定義する必要があり、別のスクリプトから `CallGlobalFunction` で呼び出すことはできません。

## ゲームイベント [#game]

### プレイヤーのイベント [#player-events]

| イベント | 説明 |
|---------------------------------------------------------------------------|--------------------------------------------------|
| `OnPlayerJoined(remotePlayer)` <br>（引数：[Player](player-api#player)） | リモートプレイヤーがインスタンスに参加したときに呼び出されます。 |
| `OnPlayerLeft(remotePlayer)`  <br>（引数：[Player](player-api#player)） | リモートプレイヤーがインスタンスから退出したときに呼び出されます。 |

### アバターのイベント [#avatar-events]

| イベント | 説明 |
|-------------------------------------------------------------------------------------------------------------------------------|----------------------------------------------|
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>（引数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | ローカルプレイヤーのアバターが読み込まれたときに呼び出されます。 |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>（引数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | ローカルプレイヤーのアバターがクリアされたときに呼び出されます。 |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>（引数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | リモートプレイヤーのアバターが読み込まれたときに呼び出されます。 |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>（引数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | リモートプレイヤーのアバターがクリアされたときに呼び出されます。 |

:::note[public-nightly での変更予定]
ビルド 27128313（2026年12月3日）以降、リモートプレイヤーのアバターは、そのプレイヤーから最初のポーズとアバター設定が届くのを待つ間、非アクティブのままです。この場合、`OnRemotePlayerAvatarLoaded` が発火するのは待機が終わってからです。待機中に同期パラメーター一式が届いた場合、ゲームはイベントの発火前にアバターの同期レイアウトと照合し、一致した場合に限って適用します。そのため、イベントの発火だけではパラメーターが同期されたかどうかは分かりません。
:::

### インスタンスのイベント [#instances-events]

| イベント | 説明 |
|-----------------------------------|-------------------------------------------------------|
| `OnInstanceConnected()` | オンラインインスタンスに接続したときに呼び出されます。 |
| `OnInstanceDisconnected()` | オンラインインスタンスから切断したときに呼び出されます。 |
| `OnInstanceConnectionLost()` | オンラインインスタンスへの接続が途切れたときに呼び出されます。 |
| `OnInstanceConnectionRecovered()` | インスタンスへの接続が復旧したときに呼び出されます。 |

### スポーン可能なアイテムのイベント [#spawnable-events]

| イベント | 説明 |
|--------------------------------------------------------------------------------------------------------------------------------|-------------------------------------|
| `OnSpawnableCreated(spawnable, spawner)` <br>（引数：[Spawnable](spawnable-api#spawnable)、[Player](player-api#player)） | スポーン可能なアイテムがスポーンしたときに呼び出されます。 |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>（引数：[Spawnable](spawnable-api#spawnable)、[Player](player-api#player)） | スポーン可能なアイテムが削除されたときに呼び出されます。 |

### VR モード切り替えのイベント [#vr-mode-switch-events]

| イベント | 説明 |
|---------------------------------------------|---------------------------------------------------------------------------------------|
| `OnPreVRModeSwitch(switchingToXR : bool)` | XR ローダーを初期化する直前のフレームに呼び出されます。この時点では切り替えに失敗する可能性があります。 |
| `OnPostVRModeSwitch(switchingToXR: bool)` | XR ローダーを初期化した直後のフレームに呼び出されます。このイベントが呼ばれた時点で切り替えは成功しています。 |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | 切り替えに失敗した直後のフレームに呼び出されます。 |

## Unity イベント [#unity]

Unity の MonoBehaviour イベントの大半は Lua スクリプトにも配信されるため、処理したいイベントと同じ名前で関数を定義します。

### 基本イベント [#general-events]

| イベント | 説明 |
|-----------------|-----------------------------------------------------------------------------------------------------|
| `Awake()` | 有効なスクリプトインスタンスの読み込み時に呼び出されます。 |
| `Start()` | スクリプトが有効になったフレームで、最初の `Update` メソッドより先に呼び出されます。 |
| `Update()` | 有効な間は毎フレーム呼び出されます。 |
| `FixedUpdate()` | 物理演算のタイミングで呼び出されます。 |
| `LateUpdate()` | 有効な間は毎フレーム呼び出されます。 |
| `OnEnable()` | オブジェクトが有効かつアクティブになったときに呼び出されます。 |
| `OnDisable()` | スクリプトが無効になったときに呼び出されます。 |
| `OnDestroy()` | スクリプトが破棄されたときに呼び出されます。 |

:::note
ChilloutVR は、OpenXR の場合はヘッドセットのリフレッシュレート、それ以外の場合は目標フレームレートを基準にします。その値を 30 Hz から 144 Hz の範囲に収めてから `UnityEngine.Time.fixedDeltaTime` を設定するため、物理演算の更新頻度はプレイヤーの環境によって異なります。
:::

### 更新処理後のイベント [#special-execution-order-events]

| イベント | 説明 |
|-----------------------|------------------------------------------------------------------------------------------------------------------|
| `OnPostFixedUpdate()` | `FixedUpdate()` と同じタイミングで、実行順序上、ほかのすべての Unity の `FixedUpdate()` イベントのあとに呼び出されます。 |
| `OnPostUpdate()` | `Update()` と同じタイミングで、実行順序上、ほかのすべての Unity の `Update()` イベントのあとに呼び出されます。 |
| `OnPostLateUpdate()` | `LateUpdate()` と同じタイミングで、実行順序上、ほかのすべての Unity の `LateUpdate()` イベントのあとに呼び出されます。 |

### 衝突イベント [#collision-events]

| イベント | 説明 |
|---------------------------------|------------------------------------------------------------------------------------------------------------|
| `OnCollisionEnter(collision)` | このコライダーまたは Rigidbody が、別の Rigidbody またはコライダーに触れ始めたときに呼び出されます。 |
| `OnCollisionStay(collision)` | コライダーまたは Rigidbody 同士が接触している間、接触しているコライダーまたは Rigidbody ごとに毎フレーム 1 回呼び出されます。 |
| `OnCollisionExit(collision)` | このコライダーまたは Rigidbody が、別の Rigidbody またはコライダーから離れたときに呼び出されます。 |
| `OnCollisionEnter2D(collision)` | 別のコライダーが、このオブジェクトのコライダーに触れたときに呼び出されます（2D 物理演算のみ）。 |
| `OnCollisionStay2D(collision)` | 別のオブジェクトのコライダーが、このオブジェクトのコライダーに触れている間、毎フレーム呼び出されます（2D 物理演算のみ）。 |
| `OnCollisionExit2D(collision)` | 別のオブジェクトのコライダーが、このオブジェクトのコライダーから離れたときに呼び出されます（2D 物理演算のみ）。 |
| `OnControllerColliderHit(hit)` | このオブジェクトの `CharacterController` が移動中にコライダーにぶつかったときに呼び出されます。 |

### トリガーイベント [#trigger-events]

| イベント | 説明 |
|-------------------------------|----------------------------------------------------------------------------------------------------------------|
| `OnTriggerEnter(other)` | GameObject が別の GameObject に衝突したときに呼び出されます。 |
| `OnTriggerStay(other)` | トリガーに触れている相手のコライダーごとに、物理演算の更新 1 回につき 1 回呼び出されます。 |
| `OnTriggerExit(other)` | 相手のコライダーがトリガーから離れたときに呼び出されます。 |
| `OnTriggerEnter2D(collision)` | 別のオブジェクトが、このオブジェクトに付いたトリガーコライダーに入ったときに呼び出されます（2D 物理演算のみ）。 |
| `OnTriggerStay2D(collision)` | 別のオブジェクトが、このオブジェクトに付いたトリガーコライダーの中にいる間、毎フレーム呼び出されます（2D 物理演算のみ）。 |
| `OnTriggerExit2D(collision)` | 別のオブジェクトが、このオブジェクトに付いたトリガーコライダーから出たときに呼び出されます（2D 物理演算のみ）。 |

### マウスイベント [#mouse-events]

| イベント | 説明 |
|-----------------------|--------------------------------------------------------------------------------|
| `OnMouseDown()` | Collider にマウスポインターを合わせた状態で、マウスボタンを押したときに呼び出されます。 |
| `OnMouseDrag()` | Collider 上でマウスボタンを押し、そのまま押し続けている間に呼び出されます。 |
| `OnMouseEnter()` | マウスポインターが Collider に入ったときに呼び出されます。 |
| `OnMouseExit()` | マウスポインターが Collider から外れたときに呼び出されます。 |
| `OnMouseOver()` | マウスポインターが Collider の上にある間、毎フレーム呼び出されます。 |
| `OnMouseUp()` | マウスボタンを離したときに呼び出されます。 |
| `OnMouseUpAsButton()` | マウスボタンを押したときと同じ Collider の上で、そのボタンを離したときに呼び出されます。 |

### アプリケーションのイベント [#application-events]

| イベント | 説明 |
|-----------------------------|-----------------------------------------------------------------------------|
| `OnApplicationQuit()` | アプリケーションが終了する前に呼び出されます。 |
| `OnApplicationPause(pause)` | アプリケーションがフォーカスを失って一時停止したときや、フォーカスを取り戻して再開したときに呼び出されます。 |
| `OnApplicationFocus(focus)` | プレイヤーがフォーカスを得たとき、または失ったときに呼び出されます。 |

### Animator のイベント [#animator-events]

| イベント | 説明 |
|----------------------------|----------------------------------------------------------|
| `OnAnimatorMove()` | `Animator` の移動処理時に呼び出されます。 |
| `OnAnimatorIK(layerIndex)` | アニメーションの IK（逆運動学）を設定するときに呼び出されます。 |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | CCK の `StateMachineCallbackSender` が付いた Animator のステートに入り、その送信先がこのスクリプトに設定されているときに呼び出されます。 |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | そのステートから出たときに呼び出されます。 |

`StateMachineCallbackSender` は、Animator を起点とする相対パスで配信先のスクリプトを探します。リモートアバターやほかのプレイヤーがスポーンしたプロップでコールバックを配信するのは、`localOnly` がオフの場合に限られます。

### パーティクルのイベント [#particle-events]

| イベント | 説明 |
|----------------------------------|-------------------------------------------------------------------------------------------|
| `OnParticleCollision(other)` | パーティクルが Collider にぶつかったときに呼び出されます。 |
| `OnParticleSystemStopped()` | すべてのパーティクルが消滅し、新しいパーティクルも生成されなくなったときに呼び出されます。 |
| `OnParticleTrigger()` | Particle System 内のパーティクルが Triggers モジュールの条件を満たしたときに呼び出されます。 |
| `OnParticleUpdateJobScheduled()` | Particle System の組み込み更新ジョブがスケジュールされたときに呼び出されます。 |

### Transform のイベント [#transform-events]

| イベント | 説明 |
|------------------------------------|-------------------------------------------------------------------|
| `OnTransformParentChanged()` | Transform の直接または間接の親が変わったときに呼び出されます。 |
| `OnTransformChildrenChanged()` | Transform の子の一覧が変わったときに呼び出されます。 |
| `OnBeforeTransformParentChanged()` | Transform の親が変わる前に呼び出されます。 |

### レンダリングのイベント [#rendering-events]

| イベント | 説明 |
|--------------------------------------|------------------------------------------------------------------------------------------|
| `OnBecameVisible()` | レンダラーがいずれかのカメラから見えるようになったときに呼び出されます。 |
| `OnBecameInvisible()` | レンダラーがどのカメラからも見えなくなったときに呼び出されます。 |
| `OnWillRenderObject()` | オブジェクトが UI 要素以外で、カメラから見えているときに、そのカメラごとに呼び出されます。 |
| `OnRenderObject()` | カメラがシーンをレンダリングしたあとに呼び出されます。 |
| `OnPreCull()` | カメラがシーンをカリングする前に呼び出されます。 |
| `OnPreRender()` | カメラがシーンをレンダリングする前に呼び出されます。 |
| `OnPostRender()` | カメラがシーンのレンダリングを終えたあとに呼び出されます。 |
| `OnRenderImage(source, destination)` | カメラのレンダリングが終わったあとに呼び出されます。そのカメラの最終画像を変更できます。 |
| `OnDrawRuntimeGizmos()` | ゲームがランタイムギズモを描画するときに呼び出されます。[DebugAPI](./debug-api) の描画メソッドは、このイベント内でのみ使えます。 |

### Canvas のイベント [#canvas-events]

| イベント | 説明 |
|-------------------------------------|---------------------------------------------------------|
| `OnCanvasGroupChanged()` | CanvasGroup が変わったときに呼び出されます。 |
| `OnRectTransformRemoved()` | RectTransform が取り除かれたときに呼び出されます。 |
| `OnRectTransformDimensionsChange()` | RectTransform の寸法が変わったときに呼び出されます。 |

### ジョイントのイベント [#joint-events]

| イベント | 説明 |
|----------------------------|------------------------------------------------------------------|
| `OnJointBreak(breakForce)` | 同じゲームオブジェクトに付いているジョイントが壊れたときに呼び出されます。 |
| `OnJointBreak2D(joint)` | 同じゲームオブジェクトに付いている `Joint2D` が壊れたときに呼び出されます。 |
