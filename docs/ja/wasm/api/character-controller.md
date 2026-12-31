---
title: LocalPlayer.CharacterController
description: "CVR.LocalPlayer.CharacterController でローカルプレイヤーの速度、摩擦、ジャンプ、重力、力、テレポート、移動の固定を読み取り、調整する方法と、全シグネチャ、Reset() で復元される値を説明します。"
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "1618d0a92b50"
---

`CVR.LocalPlayer.CharacterController` は、ローカルプレイヤーの動きを変えるための静的クラスです。低重力エリアやジャンプ台、加速、テレポート、遊泳や飛行の調整などに利用できます。138 個のメンバーを持ち、常に呼び出しを実行したクライアントのローカルプレイヤーに作用します。

## 利用できるコンテンツと操作対象 [#where-it-works-and-whom-it-moves]

すべてのゲッター（`Get*`、`Is*`、`Was*`、`Has*`、および `ConstrainVectorToPlane` と `ConstrainDirectionToPlane`）は、ワールド、プロップ、アバターのスクリプトで動作します。状態を変える操作（セッター、力の適用、テレポート、`PauseGroundConstraint`、`Reset`）はワールドとプロップのスクリプトで動作しますが、現在のゲームビルドではアバターのスクリプトから呼び出すと例外が発生します。

呼び出し自体が操作するのはローカルプレイヤーだけです。ただし、ワールドスクリプトはすべてのクライアントで、プロップスクリプトは実行を許可したすべてのクライアントで動作します。プロップで条件を付けずに `SetMaxWalkSpeed(6f)` を呼び出すと、そのスクリプトを実行するクライアントのすべてのプレイヤーの歩行速度が、それぞれのクライアント上で変わります。ゲームは呼び出しをワールドやプロップをスポーンしたプレイヤーに限定しません。スクリプト側で条件を指定する必要があります。トリガーイベントでは `player == LocalPlayer.PlayerObject` を確認し、スポーンしたプレイヤーだけに作用させたいプロップでは `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` を確認します（ワールドでこの呼び出しが返すのは `Any` であり、`Self` ではありません）。

プレイヤーがワールドを離れるとゲームが `Reset()` を呼び出すため、調整した値は次のワールドに持ち越されません。同じワールド内では、値を戻すか、`Reset()` を呼び出すか、`CVRWorld` のセッターが実行されるまで変更が保持されます（詳細は次節を参照）。単位は Unity のほかの機能と同様に、距離はメートル、速度はメートル毎秒、時間は秒です。

## ワールドの移動設定 [#the-worlds-movement-settings]

ワールドの `CVRWorld` コンポーネントも一部の値を設定します（[CVRWorld](/cck/components/cvr-world#advanced-settings-movement-and-gravity)を参照）。Advanced Settings を有効にすると、Base Movement Speed が歩行、遊泳、飛行の速度を設定し、Jump Height がジャンプの力積を設定します。力積は高さに 36 を掛けた値の平方根で、既定の高さ 1 では 6、高さ 2 では約 8.5 です。Advanced Settings が無効の場合、コンポーネントは速度に 2、力積に 6 を設定します。ワールドの読み込み時と、UnityEvent が `ApplyMovementSettings` または `CVRWorld` のセッター（`SetBaseMovementSpeed`、`SetJumpHeight`、`SetGravity` など）を呼び出すたびに、これら 4 つの値が書き込まれ、スクリプトで設定した値が上書きされます。

`Reset()` は `CVRWorld` の設定値に戻す機能ではなく、以下の表に示すゲームの既定値を書き込みます。ワールド独自の移動設定がある場合は、変更前にゲッターで値を読み取り、スクリプトで元の値を設定します。

速度は基本速度です。ダッシュ中は歩行速度と遊泳速度にワールドの Sprint Multiplier（既定値 2）が掛かります。フルボディトラッキング以外では、しゃがみ時や伏せた状態では代わりに Crouch と Prone の倍率（0.5 と 0.3）が適用されます。横移動時や空中での移動時には Strafe と In-Air Movement の倍率がそれぞれ適用されます。飛行速度には Fly Multiplier（既定値 5）が掛かります（VR では VR Fast Flight が有効でない限り、ジャンプ入力を保持している間だけです）。ダッシュ中にはさらに 2.5 倍されるため、既定の倍率で `SetMaxFlySpeed(10f)` を呼び出すと、デスクトップのプレイヤーは 50 m/s、ダッシュ中は 125 m/s で飛行できます。ゲームの設定で Scale Movement Speed with Avatar Scale を有効にしているプレイヤーは、すべての速度に `LocalPlayer.GetPlaySpaceScale()` の値を 0.05 から 1 の範囲に収めた倍率が掛かるため、小さなアバターでは移動速度が遅くなります。

## コライダーと接地 [#collider-and-ground]

| 設定 | 読み取り | 書き込み | `Reset()` で設定される値 |
| --- | --- | --- | --- |
| コライダーの中心 | `Vector3 GetColliderCenterWorld()`, `Vector3 GetColliderCenterLocal()` | | |
| コライダーのサイズ | `float GetColliderRadius()`, `float GetColliderHeight()` | | |
| 移動の中心 | `Vector3 GetWorldCenter()` | | |
| 移動用カプセル | `float GetMovementRadius()`, `float GetMovementHeight()` | `SetMovementRadius(float radius)`, `SetMovementHeight(float height)` | リセットされない |
| 傾斜制限（度） | `float GetSlopeLimit()` | `SetSlopeLimit(float slopeLimit)` | `70` |
| 傾斜制限の上書き | `bool GetSlopeLimitOverride()` | `SetSlopeLimitOverride(bool value)` | `false` |
| 登れる段差の高さ | `float GetStepOffset()` | `SetStepOffset(float stepOffset)` | `0.3681` |
| 足場の縁での接地オフセット | `float GetPerchOffset()` | `SetPerchOffset(float perchOffset)` | `0.5` |
| 足場の縁での接地に使う追加の高さ | `float GetPerchAdditionalHeight()` | `SetPerchAdditionalHeight(float perchAdditionalHeight)` | `0.4` |
| プレイヤーが衝突するレイヤー | `int GetCollisionLayers()` | `SetCollisionLayers(int layerMask)` | リセットされない |
| プレイヤーの接地を維持する | `bool GetConstrainToGround()` | `SetConstrainToGround(bool value)` | `true` |

| 接地状態（読み取り専用） | 意味 |
| --- | --- |
| `bool IsOnGround()`, `bool WasOnGround()` | 現在または前回の移動ステップで地面に接触しているか |
| `bool IsOnWalkableGround()`, `bool WasOnWalkableGround()` | 傾斜制限内の地面に接触しているか |
| `bool IsGrounded()`, `bool WasGrounded()` | 歩行可能な地面に立っているか |
| `Vector3 GetLandedVelocity()` | 前回着地したときの速度 |
| `bool IsConstrainedToGround()`, `bool IsGroundConstraintPaused()`, `float GetUnconstrainedTimer()` | 接地の制約の状態 |

`void PauseGroundConstraint(float seconds = 0.1f)` を呼び出すと、指定した時間だけプレイヤーが地面から離れられるようになります。上向きに打ち上げたり力を加えたりする直前に呼び出します。呼び出さなければ、コントローラーがプレイヤーを地面にとどめます。

| 平面による制限 | 意味 |
| --- | --- |
| `void SetPlaneConstraint(Vector3 planeNormal)` | 指定した法線の平面に移動を制限します。たとえば横から見た視点では `Vector3.forward` を指定します。 |
| `void ResetPlaneConstraint()` | 制限を解除します。`Reset()` でも解除できます。 |
| `bool IsConstrainedToPlane()`, `Vector3 GetPlaneConstraintNormal()` | 現在の制限の状態 |
| `Vector3 ConstrainVectorToPlane(Vector3 vector)`, `Vector3 ConstrainDirectionToPlane(Vector3 direction)` | 指定したベクトルを平面に投影します。 |

## 足場と物理オブジェクト [#platforms-and-physics-objects]

| 設定 | 読み取り | 書き込み | `Reset()` で設定される値 |
| --- | --- | --- | --- |
| 足元の足場の移動に追従する | `bool GetImpartPlatformMovement()` | `SetImpartPlatformMovement(bool value)` | `true` |
| 足場の回転に追従する | `bool GetImpartPlatformRotation()` | `SetImpartPlatformRotation(bool value)` | `true` |
| 足場から離れるときに足場の速度を引き継ぐ | `bool GetImpartPlatformVelocity()` | `SetImpartPlatformVelocity(bool value)` | `true` |
| Rigidbody を押す | `bool GetEnablePhysicsInteraction()` | `SetEnablePhysicsInteraction(bool value)` | `true` |
| 押す力の強さ | `float GetPushForceScale()` | `SetPushForceScale(float pushForceScale)` | `1` |

`void IgnoreCollision(Collider collider, bool ignore)` で、指定したコライダーをプレイヤーがすり抜けるようにしたり、再び衝突するようにしたりできます。

## 速度と摩擦 [#speeds-and-friction]

| 設定 | 読み取り | 書き込み | `Reset()` で設定される値 |
| --- | --- | --- | --- |
| 歩行速度 | `float GetMaxWalkSpeed()` | `SetMaxWalkSpeed(float maxWalkSpeed)` | `2` |
| アナログ入力時の最低歩行速度 | `float GetMinAnalogWalkSpeed()` | `SetMinAnalogWalkSpeed(float minAnalogWalkSpeed)` | `0` |
| 加速度 | `float GetMaxAcceleration()` | `SetMaxAcceleration(float maxAcceleration)` | `25` |
| 歩行時の制動 | `float GetBrakingDecelerationWalking()` | `SetBrakingDecelerationWalking(float brakingDecelerationWalking)` | `25` |
| 地面の摩擦 | `float GetGroundFriction()` | `SetGroundFriction(float groundFriction)` | `8` |
| 落下速度の上限 | `float GetMaxFallSpeed()` | `SetMaxFallSpeed(float maxFallSpeed)` | `40` |
| 落下時の制動 | `float GetBrakingDecelerationFalling()` | `SetBrakingDecelerationFalling(float brakingDecelerationFalling)` | `0` |
| 落下中の横方向の摩擦 | `float GetFallingLateralFriction()` | `SetFallingLateralFriction(float fallingLateralFriction)` | `0` |
| 空中での操作性 | `float GetAirControl()` | `SetAirControl(float airControl)` | `1` |
| 飛行速度 | `float GetMaxFlySpeed()` | `SetMaxFlySpeed(float maxFlySpeed)` | `2` |
| 飛行時の制動 | `float GetBrakingDecelerationFlying()` | `SetBrakingDecelerationFlying(float brakingDecelerationFlying)` | `20` |
| 飛行時の摩擦 | `float GetFlyingFriction()` | `SetFlyingFriction(float flyingFriction)` | `0.5` |
| 遊泳速度 | `float GetMaxSwimSpeed()` | `SetMaxSwimSpeed(float maxSwimSpeed)` | `2` |
| 遊泳時の制動 | `float GetBrakingDecelerationSwimming()` | `SetBrakingDecelerationSwimming(float brakingDecelerationSwimming)` | `4` |
| 遊泳時の摩擦 | `float GetSwimmingFriction()` | `SetSwimmingFriction(float swimmingFriction)` | `0.5` |
| 浮力 | `float GetBuoyancy()` | `SetBuoyancy(float buoyancy)` | `1` |
| 制動専用の摩擦を使用する | `bool GetUseSeparateBrakingFriction()` | `SetUseSeparateBrakingFriction(bool value)` | `false` |
| 制動時の摩擦 | `float GetBrakingFriction()` | `SetBrakingFriction(float brakingFriction)` | `0` |
| 制動専用の減速度を使用する | `bool GetUseSeparateBrakingDeceleration()` | `SetUseSeparateBrakingDeceleration(bool value)` | `false` |
| 制動時の減速度 | `float GetBrakingDeceleration()` | `SetBrakingDeceleration(float brakingDeceleration)` | `0` |
| 立っているオブジェクトに下向きの力を加える | `bool GetApplyStandingDownwardForce()` | `SetApplyStandingDownwardForce(bool value)` | `true` |
| 下向きの力の強さ | `float GetStandingDownwardForceScale()` | `SetStandingDownwardForceScale(float standingDownwardForceScale)` | `0.2` |

現在の移動状態は `float GetSpeed()`、`float GetForwardSpeed()`、`float GetSidewaysSpeed()`、`float GetFallingTime()` で取得できます。

## ジャンプ [#jumping]

| 設定 | 読み取り | 書き込み | `Reset()` で設定される値 |
| --- | --- | --- | --- |
| ジャンプを許可する | `bool GetCanEverJump()` | `SetCanEverJump(bool value)` | `true` |
| 着地するまでのジャンプ回数 | `int GetJumpMaxCount()` | `SetJumpMaxCount(int jumpMaxCount)` | `1` |
| ジャンプ力 | `float GetJumpImpulse()` | `SetJumpImpulse(float jumpImpulse)` | `6` |
| ジャンプの高さが増す入力の最大保持時間 | `float GetJumpMaxHoldTime()` | `SetJumpMaxHoldTime(float jumpMaxHoldTime)` | `0` |
| 着地前にジャンプ入力を受け付ける時間 | `float GetJumpMaxPreGroundedTime()` | `SetJumpMaxPreGroundedTime(float jumpMaxPreGroundedTime)` | `0` |
| 地面から離れた後にジャンプ入力を受け付ける時間 | `float GetJumpMaxPostGroundedTime()` | `SetJumpMaxPostGroundedTime(float jumpMaxPostGroundedTime)` | `0` |

`float GetJumpInputHoldTime()`、`float GetJumpForceTimeRemaining()`、`int GetJumpCurrentCount()` でジャンプ中の状態を取得できます。2 段ジャンプを可能にするには `SetJumpMaxCount(2)` を呼び出します。

## 力と速度 [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

`forceMode` には `UnityEngine.ForceMode` を `int` にキャストした値を指定します。`(int)ForceMode.Force` は 0、`Impulse` は 1、`VelocityChange` は 2、`Acceleration` は 5 です。`LaunchCharacter` はプレイヤーの速度に `launchVelocity` を加算します。各フラグを有効にすると、対応する速度成分（上下方向または横方向）が加算ではなく置き換えになります。

次のジャンプ台はトリガーコライダーに追加するワールドスクリプトです。踏んだプレイヤーを、そのプレイヤー自身のクライアントで打ち上げます。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class JumpPad : WasmBehaviour
{
    public float launchSpeed = 12f;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject) return;
        // Let go of the ground first, or the controller snaps the player back down.
        LocalPlayer.CharacterController.PauseGroundConstraint(0.2f);
        LocalPlayer.CharacterController.LaunchCharacter(transform.up * launchSpeed, true, false);
    }
}
```

## 位置と回転の操作、テレポート [#position-rotation-and-teleport]

```csharp
public static void TeleportTo(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity);
public static void TeleportTo(Vector3 position, bool interpolate, bool updateGround, bool preserveVelocity);
public static void MoveTo(Vector3 position);
public static void OffsetBy(Vector3 offset);
public static Vector3 GetPosition();
public static void SetPosition(Vector3 position, bool updateGround);
public static Quaternion GetRotation();
public static void SetRotation(Quaternion rotation);
public static void SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround);
public static void SignalDiscontinuity();
```

`GetPosition()` はプレイヤーの位置を返します。デスクトップではプレイヤーオブジェクトの位置、VR ではヘッドセットの真下の床面上の位置です。`GetRotation()` はデスクトップではプレイヤーオブジェクトの回転、VR ではヘッドセットの向きを返します。

| 呼び出し | 動作 |
| --- | --- |
| `TeleportTo` | プレイヤーの位置を `position` に移し、蓄積された力と直前まで立っていた足場との関連付けを解除します。`preserveVelocity` が true の場合を除き、速度はゼロになります。`updateGround` は移動先の地面を検出する指定です。`interpolate: false` では、ほかのプレイヤーから見ると瞬時に移動します。`true` の場合、回転を指定しないオーバーロードでは滑らかに移動して見えますが、回転を指定するオーバーロードでは常に瞬時に移動します。 |
| `MoveTo`, `OffsetBy` | プレイヤーの位置を `position` に、または `offset` の分だけ移動します。速度は維持されます。 |
| `SetPosition`, `SetRotation`, `SetPositionAndRotation` | `TeleportTo` や `MoveTo` が行う VR 用の補正をせず、コントローラーの値を直接設定します。VR ではプレイスペースのオフセット分だけ位置がずれます。 |
| `SignalDiscontinuity()` | ほかの方法で位置を瞬時に変えた場合に、移動前後の位置を補間しないよう、ほかのプレイヤーのクライアントに通知します。 |

`TeleportTo`、`MoveTo`、`OffsetBy` はワールド原点から 50,000 m を超える位置や、NaN を含む位置への移動を拒否します。プレイヤーは移動せず、ログに `Attempted to teleport further than the maximum allowed bounds.` または `Attempted to move player further than the maximum allowed bounds.` が出力されます。

## 重力と移動の固定 [#gravity-and-immobilize]

```csharp
public static bool HasOverrideGravity();
public static Vector3 GetOverrideGravity();
public static int GetOverrideGravityAlignmentMode();
public static void SetOverrideGravity(Vector3 gravity, int alignmentMode, float customAlignmentSpeed);
public static void ResetOverrideGravity();
public static int GetImmobilize();
public static void SetImmobilized(bool isImmobilized);
public static void Reset();
```

`SetOverrideGravity` は、重力エリアの影響も含めて、プレイヤーに作用する重力を `ResetOverrideGravity()` が呼び出されるまで上書きします。`alignmentMode` は重力に合わせてプレイヤーの向きを調整する方法を指定します。`0` は自動、`1` は調整なし、`2` は即時、`3` は `customAlignmentSpeed` の速度で調整します。

`SetImmobilized(true)` はロックによってプレイヤーをその場に固定します。ゲーム自体が別の理由でプレイヤーを固定している場合は、そのロックと併用できます。このロックはクライアントごとに 1 つで、ワールドと読み込まれたすべてのプロップのスクリプトで共有されます。どのスクリプトからでも `SetImmobilized(false)` または `Reset()` を呼び出すと解除されるため、ワールドが固定したプレイヤーをプロップが解放することもできます。`GetImmobilize()` はこのロックが有効な間は `1`、ほかの理由だけで固定されている場合は `2`、固定されていない場合は `0` を返します。ワールドでプレイヤーを固定し続ける必要がある場合は、`GetImmobilize()` を確認し、ロックを再度設定します。

`Reset()` は上の表の値を設定し、重力の上書きと平面による移動の制限を解除します。また、スクリプト間で共有する移動固定のロックも解除します。移動用カプセルと衝突レイヤーは変更されません。

## サンプル [#example]

次の低重力エリアはトリガーコライダーに追加するワールドスクリプトです。エリアに入ったプレイヤーのクライアントでジャンプ力と重力を変更し、エリアから出ると元に戻します。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LowGravityZone : WasmBehaviour
{
    public float jumpImpulse = 8f;
    public Vector3 gravity = new Vector3(0f, -3f, 0f);

    float savedJumpImpulse;
    bool inside;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || inside) return;   // each client only changes its own player
        inside = true;
        savedJumpImpulse = LocalPlayer.CharacterController.GetJumpImpulse();   // what CVRWorld or another script set
        LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
        LocalPlayer.CharacterController.SetOverrideGravity(gravity, 0, 0f);   // 0 = Auto alignment
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !inside) return;
        inside = false;
        LocalPlayer.CharacterController.SetJumpImpulse(savedJumpImpulse);   // put back the value from before
        LocalPlayer.CharacterController.ResetOverrideGravity();
    }
}
```

Build & Test でエリアの動作を確認できます。Build & Test ではローカルのテストインスタンスに 1 人で入ります。2 人目のプレイヤーも自分でエリアに入ったときにだけ影響を受けるか確認するには、ワールドをアップロードし、別のクライアントから同じインスタンスに参加します。

## 関連ページ [#related]

[CVR API](cvr-bindings.md#localplayer)では、`LocalPlayer` のほかの機能（`Respawn()` など）を説明しています。[CVR の入力](cvr-input.md)ではコントローラーの直接操作に代えて入力で移動を制御する方法を、[イベント](../events.md)ではトリガーイベントの一覧を確認できます。
