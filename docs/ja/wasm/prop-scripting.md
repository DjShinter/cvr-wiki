---
title: "プロップスクリプトの実装ガイド"
description: "CVR の WASM プロップスクリプトで使える API とその制約を示し、視点に合わせた照準、クリックの検出、レイキャスト、オーナー専用の処理、状態の同期の実装例を紹介します。"
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "ed310eb22145"
---

プロップスクリプトでは、プロップ用リンカーを通じて物理クエリ、`Camera.main`、`Player.GetViewPoint()`、`CVR.CVRInput`、`Networking` を使えます。入力を扱う際は、`UnityEngine.Input` で読み取ってもエラーが出ずに `0` や `false` が返り、ゲームから `OnMouse*` イベントも配信されない点に注意が必要です。狙う方向は `Camera.main` から求め、カメラが取得できなければ `GetViewPoint()` で補います。クリックは `CVRInput.InteractRight`（デスクトップではマウスの左ボタン）と `CVRInput.GripRight`（同じく右ボタン）で検出し、`WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` を満たす場合に限って処理します。

このページの内容はすべて、現行のゲームビルド（public-scripting 2026-12-08、ビルド 27217775、スクリプティング対応の安定版 2026.4.0）と CCK 4.0.3-Preview.2-WASM（WASM モジュール 0.0.86）で確認済みです。アバタースクリプトも同じプロップ用リンカーを使うので、表の「ワールド専用」列はアバターにも当てはまります。一方、現行ビルドではアバタースクリプトにオーナーコンテキストが割り当てられず、アクセスチェックを伴うメンバーはすべて例外をスローするため、「プロップで使える機能」列のほとんどはアバターでは動作しません。Unity のメンバーでアクセスチェックを伴わないのは `Debug.Log*`、`Object.ToString`、`Object.GetHashCode` だけです。CVR 側でアバタースクリプトから使えるのは、アクセスチェックのない CVR のゲッターと `Networking`、`WasmUtils.GetOwnerContext` に限られます（[権限](/wasm/permissions/)のアバターのオーナーに関する注意事項を参照）。

## スタブの戻り値とアクセス拒否時の例外 [#what-does-nothing-means]

`WasmScripting.BindingManager.BindProp` がプロップ用の公開 API を登録し、モジュールの起動前に `WasmScripting.WasmVM` がプロップ用リンカーに定義のないインポートを空のスタブで補います。スタブの戻り値はゼロで初期化されるため、型に応じて `0`、`false`、ゼロベクトル、空文字列が返り、オブジェクトを返す呼び出しでは生のハンドル値 `0` が返ります。ゲストが `null` と見なすのはハンドル `-1` だけなので、スタブから受け取ったオブジェクトは `null` と判定されず、そのオブジェクトを初めて使う呼び出しでエラーになります。スタブを呼び出した時点では例外もログも出ないため、プロップからワールド専用の機能を呼ぶと、何も起きないように見えます。

バインド済みのメンバーの呼び出しがアクセスチェックで拒否された場合は、スクリプト内で `WasmAccessDeniedException` が発生し、ホストが `Player.log` にエラーを記録します（[コンパイルエラーとデバッグ](/wasm/errors-and-debugging/)を参照）。

## プロップで使える API の一覧 [#capability-matrix-for-props]

表で「読み取り」と呼ぶゲッターや読み取り専用メソッドは、プレハブアセットを除くシーン内のどのオブジェクトにも使えます（スコープは `Self` または `ExternalContent`）。「書き込み」に当たるセッターや状態を変更するメソッドは、スクリプトが属するプロップ内のオブジェクトに限って使えます（スコープは `Self`）。個々のメンバーに付くバッジは、[型リファレンス](/wasm/api/types/)の各型のページで確認できます。

| 型 | プロップで使える機能 | ワールド専用（プロップではスタブ） | どこにもバインドされていない機能 |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | すべての物理クエリ（`Raycast`、`RaycastAll`、`RaycastNonAlloc`、`SphereCast*`、`BoxCast*`、`CapsuleCast*`、`Linecast`、`CheckSphere`、`CheckBox`、`CheckCapsule`、`OverlapSphere`、`OverlapBox`、`OverlapCapsule`、`ClosestPoint`、`ComputePenetration`、`GetIgnoreCollision`、`GetIgnoreLayerCollision`、`BakeMesh`）。`IgnoreCollision` は両方のコライダーが自分のプロップ内にある場合に使えます。`gravity` などの設定も読み取れます。 | `Physics.gravity` の設定 | `OverlapSphereNonAlloc`、`OverlapBoxNonAlloc`、`OverlapCapsuleNonAlloc`、`IgnoreLayerCollision`、`Simulate`、`SyncTransforms`（CCK モジュールに含まれていないため、使うとコンパイルに失敗します） |
| `UnityEngine.RaycastHit` | `point`、`normal`、`distance`、`collider`、`transform`、`rigidbody`、`articulationBody`、`triangleIndex`、`barycentricCoordinate`、`textureCoord`、`textureCoord2`、`lightmapCoord`。それぞれホスト呼び出しが発生します。 | | |
| `UnityEngine.Camera` | `Camera.main`、`Camera.current`、`Camera.allCameras`、すべてのゲッター、`ScreenPointToRay`、`ViewportPointToRay`、`WorldToScreenPoint` などの変換メソッド。セッターは自分のプロップ内のカメラにだけ使えます。 | `Render`、`RenderWithShader`、`RenderToCubemap`、`CopyFrom`、コマンドバッファー | `CVR.CVRCamera`（[CVR のカメラ](/wasm/api/cvr-camera/)を参照） |
| `UnityEngine.Transform`、`GameObject` | シーン内の任意のオブジェクトの読み取り（`position`、`rotation`、`forward`、`parent`、`Find`、`activeSelf`、`GetComponent`）。自分のプロップ内のオブジェクトへの書き込み（`position`、`SetActive`、`SetParent`）。 | `Object.Instantiate`、`GameObject.AddComponent`、`new GameObject()` | |
| コンストラクター | 値や補助オブジェクトの作成（`new MaterialPropertyBlock()`、`new Keyframe(...)`、`new AnimationCurve(...)`、`new Gradient()`、`new NavMeshPath()`）。ゲーム側の Unity 2022 の互換インポートにより、`new PhysicMaterial(...)` と引数が 8 個の `new Texture2D(...)` オーバーロードも使えます。 | `new Material(...)`、`new Mesh()`、それ以外のすべての `new Texture2D(...)`、`new RenderTexture(...)`、`new Texture3D(...)`、`new Cubemap(...)`、`new AnimationClip()`、`new GameObject()`。スタブに置き換えられたコンストラクターはハンドル `0` を持つオブジェクトを返します。null ではありませんが、実際のオブジェクトは参照していません。 | |
| `UnityEngine.Rigidbody` | シーン内の任意の剛体の読み取り。`velocity`、`drag`、`angularDrag` の呼び出しは、ゲーム側で Unity 6 の `linearVelocity`、`linearDamping`、`angularDamping` にそれぞれ渡されます。書き込みと `AddForce` は、スクリプトが属するプロップ内の剛体に使えます。 | | `linearVelocity`、`linearDamping` などの Unity 6 の名前（CCK モジュールに含まれていないため、使うとコンパイルに失敗します） |
| `UnityEngine.Animator` | シーン内の任意の Animator に対する `GetFloat`、`GetBool`、`GetInteger`。プロップ内の Animator に対する `SetFloat`、`SetBool`、`SetTrigger`。 | | |
| `UnityEngine.Input` | | すべてのメンバー。`0`、`false`、空文字列のいずれかを返します。 | |
| `CVR.CVRInput` | すべての読み取り（`InteractRight`、`GripRight`、`Movement`、`Look`、`GetButtonDown`、`WasButtonDown`）。注意事項は [CVR の入力](/wasm/api/cvr-input/)を参照してください。 | `Set*` メソッドが変更するのは自分のコピーだけです。 | |
| `CVR.Player`、`CVR.LocalPlayer` | `LocalPlayer.PlayerObject`、`GetViewPoint`、`GetVoicePoint`、`GetNetworkId`、`GetUsername`、`GetCurrentHeight`、`GetSpawnedProps`、`LocalPlayer.Respawn`、`LocalPlayer.CharacterController` | | `SetOriginPosition` と `SetOriginRotation` はバインドされていますが、`NotImplementedException` をスローします。 |
| `CVR.AvatarPoint` | 10 個のゲッターすべて（[CVR のホスト関数](/wasm/api/cvr-bindings/#avatarpoint)を参照） | | |
| `CVR.Prop` | `GetCurrentProp`、`GetSpawner`、`GetRootTransform`、`SetCollisionExcludeLayers`。`Destroy` はスポーンしたプレイヤーのクライアントでのみ使えます。 | | |
| `WasmScripting.Networking` | `SendMessage`、`OnReceiveMessage`、`WillMessageBeDropped`、`NetworkCloggedPercentage`、`Ping` | | |
| Unity のイベント | `Start`、`Update`、`FixedUpdate`、トリガーイベント、衝突イベント、`OnInputReady`、プレイヤーとプロップのイベント | | `OnMouseDown`、`OnMouseUp`、`OnMouseEnter` などの `OnMouse*` イベントは配信されません（[イベント](/wasm/events/#mouse-events)を参照）。 |
| `CVR.World`、`WorldSettings`、`WorldPermissions`、`FileStorage` | | すべてのメンバー | |

始点と方向を別々に渡す形式に加え、レイをまとめて渡す `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` オーバーロードも使えます。`Ray` と `RaycastHit` は通常の構造体で、値はリニアメモリを介してコピーされます。Unity で `QueryTriggerInteraction` を受け取るクエリはどれも WASM で同じ引数を受け取り、その値を変更せずに Unity 側へ渡します。

## プレイヤーの視点に合わせた照準 [#aim-from-the-players-view]

プロップから `Camera.main` を参照すると、ローカルプレイヤーの視界を描画するゲームのメインカメラを取得できます。ゲームもデスクトップのポインターの向きを `Camera.main` で決めており（`ABI_RC.Core.InteractionSystem.ControllerRay`）、デスクトップではカメラの正面がクロスヘアを通る方向と一致します。このカメラはスクリプトが属するプロップの外にあるため、スコープは `ExternalContent` です。`transform.position` と `transform.forward` は読み取れますが、カメラに値を書き込むと例外が発生します。

メインカメラを取得できない場合は、`LocalPlayer.PlayerObject.GetViewPoint()` を使います。取得した Transform はアバターの視点の位置にあり、頭のボーンを親に持つため、正面の向きも頭のボーンの回転に追従します。頭のボーンの上下方向の傾きとデスクトップのカメラの傾きが完全に一致するかどうかは、アバターと IK によって変わり、確認できていません。ヒューマノイドアバターを使用していない場合は、プレイヤーのルートの 1.6 m 上が視点となり、上下には傾かず、ルートと同じ前方を向きます。クロスヘアに狙いを合わせる必要がある場合は、`Camera.main` を使います。

```csharp
bool GetAim(out Vector3 origin, out Vector3 forward)
{
    Camera cam = Camera.main;
    if (cam != null)
    {
        Transform t = cam.transform;
        origin = t.position;
        forward = t.forward;
        return true;
    }
    Player me = LocalPlayer.PlayerObject;
    AvatarPoint view = me != null ? me.GetViewPoint() : null;
    if (view != null)
    {
        origin = view.GetPointPosition();
        forward = view.GetPointForward();
        return true;
    }
    origin = forward = Vector3.zero;
    return false;
}
```

## デスクトップと VR のクリック入力 [#read-clicks-on-desktop-and-in-vr]

デスクトップの既定の入力設定では、マウスの左ボタンに Interact、右ボタンに Grab が割り当てられています（`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` が `DesktopControls` のアクションを使用）。それぞれの入力は `CVRInput.InteractRight` と `CVRInput.GripRight`、および対応する `CVRButton.InteractRight` と `CVRButton.GripRight` のビットに反映されます。VR では、右手のコントローラーのトリガーとグリップが同じフィールドに対応します。ゲームは入力フレームごとに 1 回、プロップを含むすべての VM に `CVRInput` の値を書き込みます。

ボタンを押した瞬間は、スクリプトで現在と直前のフレームの入力状態を比較して検出します。現行の CCK モジュールでは、`WasPressedThisFrame` と `WasReleasedThisFrame` がどちらも状態の変化だけで true を返し、押したときと離したときを区別できないためです（[CVR の入力](/wasm/api/cvr-input/#caveats-in-module-0086)を参照）。

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` には、メニューが開いているか、プレイヤーが文字を入力中かを示すフラグがありません。メニュー操作のクリックをプロップ側で処理しないようにするには、プロップ内の `CVRParameterStream` で Animator に `IsAnyMenuOpen`、`ChatBoxIsTyping`、`GrippedObjectRight` を書き込み、スクリプト側で `Animator.GetFloat` を使って読み取ります。同じパラメーターストリームで `TriggerRightValue` と `GripRightValue` も書き込めます。ゲームはこれらの値を、`CVRInput.InteractRight` と `CVRInput.GripRight` に使うのと同じ入力マネージャーのフィールドから読み取ります。メニューにフォーカスがある間に、ゲーム自体がこれらの入力をゼロにするかどうかは確認できていません。

プロップで `UnityEngine.Input.GetMouseButton` を使っても、プロップ用リンカーは `Input` のメンバーを一切バインドしないため、常に `false` が返り、入力は取得できません。

## プロップからのレイキャスト [#raycasting-from-a-prop]

次のサンプルでは、ここまでの処理を組み合わせています。入力を処理するのは、プロップをスポーンしたプレイヤーのクライアントだけです。このクライアントでは視点からレイを飛ばし、ヒット先の階層をたどる前に、そのオブジェクトを読み取れるか確認します。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickPicker : WasmBehaviour
{
    public float range = 300f;
    private bool _isOwner;
    private bool _wasDown;

    void Start()
    {
        _isOwner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    void Update()
    {
        if (!_isOwner) return;
        bool down = CVRInput.GetButtonDown(CVRButton.InteractRight);
        if (down && !_wasDown) Pick();
        _wasDown = down;
    }

    void Pick()
    {
        if (!GetAim(out Vector3 origin, out Vector3 forward)) return;
        if (!Physics.Raycast(origin, forward, out RaycastHit hit, range, -1, QueryTriggerInteraction.Ignore))
            return;
        Collider c = hit.collider;
        if (!Readable(c)) return;
        bool mine = (WasmUtils.GetScopeContext(c) & CVRScriptScopeContext.Self) != 0;
        Debug.Log("[ClickPicker] hit " + c.gameObject.name + " at " + hit.point + (mine ? " (this prop)" : ""));
    }

    static bool Readable(Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

スコープの確認は、読み取れないオブジェクトにレイが当たった場合に備えるためのものです。現行のゲームビルドでは、プレイヤーや `ABI_INTERNAL_OBJECT` タグ付きのゲーム内部のオブジェクトも含め、シーンに存在するオブジェクトにはすべてスコープ `ExternalContent` が割り当てられるため、Transform を読み取れます（`WasmScripting.WasmAccessManager.GetWrappedObjectScope`）。一方、スコープが `None` のハンドル（プレハブアセット）に対する読み取りはすべて拒否されます。ヒットしたコライダーがその後に破棄されると、次にそのコライダーに対して呼び出しを行った時点で `WasmInvalidHandleException` が発生しますが、`GetScopeContext` はこの場合に `None` を返します。確認にかかるコストはホスト呼び出し 1 回分で、想定外のオブジェクトに当たっても入力処理の途中で例外が発生するのを防げます。書き込みにはスコープ `Self` が必要なので、ヒット先を移動したり有効状態を切り替えたりする前に、対応するビットが立っていることを確認します。

ゲーム側のスコープの列挙型には `GameInternal`（値は 4）も定義されていますが、現行のゲームビルドでこの値を割り当てる処理はなく、CCK モジュール側の同じ列挙型にもこの名前はありません。プロップの制作者から、レイキャストで当たったプレイヤーやゲームオブジェクトの Transform にアクセスするとエラーが出たという報告があります。現行ビルドでは読み取りでこのアクセスエラーは発生しないため、エラーが出る場合は、書き込みを行っていないか、対象がすでに破棄されていないかを確認します。

## オーナー専用の処理 [#owner-only-logic]

プロップスクリプトは、そのプロップを読み込んだすべてのクライアントで動作します。`WasmUtils.GetOwnerContext()` が `CVRScriptOwnerContext.Self` を返すのは、プロップをスポーンしたプレイヤーのクライアントだけで、ほかのクライアントでは `Other` が返ります。入力の読み取り、プロップの移動、更新権限を持つクライアントとしてのメッセージ送信は、判定結果が `Self` の場合に限って行います。`Prop.Destroy()` も `Other` のクライアントで呼び出すと拒否されます。アクセスチェックの全体像は[権限](/wasm/permissions/)で確認できます。

## 状態の同期と途中参加への対応 [#syncing-state-and-late-joiners]

ゲーム標準のプロップ同期はスクリプトのネットワーク通信とは独立しており、スクリプトに割り当てられた通信容量を消費しません。スクリプトだけでプロップのルートを動かしたときに、その移動が同期されるかどうかはコード上で確認できていません。プロップをスポーンしたプレイヤーのクライアントで `CVRParameterStream` も動かしていると同期されるという報告があります。この挙動を前提に実装する場合は、あらかじめインスタンス内で確認します。

選択結果やスコア、順番など、スクリプトが決めるほかの状態は、`Networking.SendMessage` で送るまで、そのクライアント内にとどまります。通信上限はプロップの VM ごとに設定されており、継続送信は 8 KB/s、バースト上限は 32 KB、キューの上限は 256 KB です。ホストは送信履歴を保持せず、後からプロップを読み込んだクライアントには、読み込み前に送られたメッセージが届きません。[サイコロ](/wasm/examples/prop/dice-roller/)のサンプルのように、後から読み込まれた側のスクリプトは `Start` で、プロップをスポーンしたプレイヤーのクライアントに現在の状態を問い合わせます。通信の仕様や、メッセージが通知なしで破棄される条件は、[ネットワーク通信](/wasm/networking/#props)で確認できます。

## 呼び出してもエラーが出ず、何も起きないのはなぜですか？ [#why-a-call-silently-does-nothing]

原因を絞り込むには、次の順に確認します。

1. ワールド専用の機能を呼び出していないか確認します（`Input`、`Physics.gravity` のセッター、`Instantiate`、`new Material(...)`、`FileStorage`）。プロップ用リンカーでは、これらの呼び出しはスタブで補われます。
2. 配信されないイベントを待っていないか確認します（`OnMouse*`）。
3. セッターの対象がプロップの外にないか確認します。スクリプトが属するプロップの外に書き込むと例外が発生するため、`Player.log` でエラーを確認します。
4. 通信上限に達してメッセージが破棄されていないか確認します（`Networking.WillMessageBeDropped` で送信前に確認できます）。
5. コードが、プロップをスポーンしたプレイヤーのクライアントで動作しているか確認します。ほかのプレイヤーのクライアントでは、オーナーの判定で処理が打ち切られます。

ビルド時の問題については、[トラブルシューティング](/wasm/troubleshooting/)に原因と対処がまとまっています。

## フレームごとの処理コスト [#cost-per-frame]

プロップの VM には、容量 500 ms の計算時間バケットから 1 回の呼び出しにつき 2～50 ms が割り当てられ、バケットには毎秒 50 ms が補充されます（[制限](/wasm/limits/)を参照）。Unity のメンバーは、`RaycastHit` の各ゲッターも含め、使うたびにホスト呼び出しが発生します。そのため、`hit.point` は一度だけ読み取り、ローカル変数に保存して使います。`Physics.OverlapSphere`、`OverlapBox`、`OverlapCapsule` は呼び出すたびに新しい配列を割り当てます。重なり判定に NonAlloc 版はないため、毎フレームの実行が不要であれば、タイマーで間隔を空けて実行します。1 フレームで多数のヒットを取得する場合は、バインドされている `RaycastNonAlloc`、`SphereCastNonAlloc`、`BoxCastNonAlloc`、`CapsuleCastNonAlloc` を使えます。

`Camera.main`、`LocalPlayer.PlayerObject`、視点はキャッシュして使い、1～2 秒ごとに取得し直します。プレイヤーがデスクトップと VR を切り替えた際に、メインカメラが変わることがあるためです。処理コストの全体像は[パフォーマンス](/wasm/performance/)で確認できます。

## 関連ページ [#related]

[プロップコンテキストのサンプル](/wasm/examples/prop/)では、プロップで推奨される実装と避けるべき実装を具体例で確認できます。個々のメンバーを調べるときは、すべてのメンバーを検索できる[バインディング一覧](/wasm/api/bindings-surface/)を使います。コーディングアシスタントに渡すための説明は、[AI を使ったスクリプトの作成](/wasm/ai-assisted-authoring/)にあります。
