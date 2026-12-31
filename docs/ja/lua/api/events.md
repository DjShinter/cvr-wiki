---
title: "イベント"
description: "ChilloutVR の Lua スクリプトでゲームが呼び出す関数について、Unity とゲームのイベント、実行タイミング、制限時間、エラー発生時の動作を説明します。"
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "daa88b16b4de"
---

処理したいイベントと同じ名前のグローバル関数を定義すると、イベントの発火時にゲームが呼び出します。イベントには 2 種類あります。`Start` や `Update`、衝突やトリガーのコールバックなど、`CVR Lua ClientBehaviour` コンポーネント自体が配信する Unity イベントと、プレイヤー、アバター、プロップ、インスタンスへの接続、VR モードの切り替えに関するゲームイベントです。

```lua
function Start()
    print("Started on " .. name)
end

function OnPlayerJoined(player)
    print(player.Username .. " joined")
end
```

## イベント関数の登録 [#how-the-game-finds-your-functions]

ゲームがスクリプトのグローバル関数を調べるのは、トップレベルのコードの実行直後の 1 回だけです。その時点で存在するイベント関数だけが呼び出しの対象になるため、ファイルのトップレベルで定義します。たとえば `Start` の中で定義する関数など、トップレベルのコードの実行終了時に存在しないイベント関数は呼び出されません。イベント関数はグローバル関数である必要があり、`local function Update()` は呼び出されません。

ほとんどのイベントはコンポーネントがアクティブかつ有効な間だけ実行されます。`Awake`、`Start`、`OnEnable`、`OnDisable`、`OnDestroy`、`OnApplicationQuit` は Unity の通常の実行条件に従います。最初から非アクティブな GameObject のスクリプトは、そのオブジェクトが初めてアクティブになるまで、トップレベルのコードも含めて一切実行されません。

Unity イベントの多くは、`OnTriggerEnter` の `Collider` や `OnCollisionEnter` の `Collision` のように Unity オブジェクトを引数として渡します。関数がこれらのオブジェクトを受け取れるように、対応する型を含むモジュールを読み込みます。通常はスクリプトの冒頭に `UnityEngine = require("UnityEngine")` と記述します。

ゲームイベントの配信は、コンポーネントの `Start` が実行された時点から始まります。その時点ですでにインスタンスにいるプレイヤーについては `OnPlayerJoined` が発火しないため、全員を把握する必要がある場合は `Start` で `PlayerAPI.RemotePlayers` を読み取ります。

別のスクリプトから `CallGlobalFunction` でイベント関数を呼び出すことはできません。呼び出そうとすると対象のスクリプトがエラーで停止します。詳細は [Lua Behaviour](./lua-behaviour#methods) で確認できます。

ワールドやプロップ上の CVR Interactable からも関数を呼び出せます。Lua Function Call アクションを追加し、`CVR Lua ClientBehaviour` が付いている GameObject を Lua Behaviour にドラッグして、Global Function Name に関数名を入力します。ゲームはそのグローバル関数を引数なしで呼び出します。制限時間はイベントと同じ 1 秒です。スクリプトに定義されていない名前を指定しても何も起きません。定義済みのイベント関数名を指定すると、`... is a Game Event function, and can't be manually called!` というエラーでスクリプトが停止します。アクションを実行できるトリガーの一覧は [CVR Interactable](/cck/components/cvr-interactable) で確認できます。

## 起動時からの実行順序 [#startup-order]

1. スクリプトが最初のイベントを受け取る直前（通常はオブジェクトがアクティブになったときの `Awake` の直前）に、トップレベルのコードが実行されます。ここに `require` の呼び出し、定数、関数の定義を記述します。
2. `Awake`、`OnEnable`、`Start` の順に実行されます。
3. コンポーネントが有効な間、`Update`、`LateUpdate`、`FixedUpdate` がフレームまたは物理ステップごとに実行され、ほかのイベントは発火するたびに配信されます。
4. オブジェクトが無効になるか、コンテンツがアンロードされると `OnDisable` や `OnDestroy` が実行されます。

## 制限時間 [#time-limits]

| コード | 制限時間 |
| --- | --- |
| スクリプトのトップレベルのコード | 5 秒 |
| イベントの呼び出し 1 回（たとえば 1 回の `Update`） | 1 秒 |
| `CallGlobalFunction` の呼び出し 1 回 | 1 秒 |

制限時間を超えたコードは `Method <name> took too long to execute.` というエラーで停止し（トップレベルのコードでは名前は `RunScript`）、次の節で説明するエラー時の動作に従います。通常のスクリプトには十分な時間であり、無限ループや 1 フレームに非常に大きな処理を詰め込んだ場合に問題となります。大きな処理は複数のフレームに分けて実行します。

## エラー発生時の動作 [#when-something-goes-wrong]

イベント内で Lua エラーが発生すると、スクリプトは停止し、再開されません。許可されていない呼び出し、`nil` の呼び出し、`error(...)`、`assert` の失敗、タイムアウトも該当します。ゲームはログに `Script Runtime Exception (Deferred): ` に続けてエラーメッセージと行番号を記録し、コンポーネントを無効にします。以降、そのスクリプトの関数は呼び出されません。`pcall` と `xpcall` は利用できないため、スクリプト内でエラーを捕捉することはできません。スクリプトはコンテンツを読み込み直すまで停止したままなので、プロップを再スポーンするか、アバターを読み込み直すか、ワールドに入り直します。

トップレベルのコードのエラーは `Script Runtime Exception: ...` として、構文を解析できない場合は `Syntax Error: ...` としてログに記録されます。構文エラーの場合はスクリプトが一切実行されません。実行時エラーの場合はトップレベルのコードが該当行で停止しますが、それより上で定義した関数はイベント関数として引き続き実行されます。それより下の定義は存在しません。

スクリプトが停止してもプレイヤーの画面にメッセージは表示されません。エラーは `Player.log` の `[Lua]` で始まる行と、ゲームのメインメニューにある Lua コンソールに記録されます。スクリプトが動作していないように見える場合は、いずれかを確認します。

## ゲームイベント [#game]

### プレイヤーのイベント [#player-events]

| イベント | 説明 |
| --- | --- |
| `OnPlayerJoined(remotePlayer)`（引数：[Player](player-api#player)） | リモートプレイヤーがインスタンスに参加したときに呼び出されます。 |
| `OnPlayerLeft(remotePlayer)`（引数：[Player](player-api#player)） | リモートプレイヤーがインスタンスから退出したときに呼び出されます。 |

### アバターのイベント [#avatar-events]

| イベント | 説明 |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)`（引数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | ローカルプレイヤーのアバターの読み込みが完了したときに呼び出されます。 |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)`（引数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | ローカルプレイヤーのアバターがクリアされたときに呼び出されます。 |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)`（引数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | リモートプレイヤーのアバターの読み込みが完了したときに呼び出されます。 |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)`（引数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | リモートプレイヤーのアバターがクリアされたときに呼び出されます。 |

これら 4 つのイベントは実際のアバターに対してのみ発火します。アバターの読み込み中や、ローカルクライアントでブロックされた場合、読み込みに失敗した場合に代わりに表示される [Lookalike](/avatars/lookalikes) や代替モデルでは発火しません。そのため、アバターがローカルクライアントで一度も読み込まれなければ、読み込み完了のイベントも届きません。2026.6.0 より前は、ブロックされたアバターや読み込みに失敗したアバターの代替表示でも発火していました。距離や表示するアバター数の上限によって非表示になったリモートアバターは、非表示の状態が 60 秒（既定値）続くまでは読み込み済みとして扱われます。その後、ゲームがアンロードすると `OnRemotePlayerAvatarClear` が発火し、再表示されて読み込みが完了すると `OnRemotePlayerAvatarLoaded` が再び発火します。

リモートアバターは、使用しているプレイヤーから最初のポーズとアバター設定が届くのを待つ間、非アクティブのままです。`OnRemotePlayerAvatarLoaded` が発火するのは待機が終わってからです。待機中に同期パラメーター一式を受信した場合、ゲームはイベントの実行前にアバターのパラメーター構成と照合し、一致した場合に限り適用します。このため、イベントの発火だけではパラメーターが同期されたかどうかは分かりません。

### インスタンスのイベント [#instances-events]

| イベント | 説明 |
| --- | --- |
| `OnInstanceConnected()` | オンラインインスタンスに接続したときに呼び出されます。 |
| `OnInstanceDisconnected()` | オンラインインスタンスとの接続を切断したときに呼び出されます。 |
| `OnInstanceConnectionLost()` | オンラインインスタンスとの接続が途切れたときに呼び出されます。 |
| `OnInstanceConnectionRecovered()` | インスタンスとの接続が復旧したときに呼び出されます。 |

### スポーン可能なアイテムのイベント [#spawnable-events]

| イベント | 説明 |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)`（引数：[Spawnable](spawnable-api#spawnable)、[Player](player-api#player)） | プロップがスポーンしたときに呼び出されます。 |
| `OnSpawnableDestroyed(spawnable, spawner)`（引数：[Spawnable](spawnable-api#spawnable)、[Player](player-api#player)） | プロップが削除されたときに呼び出されます。 |

### VR モード切り替えのイベント [#vr-mode-switch-events]

| イベント | 説明 |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | デスクトップモードと VR モードの切り替えが始まる直前のフレームに呼び出されます。この時点では切り替えに失敗する可能性があります。 |
| `OnPostVRModeSwitch(switchingToXR : bool)` | 切り替えに成功した直後のフレームに呼び出されます。 |
| `OnFailedVRModeSwitch(switchingToXR : bool)` | 切り替えに失敗した直後のフレームに呼び出されます。 |

## Unity イベント [#unity]

Unity の `MonoBehaviour` メッセージが、同じ名前でスクリプトに配信されます。

### 基本イベント [#general-events]

| イベント | 説明 |
| --- | --- |
| `Awake()` | スクリプトのインスタンスが読み込まれたときに 1 回だけ呼び出されます。 |
| `Start()` | 最初の `Update` より前に 1 回だけ呼び出されます。 |
| `Update()` | 毎フレーム呼び出されます。 |
| `FixedUpdate()` | 物理ステップごとに呼び出されます。 |
| `LateUpdate()` | 毎フレーム、すべての `Update` の呼び出し後に呼び出されます。 |
| `OnEnable()` | コンポーネントが有効かつアクティブになったときに呼び出されます。 |
| `OnDisable()` | コンポーネントが無効になったときに呼び出されます。 |
| `OnDestroy()` | コンテンツのアンロード時など、コンポーネントが破棄されたときに呼び出されます。 |

:::note
ChilloutVR は、VR ではヘッドセットのリフレッシュレート、デスクトップモードでは目標フレームレートを基準に、物理演算の更新頻度を 30 Hz から 144 Hz の範囲で設定し、フレームレートが低下すると更新頻度も下げます。そのため、`FixedUpdate` の実行頻度はプレイヤーによって異なります。ステップの時間幅を固定とみなさず、`UnityEngine.Time.fixedDeltaTime` を掛けて計算します。
:::

### 更新処理後のイベント [#special-execution-order-events]

| イベント | 説明 |
| --- | --- |
| `OnPostFixedUpdate()` | `FixedUpdate()` と同様ですが、そのフレームのほかのすべての `FixedUpdate()` のあとに実行されます。 |
| `OnPostUpdate()` | `Update()` と同様ですが、そのフレームのほかのすべての `Update()` のあとに実行されます。 |
| `OnPostLateUpdate()` | `LateUpdate()` と同様ですが、そのフレームのほかのすべての `LateUpdate()` のあとに実行されます。 |

### 衝突イベント [#collision-events]

| イベント | 説明 |
| --- | --- |
| `OnCollisionEnter(collision)` | このコライダーまたは Rigidbody が別のコライダーまたは Rigidbody に触れ始めたときに呼び出されます。 |
| `OnCollisionStay(collision)` | 接触が続く間、物理ステップごとに呼び出されます。 |
| `OnCollisionExit(collision)` | 接触が解消されたときに呼び出されます。 |
| `OnCollisionEnter2D(collision)` | `OnCollisionEnter` の 2D 版です。 |
| `OnCollisionStay2D(collision)` | `OnCollisionStay` の 2D 版です。 |
| `OnCollisionExit2D(collision)` | `OnCollisionExit` の 2D 版です。 |
| `OnControllerColliderHit(hit)` | 現在のゲームビルドでは Lua から利用できません。ゲームが衝突情報を Lua に渡せないため、この関数を定義すると、このオブジェクトの `CharacterController` が最初にコライダーに衝突した時点でスクリプトが停止します。 |

### トリガーイベント [#trigger-events]

| イベント | 説明 |
| --- | --- |
| `OnTriggerEnter(other)` | コライダーがこのトリガー領域に入ったときに呼び出されます。 |
| `OnTriggerStay(other)` | トリガー領域内にあるコライダーごとに、物理ステップごとに呼び出されます。 |
| `OnTriggerExit(other)` | コライダーがこのトリガー領域から出たときに呼び出されます。 |
| `OnTriggerEnter2D(collision)` | `OnTriggerEnter` の 2D 版です。 |
| `OnTriggerStay2D(collision)` | `OnTriggerStay` の 2D 版です。 |
| `OnTriggerExit2D(collision)` | `OnTriggerExit` の 2D 版です。 |

### マウスのイベント [#mouse-events]

| イベント | 説明 |
| --- | --- |
| `OnMouseDown()` | コライダーの上でマウスボタンを押したときに呼び出されます。 |
| `OnMouseDrag()` | コライダーの上でマウスボタンを押したあと、そのボタンを押し続けている間に呼び出されます。 |
| `OnMouseEnter()` | マウスカーソルがコライダーに入ったときに呼び出されます。 |
| `OnMouseExit()` | マウスカーソルがコライダーから出たときに呼び出されます。 |
| `OnMouseOver()` | マウスカーソルがコライダーの上にある間、毎フレーム呼び出されます。 |
| `OnMouseUp()` | マウスボタンを離したときに呼び出されます。 |
| `OnMouseUpAsButton()` | マウスボタンを押したときと同じコライダーの上でボタンを離したときに呼び出されます。 |

### アプリケーションのイベント [#application-events]

| イベント | 説明 |
| --- | --- |
| `OnApplicationQuit()` | ゲームの終了前に呼び出されます。 |
| `OnApplicationPause(pause)` | ゲームが一時停止または再開したときに呼び出されます。 |
| `OnApplicationFocus(focus)` | ゲームウィンドウがフォーカスを得たとき、または失ったときに呼び出されます。 |

### Animator のイベント [#animator-events]

| イベント | 説明 |
| --- | --- |
| `OnAnimatorMove()` | `Animator` の移動処理時に呼び出されます。 |
| `OnAnimatorIK(layerIndex)` | `Animator` が IK を設定するときに呼び出されます。 |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | このスクリプトを参照する CCK の `StateMachineCallbackSender` が設定されたアニメーションの状態に入ったときに呼び出されます。 |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | その状態から出たときに呼び出されます。 |

`StateMachineCallbackSender` は Animator を基準とする相対パスから、受信側のスクリプトを探します。リモートアバターや、ほかのプレイヤーがスポーンしたプロップでは、`localOnly` の設定がオフの場合に限りコールバックを配信します。

### パーティクルのイベント [#particle-events]

| イベント | 説明 |
| --- | --- |
| `OnParticleCollision(other)` | パーティクルがコライダーに衝突したときに呼び出されます。 |
| `OnParticleSystemStopped()` | すべてのパーティクルが消滅し、新しいパーティクルも生成されなくなったときに呼び出されます。 |
| `OnParticleTrigger()` | パーティクルが Triggers モジュールの条件を満たしたときに呼び出されます。 |
| `OnParticleUpdateJobScheduled()` | Particle System の更新ジョブがスケジュールされたときに呼び出されます。 |

### Transform のイベント [#transform-events]

| イベント | 説明 |
| --- | --- |
| `OnTransformParentChanged()` | Transform の直接または間接の親が変わったときに呼び出されます。 |
| `OnTransformChildrenChanged()` | 子の一覧が変わったときに呼び出されます。 |
| `OnBeforeTransformParentChanged()` | 親が変わる前に呼び出されます。 |

### レンダリングのイベント [#rendering-events]

| イベント | 説明 |
| --- | --- |
| `OnBecameVisible()` | レンダラーがいずれかのカメラに映るようになったときに呼び出されます。 |
| `OnBecameInvisible()` | レンダラーがどのカメラにも映らなくなったときに呼び出されます。 |
| `OnWillRenderObject()` | オブジェクトをレンダリングするカメラごとに呼び出されます。 |
| `OnRenderObject()` | カメラがシーンをレンダリングしたあとに呼び出されます。 |
| `OnPreCull()` | カメラがシーンをカリングする前に呼び出されます。 |
| `OnPreRender()` | カメラがシーンをレンダリングする前に呼び出されます。 |
| `OnPostRender()` | カメラがレンダリングを終えたあとに呼び出されます。 |
| `OnRenderImage(source, destination)` | カメラがレンダリングを終えたあとに呼び出され、入力元と出力先のレンダーテクスチャが渡されます。 |
| `OnDrawRuntimeGizmos()` | ゲームが実行時のギズモを描画するときに呼び出されます。[DebugAPI](./debug-api) の描画メソッドは、このイベント内でのみ使えます。 |

### Canvas のイベント [#canvas-events]

| イベント | 説明 |
| --- | --- |
| `OnCanvasGroupChanged()` | `CanvasGroup` が変わったときに呼び出されます。 |
| `OnRectTransformRemoved()` | `RectTransform` が除去されたときに呼び出されます。 |
| `OnRectTransformDimensionsChange()` | `RectTransform` のサイズが変わったときに呼び出されます。 |

### ジョイントのイベント [#joint-events]

| イベント | 説明 |
| --- | --- |
| `OnJointBreak(breakForce)` | 同じ GameObject のジョイントが壊れたときに呼び出されます。 |
| `OnJointBreak2D(joint)` | 同じ GameObject の `Joint2D` が壊れたときに呼び出されます。 |
