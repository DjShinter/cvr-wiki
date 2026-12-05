---
title: "プロップのスクリプティングガイド"
description: "CVR の WASM プロップスクリプトで呼び出せる API と、プレイヤーの視点から狙う方法、クリックの読み取り、レイキャスト、オーナー専用の処理、同期の実装例を紹介します。"
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "3d8b09ce8629"
---

プロップスクリプトはプロップ用リンカーを使い、物理クエリ、`Camera.main`、`Player.GetViewPoint()`、`CVR.CVRInput`、`Networking` を利用できます。つまずきやすいのは入力です。`UnityEngine.Input` の読み取りはエラーを出さずに `0` や `false` を返し、ゲームは `OnMouse*` イベントをスクリプトに配信しません。狙いを定めるには `Camera.main` を使い、取得できなければ `GetViewPoint()` を使います。クリックは `CVRInput.InteractRight`（デスクトップではマウスの左ボタン）と `CVRInput.GripRight`（マウスの右ボタン）で読み取り、`WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` の場合だけ入力を処理してください。

このページの内容は、現行のゲームビルド（public-scripting 2026-11-28、ビルド 27001621）と CCK 4.0.3-Preview.2-WASM（WASM モジュール 0.0.86）で確認しています。アバタースクリプトも同じプロップ用リンカーを使うため、表の「ワールド専用」列はアバターにも当てはまります。ただし、現行ビルドではアバタースクリプトにオーナーコンテキストがなく、アクセスチェックのあるメンバーはすべて例外をスローします。そのため、「プロップで使える機能」列のほとんどはアバターでは動きません。Unity のメンバーでアクセスチェックがないのは、`Debug.Log*`、`Object.ToString`、`Object.GetHashCode` だけです。CVR 側でアバターから使えるのは、アクセスチェックのない CVR のゲッターと `Networking`、`WasmUtils.GetOwnerContext` だけです（[権限](/wasm/permissions/)のアバターのオーナーに関する注意事項を参照）。

## 「何も起きない」とは

`WasmScripting.BindingManager.BindProp` がプロップ用の公開 API を登録します。モジュールが起動する前に、`WasmScripting.WasmVM` はプロップ用リンカーに定義がないインポートを空のスタブで補います。スタブはゼロで初期化された結果を返します。具体的には `0`、`false`、ゼロベクトル、空文字列、またはオブジェクトを返す呼び出しなら生のハンドル `0` です。ゲストが `null` として扱うのはハンドル `-1` だけなので、スタブが返したオブジェクトは `null` にならず、そのオブジェクトを使う最初の呼び出しでエラーになります。スタブ自体は例外もログも出さないため、プロップからワールド専用の機能を呼ぶと、何も起きなかったように見えます。

バインド済みのメンバーでも、アクセスチェックで拒否されると、スクリプト内で `WasmAccessDeniedException` が発生し、ホストが `Player.log` にエラーを記録します（[コンパイルエラーとデバッグ](/wasm/errors-and-debugging/)を参照）。

## プロップで使える API の一覧

表の「読み取り」は、ゲッターと読み取り専用メソッドを指します。プレハブアセットを除き、シーン内のどのオブジェクトでも対象にできます（スコープは `Self` または `ExternalContent`）。「書き込み」は、セッターと状態を変更するメソッドを指します。対象にできるのは自分のプロップ内のオブジェクトだけです（スコープは `Self`）。メンバーごとのバッジは、[型リファレンス](/wasm/api/types/)の各型のページで確認できます。

| 型 | プロップで使える機能 | ワールド専用（プロップではスタブ） | どこにもバインドされていない機能 |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | すべての物理クエリ（`Raycast`、`RaycastAll`、`RaycastNonAlloc`、`SphereCast*`、`BoxCast*`、`CapsuleCast*`、`Linecast`、`CheckSphere`、`CheckBox`、`CheckCapsule`、`OverlapSphere`、`OverlapBox`、`OverlapCapsule`、`ClosestPoint`、`ComputePenetration`、`GetIgnoreCollision`、`GetIgnoreLayerCollision`、`BakeMesh`）。`IgnoreCollision` は両方のコライダーが自分のプロップ内にある場合に使えます。`gravity` などの設定も読み取れます。 | `Physics.gravity` の設定 | `OverlapSphereNonAlloc`、`OverlapBoxNonAlloc`、`OverlapCapsuleNonAlloc`、`IgnoreLayerCollision`、`Simulate`、`SyncTransforms`（CCK モジュールに含まれていないため、使うとコンパイルに失敗します） |
| `UnityEngine.RaycastHit` | `point`、`normal`、`distance`、`collider`、`transform`、`rigidbody`、`articulationBody`、`triangleIndex`、`barycentricCoordinate`、`textureCoord`、`textureCoord2`、`lightmapCoord`。それぞれホスト呼び出しが発生します。 | | |
| `UnityEngine.Camera` | `Camera.main`、`Camera.current`、`Camera.allCameras`、すべてのゲッター、`ScreenPointToRay`、`ViewportPointToRay`、`WorldToScreenPoint` などの変換メソッド。セッターは自分のプロップ内のカメラにだけ使えます。 | `Render`、`RenderWithShader`、`RenderToCubemap`、`CopyFrom`、コマンドバッファー | `CVR.CVRCamera`（[CVR のカメラ](/wasm/api/cvr-camera/)を参照） |
| `UnityEngine.Transform`、`GameObject` | シーン内の任意のオブジェクトの読み取り（`position`、`rotation`、`forward`、`parent`、`Find`、`activeSelf`、`GetComponent`）。自分のプロップ内のオブジェクトへの書き込み（`position`、`SetActive`、`SetParent`）。 | `Object.Instantiate`、`GameObject.AddComponent`、`new GameObject()` | |
| コンストラクター | 値や補助オブジェクトの作成（`new MaterialPropertyBlock()`、`new Keyframe(...)`、`new AnimationCurve(...)`、`new Gradient()`、`new NavMeshPath()`） | `new Material(...)`、`new Mesh()`、すべての `new Texture2D(...)`、`new PhysicMaterial(...)`（現在はどこにもバインドされていません）、`new RenderTexture(...)`、`new Texture3D(...)`、`new Cubemap(...)`、`new AnimationClip()`、`new GameObject()`。スタブに置き換えられたコンストラクターはハンドル `0` を持つオブジェクトを返します。null ではありませんが、実際のオブジェクトは参照していません。 | |
| `UnityEngine.Animator` | シーン内の任意の Animator に対する `GetFloat`、`GetBool`、`GetInteger`。プロップ内の Animator に対する `SetFloat`、`SetBool`、`SetTrigger`。 | | |
| `UnityEngine.Input` | | すべてのメンバー。`0`、`false`、空文字列のいずれかを返します。 | |
| `CVR.CVRInput` | すべての読み取り（`InteractRight`、`GripRight`、`Movement`、`Look`、`GetButtonDown`、`WasButtonDown`）。注意事項は [CVR の入力](/wasm/api/cvr-input/)を参照してください。 | `Set*` メソッドが変更するのは自分のコピーだけです。 | |
| `CVR.Player`、`CVR.LocalPlayer` | `LocalPlayer.PlayerObject`、`GetViewPoint`、`GetVoicePoint`、`GetNetworkId`、`GetUsername`、`GetCurrentHeight`、`GetSpawnedProps`、`LocalPlayer.Respawn`、`LocalPlayer.CharacterController` | | `SetOriginPosition` と `SetOriginRotation` はバインドされていますが、`NotImplementedException` をスローします。 |
| `CVR.AvatarPoint` | 10 個のゲッターすべて（[CVR のホスト関数](/wasm/api/cvr-bindings/#avatarpoint)を参照） | | |
| `CVR.Prop` | `GetCurrentProp`、`GetSpawner`、`GetRootTransform`、`SetCollisionExcludeLayers`。`Destroy` はスポーンしたプレイヤーのクライアントでのみ使えます。 | | |
| `WasmScripting.Networking` | `SendMessage`、`OnReceiveMessage`、`WillMessageBeDropped`、`NetworkCloggedPercentage`、`Ping` | | |
| Unity のイベント | `Start`、`Update`、`FixedUpdate`、トリガーイベント、衝突イベント、`OnInputReady`、プレイヤーとプロップのイベント | | `OnMouseDown`、`OnMouseUp`、`OnMouseEnter` などの `OnMouse*` イベントは配信されません（[イベント](/wasm/events/#mouse-events)を参照）。 |
| `CVR.World`、`WorldSettings`、`WorldPermissions`、`FileStorage` | | すべてのメンバー | |

レイを受け取るオーバーロードも使えます。`Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` と、始点と方向を別々に渡す形式の両方があります。`Ray` と `RaycastHit` は通常の構造体で、リニアメモリを介してコピーされます。Unity で `QueryTriggerInteraction` を受け取るクエリは、WASM でも同じ引数を取り、値をそのまま渡します。

## プレイヤーの視点から狙う

プロップで使える `Camera.main` は、ローカルプレイヤーの視界を描画するゲームのメインカメラを返します。ゲーム自体もデスクトップでポインターの向きを決めるのに `Camera.main` を使っており（`ABI_RC.Core.InteractionSystem.ControllerRay`）、カメラの前方ベクトルはクロスヘアを通ります。カメラは自分のプロップの外にあり、スコープは `ExternalContent` です。`transform.position` と `transform.forward` は読み取れますが、カメラに値を書き込むと例外が発生します。

代わりに使えるのが `LocalPlayer.PlayerObject.GetViewPoint()` です。これはアバターの視点の位置にある Transform で、頭のボーンの子になっているため、前方ベクトルも頭のボーンに合わせて回転します。頭のボーンの上下の角度がデスクトップのカメラと完全に一致するかは、アバターと IK に依存し、確認されていません。ヒューマノイドアバターを使っていない場合、視点はプレイヤーのルートから 1.6 m 上になり、上下に傾かずルートの前方を向きます。クロスヘアと狙いを一致させる必要がある場合は、`Camera.main` を使ってください。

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

## デスクトップと VR でクリックを読み取る

デスクトップの既定の操作割り当てでは、マウスの左ボタンが Interact、右ボタンが Grab です（`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`。アクションは `DesktopControls` で定義されています）。この入力は `CVRInput.InteractRight` と `CVRInput.GripRight`、および `CVRButton.InteractRight` と `CVRButton.GripRight` のビットに反映されます。VR では、右コントローラーのトリガーとグリップが同じフィールドに対応します。`CVRInput` は入力フレームごとに 1 回、プロップを含むすべての VM に書き込まれます。

押した瞬間を検出するには、現在のフレームと直前のフレームを比較してください。現行の CCK モジュールでは、`WasPressedThisFrame` と `WasReleasedThisFrame` はどちらも入力状態が変わると true を返すため、押したのか離したのかを区別できません（[CVR の入力](/wasm/api/cvr-input/#caveats-in-module-0086)を参照）。

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` には、メニューが開いているか、ユーザーが入力中かを示すフラグがありません。メニュー操作のクリックを無視したい場合は、プロップ内の `CVRParameterStream` から Animator に `IsAnyMenuOpen`、`ChatBoxIsTyping`、`GrippedObjectRight` を書き込み、スクリプトから `Animator.GetFloat` で読み取ってください。同じパラメーターストリームで `TriggerRightValue` と `GripRightValue` も書き込めます。これらの値と `CVRInput.InteractRight`、`CVRInput.GripRight` は、ゲームが入力マネージャーの同じフィールドから読み取ります。メニューにフォーカスがある間にゲーム側でこれらの入力がゼロになるかは、確認されていません。

プロップでは `UnityEngine.Input.GetMouseButton` で入力を取得できません。プロップ用リンカーは `Input` のメンバーを一切バインドしないため、常に `false` を返します。

## プロップからレイを飛ばす

ここまでの処理を組み合わせたサンプルです。入力を処理するのは、プロップをスポーンしたプレイヤーのクライアントだけです。視点からレイを飛ばし、ヒットしたオブジェクトの階層をたどる前に、そのオブジェクトを読み取れるか確認します。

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

スコープを確認しておくと、ヒット先が想定外でも処理できます。現行のゲームビルドでは、プレイヤーや `ABI_INTERNAL_OBJECT` タグが付いたゲーム内部のオブジェクトも含め、シーン内に実在するすべてのオブジェクトにスコープ `ExternalContent` が割り当てられます（`WasmScripting.WasmAccessManager.GetWrappedObjectScope`）。そのため、Transform を読み取れます。スコープが `None` のハンドル（プレハブアセット）は、どの読み取りでも拒否されます。ヒット後にコライダーが破棄されると、そのコライダーに対する次の呼び出しで `WasmInvalidHandleException` が発生します。`GetScopeContext` はそのコライダーに対して `None` を返します。この確認にはホスト呼び出しが 1 回必要ですが、想定外のオブジェクトに当たっても入力処理の途中で例外を起こさずに済みます。書き込みにはスコープ `Self` が必要なので、ヒット先を動かしたり有効状態を切り替えたりする前に、そのビットを確認してください。

ゲーム側のスコープの列挙型には `GameInternal`（値は 4）もあります。ただし、現行のゲームビルドでこの値を割り当てる処理はなく、CCK モジュール側の列挙型にもこの名前はありません。レイキャストで当たったプレイヤーやゲームオブジェクトの Transform にアクセスしたときに、エラーが出たという報告があります。現行ビルドでは読み取りでこのエラーは発生しないため、エラーが出たら、書き込みを行っていなかったか、対象がすでに破棄されていなかったかを確認してください。

## オーナー専用の処理

プロップスクリプトは、そのプロップを読み込んでいるすべてのクライアントで実行されます。`WasmUtils.GetOwnerContext()` は、スポーンしたプレイヤーのクライアントでは `CVRScriptOwnerContext.Self` を返し、それ以外では `Other` を返します。入力の読み取り、プロップの移動、更新権限を持つクライアントからのメッセージ送信は、`Self` の場合だけ行ってください。`Prop.Destroy()` は `Other` のクライアントでは拒否されます。すべてのチェックは [権限](/wasm/permissions/)で確認できます。

## 状態の同期と途中参加への対応

ゲーム標準のプロップ同期はスクリプトのネットワーク通信とは別の仕組みで、スクリプトの通信容量を消費しません。スクリプトだけがルートを動かした場合に、その移動が同期されるかはコード上では確認できていません。スポーンしたプレイヤー側でプロップの `CVRParameterStream` も動作させると同期されるという報告があるので、その挙動を前提にする前にインスタンス内で試してください。

選択結果、スコア、順番など、スクリプトが決めたほかの状態は、`Networking.SendMessage` で送信するまでローカルに留まります。通信上限はプロップの VM ごとにあり、継続送信は 8 KB/s、バースト上限は 32 KB、キューの上限は 256 KB です。ホストは送信履歴を保持しないため、後からプロップを読み込んだクライアントには過去のメッセージが届きません。[サイコロ](/wasm/examples/prop/dice-roller/)のサンプルのように、後から読み込まれたプロップでは `Start` で、スポーンしたプレイヤーのクライアントに現在の状態を問い合わせてください。詳しい仕様や、通知なしでメッセージが破棄される条件は、[ネットワーク通信](/wasm/networking/#props)を参照してください。

## 呼び出しても何も起きないとき

よくある原因を、次の順に確認してください。

1. ワールド専用の呼び出しで、プロップ用リンカーがスタブに置き換えています（`Input`、`Physics.gravity` のセッター、`Instantiate`、`new Material(...)`、`FileStorage`）。
2. イベントが配信されていません（`OnMouse*`）。
3. セッターの対象が自分のプロップの外にあります。この場合は例外が発生するので、`Player.log` を確認してください。
4. 通信上限に達し、メッセージが破棄されています（`Networking.WillMessageBeDropped` で送信前に確認できます）。
5. スポーンしたプレイヤー以外のクライアントでコードが実行され、オーナーの判定で処理を抜けています。

ビルド時の問題は、[トラブルシューティング](/wasm/troubleshooting/)を参照してください。

## フレームごとの処理コスト

プロップの VM には、容量 500 ms の計算時間バケットから、呼び出しごとに 2～50 ms が割り当てられます。バケットには毎秒 50 ms が補充されます（[制限](/wasm/limits/)を参照）。`RaycastHit` の各ゲッターを含め、Unity のメンバーにはすべてホスト呼び出しが伴います。`hit.point` は一度だけ読み取り、ローカル変数に入れて使ってください。`Physics.OverlapSphere`、`OverlapBox`、`OverlapCapsule` は呼び出すたびに新しい配列を割り当てます。重なり判定には NonAlloc 版がないので、可能であれば毎フレームの代わりにタイマーで間隔を空けて実行してください。1 フレームで多数のヒットを取得する必要がある場合は、バインド済みの `RaycastNonAlloc`、`SphereCastNonAlloc`、`BoxCastNonAlloc`、`CapsuleCastNonAlloc` が使えます。

`Camera.main`、`LocalPlayer.PlayerObject`、視点はキャッシュし、1～2 秒ごとに取得し直してください。プレイヤーがデスクトップと VR を切り替えると、メインカメラが変わることがあるためです。処理コストの詳細は [パフォーマンス](/wasm/performance/)を参照してください。

## 関連ページ

[プロップコンテキストのサンプル](/wasm/examples/prop/)では、プロップで使える実装と避けるべき実装をサンプル付きで確認できます。[バインディング一覧](/wasm/api/bindings-surface/)では、すべてのメンバーを検索できます。[AI を使ったスクリプトの作成](/wasm/ai-assisted-authoring/)には、コーディングアシスタントに渡すための説明があります。
