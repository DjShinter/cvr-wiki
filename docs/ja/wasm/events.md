---
title: イベント
description: WasmBehaviour で扱える Unity、物理、レンダリング、CVR のゲームイベントと、発火しないイベント、実行順序を説明します。
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

WasmBehaviour に、列挙型 `UnityEvents` または `GameEvents` の値と同じ名前のインスタンスメソッドを定義すると、対応するイベントを受け取れます。ビルド時にリフレクションでメソッドを検出し、定義のないイベントはスクリプトに配信しません。Unity イベントのうち６つはスタブになっており、発火しません。CVR 独自のフェーズ後イベント（`PostUpdate`、`PostLateUpdate`、`PostFixedUpdate`）は、Unity と CVR のすべてのスクリプトが対応するフェーズの処理を終えたあとに実行されます。

## イベントの検出方法

CCK のビルド時に、`WasmBuildProcessor.ScanForUnityEvents` と `ScanForGameEvents` が列挙型 `UnityEvents` と `GameEvents` を調べ、それぞれの値と同じ名前のメソッドを探します。

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

このコードは `WasmBuildProcessor`（`ScanForUnityEvents`、`ScanForGameEvents`）のものです。名前だけで照合しており、ソースにも既知の TODO として記載されています。パブリックメソッドとプライベートメソッドのどちらも検出されますが、パラメーターの型は確認されません。名前が合っていてもパラメーターが異なると、実行時に型の合わない引数を渡されることがあります。以下に示すシグネチャをそのまま使ってください。

検出されたイベントのビットマスクは、各 `WasmBehaviourInfo.definedEvents` に保存されます。コンテンツのルートにある全ビヘイビアーの `definedGameEvents` をまとめたものは、`WasmVMAnchor.definedGameEvents` に保存されます。VM の初期化時に、`WasmVM.InitializeEvents` はその集合に含まれる `WasmGameEvents` のデリゲートだけを購読します。`WasmRuntimeBehaviour` が `BaseEventForwarder` コンポーネント（`OnAnimatorIKForwarder`、`OnRenderImageForwarder` など）を追加するのも、そのビヘイビアーが実装している Unity イベントに限られます。使わないイベントには実行時のコストがかかりません。

## Unity のライフサイクルイベント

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

### フェーズ後イベント

| イベント | シグネチャ | 説明 |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Unity とシーンのすべての `Update` 呼び出しが終わったあとに実行されます。 |
| `PostLateUpdate` | `void PostLateUpdate()` | ローカルアバターの IK とネットワーク IK を含め、すべての `LateUpdate` 呼び出しが終わったあとに実行されます。プレイヤーの最終ポーズを取得するのに適しています。 |
| `PostFixedUpdate` | `void PostFixedUpdate()` | すべての `FixedUpdate` 呼び出しが終わったあとに実行されます。 |

これらは CVR 独自のイベントです。各フェーズでほかの処理が終わってから WASM スクリプトを動かしたいときに使います。シーンを追加読み込みする場合の注意点は、[実行順序](#execution-order)を参照してください。

## 物理イベント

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

## レンダリングイベント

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

## マウスイベント

| イベント | シグネチャ |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

CCK はこれらの名前を認識しますが、現在のゲームビルドでは、デスクトップでも VR でも、コンテンツ種別を問わず配信されません。Unity が `OnMouse*` メッセージを送るのは、対応するメソッドを実装しているコンポーネントだけです。ゲームの `WasmScripting.WasmRuntimeBehaviour`（`Assembly-CSharp.dll`）は、いずれのメソッドも実装しておらず、対応するイベントフォワーダーもありません。クリックを処理するには、`CVRInput.InteractRight` と `CVRInput.GripRight` を読み取り、視点からレイを飛ばしてください（手順は[プロップのスクリプティングガイド](prop-scripting.md#raycasting-from-a-prop)を参照）。`CVRInteractable` や UI の `Button` から `[ExternallyVisible]` メソッドを呼ぶ方法もあります（[Unity イベントの参照先の付け替え](unity-events-rewiring.md)を参照）。

## アニメーション、オーディオ、Transform のイベント

| イベント | シグネチャ |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## プレイヤーイベント

このスクリプトのコンテンツのルート内で、いずれかのプレイヤーがトリガーを通過したり、オブジェクトに衝突したりすると発火します。引数は１つだけなので、どのトリガーやコライダーが関わったかはイベントからは分かりません。判別が必要なときは、対象のトリガーのゲームオブジェクトで Unity の `OnTriggerEnter(Collider)` を使い、プレイヤーのコライダーだけを拾うようにしてください。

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

## プロップイベント

プロップイベントでは、`Prop` のハンドルに加えて、Unity の `Collider` または `Collision` が渡されます。１つのプロップがコンテンツ内の複数のトリガーに入る場合でも、どのトリガーに入ったかを判別できます。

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

## ポータルイベント

| イベント | シグネチャ |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## ネットワーク通信のイベント

| イベント | シグネチャ | 補足 |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | ゲームサーバー情報の更新（`GSInfoHandler.OnGSInfoUpdate`）でオーナーの変更が通知されると発火します。`CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` を経由して配信されます。変更時にしか発火せず、現在のゲームビルドでは `Networking.GetInstanceOwner()` が実際のプレイヤーを返さないため、最初の変更まではスクリプトからオーナーを特定できません。決定権を持つクライアントの選出や引き継ぎには使わないでください。[ネットワーク通信](networking.md#authority-patterns)では、最小のネットワーク ID を使う方法を紹介しています。 |
| `OnInputReady` | `void OnInputReady()` | 入力フレームごとに発火します。`CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` を経由して配信されます。配信前に、ホストが現在の `CVRInputStruct` をゲストメモリにコピーします。このイベント内で `CVRInput.Set*` を使って上書きした値がゲーム側に読み戻されるのは、ワールドの VM だけです。[CVR の入力](api/cvr-input.md)を参照してください。 |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | ワールドの VM（`gameObject.scene.buildIndex == -1`）だけで発火します。`CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)` を経由して配信されます。ほかのイベントがビヘイビアーのリストを受け取るのに対し、この呼び出しの引数は１つです。ゲスト側のディスパッチャーが、対応するメソッドを定義したすべてのビヘイビアーに配信します。 |

`OnReceiveMessage` は名前から検出されないため、スクリプトで明示的に購読してください。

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

ホストは受信したペイロードをゲストのエクスポート `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` に渡します（`WasmVM.CallOnReceiveMessage`）。シムは受け取った呼び出しを上のデリゲートに中継します。詳しくは[ネットワーク通信](networking.md)を参照してください。

## 明示的に無効化されているイベント

`OnServerInitialized()`、`OnConnectedToServer()`、`OnGUI()`、`OnApplicationQuit()`、`OnApplicationFocus(bool)`、`OnApplicationPause(bool)` は、`WasmScripting.WasmBehaviour` の `#if !CVR_SCRIPTING_ENVIRONMENT` 内にある空のスタブです。Unity ではコンパイルできますが、実行時に配信されないため、定義しても何も起こりません。ライフサイクルに合わせて処理を実行するには、`OnEnable`、`OnDisable`、`OnDestroy` を使ってください。

## 実行順序

### `[DefaultExecutionOrder]`

この属性を付けても、Unity やほかの CVR システムに対するスクリプトの実行順序は変わりません。ホストは更新の各フェーズと VM 全体に配信する各ゲームイベントを、それぞれ１回の呼び出しで送ります。呼び出しには、順序を持たない集合から取得した、アクティブな全ビヘイビアーのハンドルが含まれます。同じ VM 内でのビヘイビアー間の実行順序は、参照ソースに含まれていないゲストランタイムに委ねられます。処理に順序が必要なら、先に動くべきビヘイビアーから次のビヘイビアーを呼び出してください。

### フェーズ後イベントと追加読み込みしたシーン

Unity はシーンごとに実行順序を処理します。シーンを追加読み込みすると、あるシーンのフェーズがすべて終わってから次のシーンの処理が始まります。

| 順序 | シーン | 実行される処理 |
| --- | --- | --- |
| 1 | ワールドのシーン（アクティブ） | `FixedUpdate`、`Update`、`LateUpdate` の順です。 |
| 2 | リモートアバター、プロップ、ポータルのシーン（追加読み込み） | `FixedUpdate`、`Update`、`LateUpdate` の順です。 |
| 3 | ローカルアバターと `CVRFrameDriver` | `FixedUpdate` は、購読順にすべての購読先へ `PostFixedUpdate` を配信します。`Update` では `PostUpdate`、`LateUpdate` では `PostLateUpdate` が発火します。 |

ローカルアバターの IK とネットワーク IK の両方が適用されたあとのプレイヤーのポーズを取得できるのは、`PostLateUpdate` だけです。ほかのシーンが次のフレームで読む共有状態に書き込む場合も、フェーズ後イベントを使ってください。

ほとんどのスクリプトでは、この順序を意識する必要はありません。順序が処理に影響する場合は、この節とあわせて [Unity の実行順序のドキュメント](https://docs.unity3d.com/Manual/ExecutionOrder.html)を参照してください。

## UI の UnityEvent から呼べるスクリプト定義イベント

`WasmBehaviour` のパブリックメソッドは、`Button.onClick` や `Slider.onValueChanged` など、Unity の `UnityEvent` の永続呼び出しの対象にできます。ビルド時に永続呼び出しの参照先が `WasmRuntimeBehaviour.TriggerScriptEvent*(...)` に付け替えられ、そこからエクスポートされた `scripting_call_trigger_script_event*` が呼ばれます（詳しくは [Unity イベントの参照先の付け替え](unity-events-rewiring.md)を参照）。対応する引数の型は以下のとおりです。

| 型 | セッター | トリガー |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

引数のない永続呼び出しは `TriggerScriptEvent("Method")` に置き換わります。

## 参照元

| 参照元 | 内容 |
| --- | --- |
| `UnityEvents` | 47 個のフラグを持つ `[Flags]` 付きの long 型の列挙型です。Unity イベント１つにつき１ビットを使います。 |
| `GameEvents` | 22 個のフラグを持つ `[Flags]` 付きの long 型の列挙型です。CVR のゲームイベント１つにつき１ビットを使います。 |
| `ScriptEvent` | フラグを使わない `int` 型の列挙型で、値は `scripting_call_event` に渡されます。Unity イベントの ID は 0〜49、ゲームイベントの ID は 200〜221 です。 |
| `WasmRuntimeBehaviour` | VM に処理を中継する Unity の `MonoBehaviour` コールバックです。 |
| `WasmVM` | `InitializeEvents`、イベントごとの `Call*` メソッド、`CallGlobalOnPlayerEvent`、`CallOnReceiveMessage`、`CallOnWorldPermissionsChanged` があります。 |

`WasmScripting.Proxies` の `*Forwarder` クラスは、９つの Unity イベント（`OnAnimatorIK`、`OnAnimatorMove`、`OnAudioFilterRead`、`OnCollisionStay`、`OnParticleCollision`、`OnRenderImage`、`OnRenderObject`、`OnTriggerStay`、`OnWillRenderObject`）をエンジン側で中継します。`WasmRuntimeBehaviour` は必要なものだけを追加します。

## 関連ページ

[ランタイムのライフサイクル](runtime-lifecycle.md)では、VM が各イベントのエクスポートをどこで探すかを説明しています。[権限](permissions.md)では、どのイベントの処理中でも、バインディングの呼び出しによって `WasmAccessDeniedException` が発生し得る理由を説明しています。UI からスクリプトのメソッドを呼び出す方法は [Unity イベントの参照先の付け替え](unity-events-rewiring.md)、イベント内での呼び出しにかかるコストは[パフォーマンス](performance.md)を参照してください。
