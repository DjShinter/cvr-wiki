---
title: "プロップのスクリプティングガイド"
description: "WASM プロップスクリプトの機能、オーナー、スポーンしたプレイヤーの退出時の動作、照準、クリック、レイキャスト、同期の実装例を解説します。"
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "dadb70bfd1c1"
---

プロップスクリプトは、スポーンしたプレイヤーに限らず、プロップを読み込んでスクリプトの実行を許可したすべてのクライアント（既定ではスポーンしたプレイヤーとそのフレンド）で動作します。物理クエリ、`Camera.main`、プレイヤーの視点、`CVRInput`、`Networking` が使え、プロップ内のオブジェクトを変更できます。特に注意が必要なのは入力です。`UnityEngine.Input` で値を読み取ってもエラーは発生せず、`0` または `false` が返り、ゲームからスクリプトに `OnMouse*` イベントが配信されることもありません。照準には `Camera.main` を使い、取得できない場合は `GetViewPoint()` を使います。クリック入力は `CVRInput.InteractRight`（デスクトップではマウスの左ボタン）と `CVRInput.GripRight`（右ボタン）から読み取り、スポーンしたプレイヤーのクライアント上の複製でのみ処理します。

このページの内容はすべて、現行のゲームビルド（public-scripting 2027-01-01、ビルド 27823568）と CCK 4.0.3-Preview.2-WASM（WASM モジュール 0.0.86）で確認済みです。アバタースクリプトからもプロップと同じ機能を呼び出せますが、現行のゲームビルドではアバタースクリプトにオーナーが割り当てられないため、Unity のほぼすべての呼び出しで例外が発生します。動作するのは `Debug.Log*`、`Object.ToString`、`Object.GetHashCode` のほか、CVR のゲッター、`Networking`、`WasmUtils.GetOwnerContext` のみです（[権限](/wasm/permissions/)を参照）。

## プロップのオーナー [#who-owns-a-prop]

`WasmUtils.GetOwnerContext()` で、各複製がどの立場のクライアントで動作しているかを判定できます。

| 複製 | `GetOwnerContext()` | できること |
| --- | --- | --- |
| スポーンしたプレイヤーのクライアント | `CVRScriptOwnerContext.Self` | 以下で説明するすべての機能に加え、`Prop.Destroy()` などのオーナー限定の呼び出し。 |
| ほかのすべてのクライアント | `CVRScriptOwnerContext.Other` | 各クライアント上のプロップの複製に対する読み取りと書き込みは同様に可能。オーナー限定の呼び出しでは `requires Self owner context, this script runs as Other` という例外が発生します。 |

すべての複製で `Start` や `Update` などが実行され、それぞれのプロップ内のオブジェクトを移動したり、アクティブ状態を切り替えたりできます。ゲーム標準のプロップ同期や `Networking` で送信しない限り、その変更は実行したクライアントにとどまります。そのため、入力の読み取り、共有状態の変更、更新権限を持つクライアントからのメッセージ送信は、スポーンしたプレイヤーの複製でのみ行い、ほかの複製は受信した内容に従って処理します。`Prop.GetCurrentProp().GetSpawner()` はスポーンしたプレイヤーを `Player` として返すため、ほかの複製ではこの値をメッセージの送信者と比較します。

オーナーは複製の読み込み時に決まり、実行中に変わることはありません。スポーンしたプレイヤーが退出した場合は、この点に注意が必要です。

## スポーンしたプレイヤーが退出した場合 [#when-the-spawner-leaves]

サーバーから指示を受けると、ゲームはプレイヤーのプロップを削除します。スポーンしたプレイヤーの退出後もプロップが残っている場合、残りの複製は `Other` のまま動作を続けます。オーナーになる複製はなく、オーナーの判定を条件とした処理はすべてのクライアントで止まり、`GetSpawner()` は `null` と等しいと判定されるプレイヤーを返します。残りの複製でも、スポーンしたプレイヤーを引数とする `OnPlayerLeft` が配信されるので、このイベントでプロップの動きを止めたり、機能しなくなった操作部を非表示にしたりできます。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SpawnerLeft : WasmBehaviour
{
    Player spawner;

    void Start()
    {
        spawner = Prop.GetCurrentProp().GetSpawner();
    }

    public void OnPlayerLeft(Player player)
    {
        if (spawner != null && player == spawner)
            Debug.Log("[MyProp] the spawner left, so no copy can change this prop any more");
    }
}
```

## プロップで使える機能 [#what-works-in-a-prop]

読み取りとは、ゲッターや読み取り専用のメソッドを使うことです。プレハブアセットを除き、シーン内のどのオブジェクトにも使えます。書き込みに当たるセッターや状態を変更するメソッドは、スクリプトが属するプロップ内のオブジェクトにのみ使え、それ以外のものでは例外が発生します。ワールド専用と記載された呼び出しは、プロップでもコンパイルと読み込みができますが、処理は行われません。例外もログも発生せず、`0`、`false`、空の値、または `null` ではないものの最初の使用時に失敗するオブジェクトが返ります。個々のメンバーのバッジは[型リファレンス](/wasm/api/types/)の各型のページで確認できます。

| 型 | プロップで使える機能 | ワールド専用（プロップでは何も処理されない） | 利用不可 |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | すべての物理クエリ。`Raycast`、`RaycastAll`、`RaycastNonAlloc`、`SphereCast*`、`BoxCast*`、`CapsuleCast*`、`Linecast`、`CheckSphere`、`CheckBox`、`CheckCapsule`、`OverlapSphere`、`OverlapBox`、`OverlapCapsule`、`ClosestPoint`、`ComputePenetration`、`GetIgnoreCollision`、`GetIgnoreLayerCollision`、`BakeMesh`。`IgnoreCollision` は両方のコライダーがそのプロップ内にある場合に使えます。`gravity` などの設定も読み取れます。 | `Physics.gravity` の設定 | `OverlapSphereNonAlloc`、`OverlapBoxNonAlloc`、`OverlapCapsuleNonAlloc`、`IgnoreLayerCollision`、`Simulate`、`SyncTransforms`（CCK モジュールに含まれていないためコンパイルに失敗します） |
| `UnityEngine.RaycastHit` | `point`、`normal`、`distance`、`collider`、`transform`、`rigidbody`、`articulationBody`、`triangleIndex`、`barycentricCoordinate`、`textureCoord`、`textureCoord2`、`lightmapCoord`。それぞれゲームへの呼び出しが発生します。 | | |
| `UnityEngine.Camera` | `Camera.main`、`Camera.current`、`Camera.allCameras`、すべてのゲッター、`ScreenPointToRay`、`ViewportPointToRay`、`WorldToScreenPoint` などの変換メソッド。セッターはそのプロップ内の Camera にのみ使えます。 | `Render`、`RenderWithShader`、`RenderToCubemap`、`CopyFrom`、コマンドバッファー | `CVR.CVRCamera`（[CVR のカメラ](/wasm/api/cvr-camera/)を参照） |
| `UnityEngine.Transform`、`GameObject` | シーン内の任意のオブジェクトの読み取り（`position`、`rotation`、`forward`、`parent`、`Find`、`activeSelf`、`GetComponent`）。そのプロップ内のオブジェクトへの書き込み（`position`、`SetActive`、`SetParent`）。 | `Object.Instantiate`、`GameObject.AddComponent`、`new GameObject()` | |
| コンストラクター | 値や補助オブジェクトの作成。`new MaterialPropertyBlock()`、`new Keyframe(...)`、`new AnimationCurve(...)`、`new Gradient()`、`new NavMeshPath()` に加え、`new PhysicMaterial(...)` とテクスチャのコンストラクターのうち `new Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear, bool createUninitialized, bool ignoreMipmapLimit, string mipmapLimitGroupName)` が使えます（ゲームは未初期化のテクスチャを拒否するため、`false` を `createUninitialized` に渡します）。 | `new Material(...)`、`new Mesh()`、それ以外のすべての `new Texture2D(...)`、`new RenderTexture(...)`、`new Texture3D(...)`、`new Cubemap(...)`、`new AnimationClip()`、`new GameObject()`。`null` ではないオブジェクトが返りますが、実体はありません。 | |
| `UnityEngine.Rigidbody` | シーン内の任意の Rigidbody の読み取り。`velocity`、`drag`、`angularDrag` はゲーム側で Unity 6 の `linearVelocity`、`linearDamping`、`angularDamping` にそれぞれ対応付けられます。そのプロップ内の Rigidbody への書き込みと `AddForce`。 | | `linearVelocity`、`linearDamping` などの Unity 6 の名前（CCK モジュールに含まれていないためコンパイルに失敗します） |
| `UnityEngine.Animator` | シーン内の任意の Animator に対する `GetFloat`、`GetBool`、`GetInteger`。そのプロップ内の Animator に対する `SetFloat`、`SetBool`、`SetTrigger`。 | | |
| `UnityEngine.AudioSource` | `Play`、`Stop`、`PlayOneShot`、`PlayClipAtPoint`、すべてのゲッター、そのプロップ内の Audio Source に対する `volume`、`pitch`、`spatialBlend`、`spread` などのセッター。 | `priority` と `spatialize` の設定。どちらも読み取りは可能です。 | `SetSpatializerFloat`（どのコンテンツでも `false` が返ります） |
| `UnityEngine.Input` | | すべてのメンバー。`0`、`false`、空文字列のいずれかを返します。 | |
| `CVR.CVRInput` | すべての読み取り。`InteractRight`、`GripRight`、`Movement`、`Look`、`GetButtonDown`、`WasButtonDown`。注意事項は [CVR の入力](/wasm/api/cvr-input/)を参照してください。 | `Set*` メソッドで変更されるのは実行したクライアント上の複製のみです。 | |
| `CVR.Player`、`CVR.LocalPlayer` | `LocalPlayer.PlayerObject`、`GetViewPoint`、`GetVoicePoint`、`GetNetworkId`、`GetUsername`、`GetCurrentHeight`、`GetSpawnedProps`、`LocalPlayer.Respawn`、`LocalPlayer.CharacterController` | | `SetOriginPosition` と `SetOriginRotation` は `NotImplementedException` をスローします。 |
| `CVR.AvatarPoint` | 10 個すべてのゲッター（[CVR API](/wasm/api/cvr-bindings/#avatarpoint)を参照） | | |
| `CVR.Prop` | `GetCurrentProp`、`GetSpawner`、`GetRootTransform`、`SetCollisionExcludeLayers`。`Destroy` はスポーンしたプレイヤーのクライアントでのみ使えます。 | | |
| `CVR.Networking` | `SendMessage`、`OnReceiveMessage`、`WillMessageBeDropped`、`NetworkCloggedPercentage`、`Ping` | | |
| Unity のイベント | `Start`、`Update`、`FixedUpdate`、トリガー、衝突、`OnInputReady`、プレイヤーやプロップのイベント | | `OnMouseDown`、`OnMouseUp`、`OnMouseEnter` などの `OnMouse*` イベントは配信されません（[イベント](/wasm/events/#mouse-events)を参照）。 |
| `CVR.World`、`WorldSettings`、`WorldPermissions`、`FileStorage` | | すべてのメンバー（[ワールド権限](world-permissions.md#props-and-avatars)を参照） | |

レイを引数に取るオーバーロードも使えます。`Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` と始点と方向を別々に渡す形式の両方があり、Unity で `QueryTriggerInteraction` を受け取るクエリは WASM でも同じ引数を受け取り、その値をそのまま渡します。

`Player.GetUserId()` の戻り値はワールドに応じて異なるため、表には含めていません。滞在中のワールドにユーザー ID へのアクセスが許可されている場合のみ実際のユーザー ID を返し、それ以外の場合はすべてゼロの ID を返します。

## プレイヤーの視点に合わせた照準 [#aim-from-the-players-view]

プロップの `Camera.main` からは、ローカルプレイヤーの視界を描画するゲームのメインカメラを取得できます。ゲームもデスクトップでのポインターの向きをこのカメラで決めており、デスクトップではカメラの前方ベクトルがクロスヘアを通ります。カメラはそのプロップの外にあるため、`transform.position` と `transform.forward` は読み取れますが、カメラに何らかの値を設定すると例外が発生します。

メインカメラを取得できない場合は、`LocalPlayer.PlayerObject.GetViewPoint()` を使います。これはアバターの視点の位置にある頭のボーン上のポイントで、前方ベクトルは頭のボーンの回転に追従します。ヒューマノイドアバターを使用していない場合は、プレイヤーのルートの 1.6 m 上が視点となり、上下に傾かずルートと同じ方向を向きます。クロスヘアに照準を合わせる必要がある場合は、`Camera.main` を使います。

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

デスクトップの既定の入力設定では、マウスの左ボタンに Interact、右ボタンに Grab が割り当てられています。それぞれ `CVRInput.InteractRight` と `CVRInput.GripRight`、および `CVRButton.InteractRight` と `CVRButton.GripRight` のビットに反映されます。VR では右手のコントローラーのトリガーとグリップが同じフィールドに対応します。プロップを含むすべてのスクリプトは、入力フレームごとに 1 回、新しい `CVRInput` の値を受け取ります。

ボタンを押した瞬間は、現在のフレームと直前のフレームの入力状態を比較して検出します。現行の CCK モジュールでは `WasPressedThisFrame` と `WasReleasedThisFrame` がどちらも状態の変化だけで true を返すため、押したときと離したときを区別できません（[CVR の入力](/wasm/api/cvr-input/#caveats-in-module-0086)を参照）。

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` には、メニューが開いているか、ユーザーが文字を入力中かを示すフラグがありません。メニュー操作のクリックを無視したい場合は、プロップ内に `CVRParameterStream` を配置して Animator に `IsAnyMenuOpen`、`ChatBoxIsTyping`、`GrippedObjectRight` を書き込み、スクリプトから `Animator.GetFloat` で読み取ります。同じパラメーターストリームで `TriggerRightValue` と `GripRightValue` も書き込めます。これらの値は `CVRInput.InteractRight` と `CVRInput.GripRight` と同じ入力に基づいています。ゲームはメニューが開いている間もこれらの入力をクリアしないため、メニューへのクリックも `CVRInput.InteractRight` に反映されます。

プロップで `UnityEngine.Input.GetMouseButton` を使っても入力は取得できず、常に `false` が返ります。

## プロップからのレイキャスト [#raycasting-from-a-prop]

次の例では、ここまでの処理を組み合わせています。スポーンしたプレイヤーのクライアント上の複製でのみ入力を処理し、視点からレイを飛ばして、階層をたどる前にヒットしたオブジェクトへのアクセス可否を確認します。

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

    static bool Readable(UnityEngine.Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

上の例のように、`UnityEngine.Object` は完全修飾名で記述します。CCK のビルドではすべてのスクリプトに `using System;` などの名前空間の指定が追加されるため、単に `Object` と記述すると参照が曖昧になり、ビルドが失敗します。

スコープの確認は例外的な状況に備えるためのものです。現行のゲームビルドでは、プレイヤーやゲーム自体のオブジェクトも含め、シーン内のすべての破棄されていないオブジェクトは `ExternalContent` と判定されるため、Transform を読み取れます。プレハブアセットは `None` と判定され、読み取りはすべて例外をスローします。ヒットしたあとに破棄されたコライダーは、`GetScopeContext` で以前のスコープを返しますが、次の呼び出しでは例外が発生します（ログには `NullReferenceException` と表示されます）。破棄されたオブジェクトに対して `o == null` は true になるため、`Readable` では最初にこの条件を確認します。確認にかかるコストは呼び出し 1 回分で、想定外のものにレイが当たったときに入力処理の途中で例外が発生するのを防げます。書き込みには `Self` が必要なので、ヒットしたオブジェクトを移動したりアクティブ状態を切り替えたりする前に、このビットを確認します。

プロップのクリエイターから、レイキャストで当たったプレイヤーやゲームオブジェクトの Transform にアクセスするとエラーが出るという報告があります。現行のゲームビルドでは読み取りでこのアクセスエラーは発生しないため、エラーが出る場合は書き込みを行っていないか確認します。ヒット後にオブジェクトが破棄された場合には `NullReferenceException` が発生します。

## 状態の同期と途中参加への対応 [#syncing-state-and-late-joiners]

ゲーム標準のプロップ同期はスクリプトのネットワーク通信とは独立しており、スクリプトの通信容量を消費しません。スクリプトによる移動をこの同期に任せる場合は、事前に 2 つのクライアントで確認します。プロップの位置をほかのプレイヤーにも表示する必要があれば、`Networking` で位置を送信することもできます。

スクリプトが決めるほかの状態（選択結果、スコア、順番など）は、`Networking.SendMessage` で送信するまでは 1 つのクライアント内にとどまります。スポーンされたプロップごとに継続送信速度 8 KB/s、バースト上限 32 KB、キューの上限 256 KB の通信上限が設定されており、メッセージはそのプロップの複製だけに届きます。過去のメッセージは再送されず、後からプロップを読み込んだクライアントには読み込み前のメッセージが届きません。後から読み込まれた複製の `Start` でスポーンしたプレイヤーに現在の状態を問い合わせ、スポーンしたプレイヤーの複製では要求を受け付けて送信者に応答します。[ネットワーク通信](networking.md#late-joiners)にはプロップの完全な実装例があり、[サイコロ](/wasm/examples/prop/dice-roller/)でも、より規模の大きなスクリプトで同じ処理を実装しています。

## 呼び出してもエラーが出ず、何も起きないのはなぜですか？ [#why-a-call-silently-does-nothing]

考えられる原因を順に確認します。

1. プロップでは何も処理されないワールド専用の呼び出し（`Input`、`Physics.gravity` のセッター、`AudioSource.priority` と `spatialize` のセッター、`Instantiate`、`new Material(...)`、`FileStorage`）、またはゲームで利用できない機能（`AudioSource.SetSpatializerFloat`）を使っていないか確認します。
2. 配信されないイベント（`OnMouse*`）を待っていないか確認します。
3. セッターの対象がプロップの外にないか確認します。この場合は例外が発生するため、`Player.log` を確認します。
4. 通信上限に達してメッセージが破棄されていないか確認します（`Networking.WillMessageBeDropped` で送信前に確認できます）。
5. オーナーの判定で処理を打ち切る複製でコードが動作していないか、またはスポーンしたプレイヤーが退出してどの複製もオーナーでなくなっていないか確認します。

ビルド時の問題は[トラブルシューティング](/wasm/troubleshooting/)を参照してください。

## フレームごとの処理コスト [#cost-per-frame]

プロップスクリプトには、毎秒 50 ms が補充される容量 500 ms の計算時間バケットから、1 回の呼び出しにつき 2～50 ms が割り当てられます（[制限](/wasm/limits/)を参照）。Unity のメンバーは `RaycastHit` の各ゲッターも含め、使うたびにゲームへの呼び出しが発生するため、`hit.point` は一度だけ読み取り、ローカル変数に保持します。`Physics.OverlapSphere`、`OverlapBox`、`OverlapCapsule` は呼び出すたびに新しい配列を割り当てます。WASM では NonAlloc 版を使えないため、可能であれば毎フレームの実行を避け、タイマーで間隔を空けて実行します。1 フレームで多数のヒットを取得する必要がある場合は、`RaycastNonAlloc`、`SphereCastNonAlloc`、`BoxCastNonAlloc`、`CapsuleCastNonAlloc` を使えます。

`Camera.main`、`LocalPlayer.PlayerObject`、視点はキャッシュし、1～2 秒ごとに取得し直します。プレイヤーがデスクトップと VR を切り替えると、メインカメラが変わることがあるためです。詳細は[パフォーマンス](/wasm/performance/)で確認できます。

## プロップスクリプトのテスト [#testing-a-prop-script]

Unity エディターの CCK テストモードでは、どのスクリプトもオーナーとして実行されます。`GetOwnerContext()` が常に `Self` を返すため、ほかの複製向けのコードは一度も実行されません。その部分は、アップロード済みのプロップと、別のアカウントで同じインスタンスに参加した 2 つ目のクライアントを使ってゲーム内でテストします。別のアカウントはスポーンする側のフレンドであるか、プロップの Scripts フィルターを Show に設定する必要があります。既定のフィルターでは、フレンド以外のプレイヤーのクライアントにプロップスクリプトの複製が存在しないためです。

1. 最初のクライアントでプロップをスポーンし、2 つ目のクライアントの複製がスポーンした側の状態に追従することを確認します。
2. 2 つ目のクライアントが参加する前にプロップをスポーンし、後から読み込まれた複製が状態を要求し、取得できることを確認します。
3. プロップがスポーンしたプレイヤーの退出を処理する場合は、2 つ目のクライアントにプロップが残っている状態で、スポーンしたプレイヤーを退出させます。

`WasmUtils.GetOwnerContext()` の値を `Start` で識別用のタグとともにログに出力すると、各クライアントの `Player.log` からどの複製だったかを確認できます。

## 関連ページ [#related]

[プロップコンテキストのサンプル](/wasm/examples/prop/)では推奨される実装と避けるべき実装を具体例で確認できます。[バインディング一覧](/wasm/api/bindings-surface/)ではすべてのメンバーを検索でき、[ネットワーク通信](networking.md)では複製間のメッセージ送信について説明しています。コーディングアシスタントに渡すための説明は [AI を使った WASM スクリプトの作成](/wasm/ai-assisted-authoring/)にあります。
