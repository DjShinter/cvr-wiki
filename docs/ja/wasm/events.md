---
title: イベント
description: WasmBehaviour が受け取る Unity、物理演算、レンダリング、CVR のゲームイベントを、発火しないイベントや実行順序とあわせて説明します。
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

WasmBehaviour でイベントを受け取るには、列挙型 `UnityEvents` または `GameEvents` の値と同じ名前のインスタンスメソッドを定義します。ビルド時にリフレクションで対応するメソッドが検出され、ゲームはメソッドが見つかったイベントだけをスクリプトに配信します。ただし、スタブとして用意されている 6 つの Unity イベントは発火しません。CVR 独自のフェーズ後イベント（`PostUpdate`、`PostLateUpdate`、`PostFixedUpdate`）は、対応するフェーズで Unity と CVR の全スクリプトの処理が終わってから発火します。

## イベントの検出方法 [#how-detection-works]

CCK のビルドでは、`WasmBuildProcessor.ScanForUnityEvents` と `ScanForGameEvents` がそれぞれ列挙型 `UnityEvents` と `GameEvents` の値を順に確認し、同名のメソッドを探します。

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

上のコードは `WasmBuildProcessor`（`ScanForUnityEvents`、`ScanForGameEvents`）の実装からの抜粋です。メソッドの照合は名前だけで行われ、この制約はソースにも TODO として記載されています。公開メソッドと非公開メソッドのどちらも検出しますが、パラメーターの型までは照合しないため、名前が合っていてもパラメーターの定義が異なると、実行時に型の合わない引数が渡ることがあります。メソッドを定義するときは、以下に示すシグネチャに正確に合わせます。

ビルド時に検出したイベントは、ビヘイビアーごとに `WasmBehaviourInfo.definedEvents` にビットマスクとして保存されます。ゲームイベントについては、コンテンツのルートに属する全ビヘイビアーの `definedGameEvents` の和集合も `WasmVMAnchor.definedGameEvents` に保存されます。VM の初期化時には、`WasmVM.InitializeEvents` がその和集合に含まれる `WasmGameEvents` のデリゲートだけを購読します。Unity イベントについても、`WasmRuntimeBehaviour` が `BaseEventForwarder` コンポーネント（`OnAnimatorIKForwarder`、`OnRenderImageForwarder` など）を追加するのは、そのビヘイビアーが実装しているイベントに限られます。このため、使わないイベントの処理に実行時のコストはかかりません。

## Unity のライフサイクルイベント [#unity-lifecycle-events]

| イベント | シグネチャ | 補足 |
| --- | --- | --- |
| `Awake` | `void Awake()` | `Start` の前に実行されます。 |
| `Start` | `void Start()` | シリアライズされた状態を復元したあとに実行されます。 |
| `Update` | `void Update()` | 毎フレーム実行されます。 |
| `LateUpdate` | `void LateUpdate()` | アニメーションの処理後に実行されます。 |
| `FixedUpdate` | `void FixedUpdate()` | 物理演算のステップです。CVR では `Time.fixedDeltaTime` がディスプレイのリフレッシュレート（30〜144 Hz）に応じて変わります。実行頻度は変わりますが、各ステップの時間幅は一定です。 |
| `OnEnable` | `void OnEnable()` | ビヘイビアーが有効になったときに実行されます。 |
| `OnDisable` | `void OnDisable()` | ビヘイビアーが無効になったときに実行されます。 |
| `OnDestroy` | `void OnDestroy()` | 破棄処理の前に実行されます。 |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | 状態を記録する前に実行されます。 |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | 状態を復元したあとに実行されます。 |

### フェーズ後イベント [#post-phase-events]

| イベント | シグネチャ | 説明 |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Unity とシーンのすべての `Update` 呼び出しが終わったあとに実行されます。 |
| `PostLateUpdate` | `void PostLateUpdate()` | ローカルアバターの IK とネットワーク IK を含め、すべての `LateUpdate` 呼び出しが終わったあとに実行されます。プレイヤーの最終ポーズを取得するのに適しています。 |
| `PostFixedUpdate` | `void PostFixedUpdate()` | すべての `FixedUpdate` 呼び出しが終わったあとに実行されます。 |

CVR 独自のフェーズ後イベントを使うと、各フェーズのほかの処理がすべて終わった時点で WASM スクリプトを実行できます。シーンの追加読み込みが関わる場合の注意点は、[実行順序](#execution-order)で説明しています。

## 物理演算のイベント [#physics-events]

| イベント | シグネチャ | 補足 |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | 3D トリガーへの進入です。`other` は進入したコライダーです。 |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | トリガー内にいる間、毎フレーム実行されます。 |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | 2D 版です。 |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | 3D コライダー同士の衝突です。 |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | 2D 版です。 |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Character Controller の衝突です。 |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## レンダリングイベント [#rendering-events]

| イベント | シグネチャ |
| --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` |
| `OnBecameInvisible` | `void OnBecameInvisible()` |
| `OnPreCull` | `void OnPreCull()` |
| `OnPreRender` | `void OnPreRender()` |
| `OnPostRender` | `void OnPostRender()` |
| `OnRenderObject` | `void OnRenderObject()` |
| `OnWillRenderObject` | `void OnWillRenderObject()` |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` |

## マウスイベント [#mouse-events]

| イベント | シグネチャ |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

CCK はこれらのイベント名を認識しますが、現在のゲームビルドでは、デスクトップと VR のどちらでも、コンテンツ種別にかかわらず配信されません。Unity が `OnMouse*` メッセージを送るのは対応するメソッドを実装したコンポーネントに限られ、ゲーム側の `WasmScripting.WasmRuntimeBehaviour`（`Assembly-CSharp.dll`）には、該当するメソッドもイベントフォワーダーもありません。クリックを処理する方法の一つは、`CVRInput.InteractRight` と `CVRInput.GripRight` を読み取り、視点からレイキャストすることです。手順は[プロップのスクリプティングガイド](prop-scripting.md#raycasting-from-a-prop)で確認できます。もう一つは、`CVRInteractable` や UI の `Button` から `[ExternallyVisible]` を付けたメソッドを呼び出す方法です。この設定は [UnityEvent の参照先の付け替え](unity-events-rewiring.md)で説明しています。

## アニメーション・オーディオ・Transform のイベント [#animation-audio-and-transform-events]

| イベント | シグネチャ |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## プレイヤーイベント [#player-events]

トリガーや衝突のイベントは、スクリプトが属するコンテンツのルート内で、プレイヤーがトリガーを通過するかオブジェクトに衝突すると発火します。引数として渡されるのはプレイヤーだけなので、イベントからは該当するトリガーやコライダーを特定できません。特定する必要がある場合は、対象のトリガーを持つゲームオブジェクトで Unity の `OnTriggerEnter(Collider)` を使い、プレイヤーのコライダーだけを処理します。

| イベント | シグネチャ |
| --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` |

## プロップイベント [#prop-events]

プロップのトリガーや衝突のイベントでは、`Prop` のハンドルに加えて Unity の `Collider` または `Collision` が渡されるため、同じプロップがコンテンツ内の複数のトリガーに入っても、どのトリガーに入ったときのイベントかを判別できます。

| イベント | シグネチャ |
| --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision c)` |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision c)` |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision c)` |

## ポータルイベント [#portal-events]

| イベント | シグネチャ |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## ネットワーク通信のイベント [#networking-events]

| イベント | シグネチャ | 補足 |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | ゲームサーバー情報の更新（`GSInfoHandler.OnGSInfoUpdate`）でオーナーの変更が通知されると発火します。`CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` を経由して配信されます。変更時にしか発火せず、現在のゲームビルドでは `Networking.GetInstanceOwner()` が実際のプレイヤーを返さないため、最初の変更まではスクリプトからオーナーを特定できません。決定権を持つクライアントの選出や引き継ぎには使わないでください。[ネットワーク通信](networking.md#authority-patterns)では、最小のネットワーク ID を使う方法を紹介しています。 |
| `OnInputReady` | `void OnInputReady()` | 入力フレームごとに発火します。`CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` を経由して配信されます。配信前に、ホストが現在の `CVRInputStruct` をゲストメモリにコピーします。このイベント内で `CVRInput.Set*` を使って上書きした値がゲーム側に読み戻されるのは、ワールドの VM だけです。[CVR の入力](api/cvr-input.md)を参照してください。 |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | ワールドの VM（`gameObject.scene.buildIndex == -1`）だけで発火します。`CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)` を経由して配信されます。ほかのイベントがビヘイビアーのリストを受け取るのに対し、この呼び出しの引数は１つです。ゲスト側のディスパッチャーが、対応するメソッドを定義したすべてのビヘイビアーに配信します。 |

`OnReceiveMessage` を受け取るには、同名のメソッドを定義するだけでは検出されないため、スクリプトで明示的に購読します。

```csharp
void Start()
{
    Networking.OnReceiveMessage += HandleNetMessage;
}

void OnDestroy()
{
    Networking.OnReceiveMessage -= HandleNetMessage;
}

private void HandleNetMessage(Player sender, Span<byte> message)
{
    // parse and act
}
```

ホストは受信したペイロードをゲストのエクスポート `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` に渡し（`WasmVM.CallOnReceiveMessage`）、シムが上の例で使ったデリゲートを呼び出します。メッセージの送受信全体の流れは[ネットワーク通信](networking.md)で確認できます。

## 配信対象外のイベント [#explicitly-disallowed-events]

`OnServerInitialized()`、`OnConnectedToServer()`、`OnGUI()`、`OnApplicationQuit()`、`OnApplicationFocus(bool)`、`OnApplicationPause(bool)` は、`WasmScripting.WasmBehaviour` の `#if !CVR_SCRIPTING_ENVIRONMENT` 内に空のスタブとして定義されています。これらのメソッドを定義しても Unity でのコンパイルは通りますが、ゲームは実行時に対応するイベントを配信しないため、処理は呼び出されません。ライフサイクルに合わせて処理するには、`OnEnable`、`OnDisable`、`OnDestroy` を使います。

## 実行順序 [#execution-order]

### `[DefaultExecutionOrder]` [#defaultexecutionorder]

この属性では、Unity やほかの CVR システムに対して WASM スクリプトがいつ実行されるかは変わりません。ホストは更新フェーズごと、また VM 全体に配信するゲームイベントごとに、アクティブな全ビヘイビアーのハンドルを順序のない集合から取り出し、1 回の呼び出しにまとめて渡します。同じ VM 内でどのビヘイビアーが先に動くかは、参照ソースに含まれていないゲストランタイムが決めます。処理に順序が必要な場合は、この実行順序に依存せず、先に処理するビヘイビアーから次のビヘイビアーを呼び出します。

### フェーズ後イベントとシーンの追加読み込み [#post-phase-events-and-additive-scenes]

Unity は実行順序をシーン単位で管理するため、シーンを追加読み込みした場合は、先のシーンのフェーズを一通り処理してから次のシーンに進みます。

| 順序 | シーン | 実行される処理 |
| --- | --- | --- |
| 1 | ワールドのシーン（アクティブ） | `FixedUpdate`、`Update`、`LateUpdate` の順です。 |
| 2 | リモートアバター、プロップ、ポータルのシーン（追加読み込み） | `FixedUpdate`、`Update`、`LateUpdate` の順です。 |
| 3 | ローカルアバターと `CVRFrameDriver` | `FixedUpdate` は、購読順にすべての購読先へ `PostFixedUpdate` を配信します。`Update` では `PostUpdate`、`LateUpdate` では `PostLateUpdate` が発火します。 |

ローカルアバターの IK とネットワーク IK が両方とも適用されたプレイヤーの最終ポーズを取得できるのは、`PostLateUpdate` だけです。ほかのシーンが次のフレームで読み取る共有状態に書き込む場合も、フェーズ後イベントが適しています。

この順序を考慮する必要があるスクリプトは限られますが、処理結果が順序に左右される場合は、この節とあわせて [Unity マニュアルの実行順序](https://docs.unity3d.com/Manual/ExecutionOrder.html)も確認します。

## UI の UnityEvent から呼び出せるスクリプト定義イベント [#script-defined-events-reachable-from-unityevent-ui-bindings]

`WasmBehaviour` の公開メソッドは、`Button.onClick` や `Slider.onValueChanged` などの `UnityEvent` に、永続呼び出しの対象として登録できます。ビルド時にその参照先が `WasmRuntimeBehaviour.TriggerScriptEvent*(...)` に付け替えられ、実行時はそこからゲストのエクスポート `scripting_call_trigger_script_event*` が呼ばれます。処理の詳細は [UnityEvent の参照先の付け替え](unity-events-rewiring.md)で説明しています。呼び出し時に渡せる引数の型は次のとおりです。

| 型 | セッター | トリガー |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

永続呼び出しで引数を渡さない場合、ビルド後の呼び出しは `TriggerScriptEvent("Method")` になります。

## 実装の参照先 [#source]

| 参照元 | 内容 |
| --- | --- |
| `UnityEvents` | 47 個のフラグを持つ `[Flags]` 付きの long 型の列挙型です。Unity イベント１つにつき１ビットを使います。 |
| `GameEvents` | 22 個のフラグを持つ `[Flags]` 付きの long 型の列挙型です。CVR のゲームイベント１つにつき１ビットを使います。 |
| `ScriptEvent` | フラグを使わない `int` 型の列挙型で、値は `scripting_call_event` に渡されます。Unity イベントの ID は 0〜49、ゲームイベントの ID は 200〜221 です。 |
| `WasmRuntimeBehaviour` | VM に処理を中継する Unity の `MonoBehaviour` コールバックです。 |
| `WasmVM` | `InitializeEvents`、イベントごとの `Call*` メソッド、`CallGlobalOnPlayerEvent`、`CallOnReceiveMessage`、`CallOnWorldPermissionsChanged` があります。 |

`WasmScripting.Proxies` にある `*Forwarder` クラスは、9 つの Unity イベント（`OnAnimatorIK`、`OnAnimatorMove`、`OnAudioFilterRead`、`OnCollisionStay`、`OnParticleCollision`、`OnRenderImage`、`OnRenderObject`、`OnTriggerStay`、`OnWillRenderObject`）をエンジン側で中継するためのもので、`WasmRuntimeBehaviour` が必要に応じて追加します。

## 関連ページ [#related]

VM がイベントごとのエクスポートをどこで探すかは、[ランタイムのライフサイクル](runtime-lifecycle.md)で確認できます。イベントの種類を問わず、ハンドラー内でバインディングを呼び出すと `WasmAccessDeniedException` が発生することがあります。その理由は[権限とアクセス制御](permissions.md)で説明しています。UI からメソッドを呼び出す設定は [UnityEvent の参照先の付け替え](unity-events-rewiring.md)、イベント処理中の呼び出しにかかるコストは[パフォーマンス](performance.md)で確認できます。
