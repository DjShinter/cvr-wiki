---
title: LocalPlayer.CharacterController
description: "WASM スクリプトから CVR.LocalPlayer.CharacterController を使い、ローカルプレイヤーの移動やジャンプの設定、重力、位置を読み取って調整する方法を説明します。"
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

`CVR.LocalPlayer.CharacterController` は、低重力エリアやジャンプ台、テレポート、一時的な加速など、ローカルプレイヤーの動きを変える仕掛けに使う静的クラスです。138 個のホスト関数を備え、コライダーの形状や接地状態の参照から、歩行、落下、飛行、遊泳、ジャンプの調整、力の適用、テレポート、重力の上書きまで扱えます。

このクラスはワールドとプロップの両方のスクリプトから利用できます。ゲッターはアクセスチェックを行わず、状態を変更する関数もオーナーを `Any` でチェックするだけなので、このビルドではどのプロップスクリプトでもローカルプレイヤーの動きを変えられます。ワールドのアンロード時には、変更した設定がすべて元に戻ります。

## API と実装 [#where-it-lives]

| 層 | 型 |
| --- | --- |
| コンパイル時に参照する C# API | `CVR.LocalPlayer` |
| CCK のホストバインディング | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| ゲームのホストバインディング | `LocalPlayerCharacterControllerBindings` |
| バインディングが呼び出すゲーム側のラッパー | `CVRCharacterController` |

`CVR` モジュールでは、インポートに `CharacterController_fn_<Method>_<n>` の形式で名前を付けています。たとえば、`TeleportTo` の 2 つのオーバーロードには、それぞれ `CharacterController_fn_TeleportTo_1` と `CharacterController_fn_TeleportTo_2` が対応します。

## アクセス条件 [#access]

| 種類 | オーナー | スコープ | 利用できるスクリプト |
| --- | --- | --- | --- |
| ゲッター（`Get*`、`Is*`、`Was*`、`Has*`）、`ConstrainVectorToPlane` と `ConstrainDirectionToPlane` | なし | なし | すべてのスクリプトで使えます。 |
| その他（セッター、力の適用、テレポート、`Reset`） | Any | Any | ワールドのスクリプトと、各クライアントで動くプロップのスクリプトで使えます。このビルドではアバターのスクリプトからの呼び出しは拒否されます。 |

`BindingManager.BindManualShared` は、ワールド用とプロップ用の両方のリンカーでクラス全体をバインドします。このビルドでは、状態を変更する関数の呼び出し元を、ワールドスクリプトやプロップをスポーンしたプレイヤーのクライアントに限定していません。たとえば、プロップスクリプトが `SetMaxWalkSpeed` を呼び出すと、そのプロップを読み込んだすべてのクライアントで、それぞれのローカルプレイヤーのコントローラーに変更が加わります。スポーンしたプレイヤーにだけ適用するには、たとえば `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` が成り立つ場合に限って呼び出します。

ワールドのアンロード時に `WorldManager.OnWorldUnloaded` が `CVRCharacterController.Reset()` を呼び出し、ほかのグローバル状態も復元するため、コントローラーの設定は次のワールドに持ち越されません。スクリプトからも `Reset()` を呼び出して設定を元に戻せます。

## コライダーと接地 [#collider-and-grounding]

| メンバー | 備考 |
| --- | --- |
| `GetColliderCenterWorld()`、`GetColliderCenterLocal()`、`GetColliderRadius()`、`GetColliderHeight()`、`GetWorldCenter()` | 読み取り専用 |
| `GetMovementRadius()`／`SetMovementRadius(float)`, `GetMovementHeight()`／`SetMovementHeight(float)` | |
| `GetSlopeLimit()`／`SetSlopeLimit(float)`、`GetSlopeLimitOverride()`／`SetSlopeLimitOverride(bool)` | `Reset` で傾斜制限が 70 に戻ります。 |
| `GetStepOffset()`／`SetStepOffset(float)` | `Reset` で 0.3681 に戻ります。 |
| `GetPerchOffset()`／`SetPerchOffset(float)`、`GetPerchAdditionalHeight()`／`SetPerchAdditionalHeight(float)` | `Reset` でそれぞれ 0.5 と 0.4 に戻ります。 |
| `GetCollisionLayers()`／`SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()`／`SetConstrainToGround(bool)`、`IsConstrainedToGround()`、`IsGroundConstraintPaused()`、`PauseGroundConstraint(float seconds = 0.1f)`、`GetUnconstrainedTimer()` | プレイヤーを上向きに打ち上げる前に、接地の制約を一時解除してください。 |
| `IsOnGround()`、`WasOnGround()`、`IsOnWalkableGround()`、`WasOnWalkableGround()`、`IsGrounded()`、`WasGrounded()`、`GetLandedVelocity()` | `Was*` は前回のシミュレーションステップの状態を返します。 |
| `GetPlaneConstraintNormal()`、`SetPlaneConstraint(Vector3)`、`ResetPlaneConstraint()`、`IsConstrainedToPlane()`、`ConstrainVectorToPlane(Vector3)`、`ConstrainDirectionToPlane(Vector3)` | 移動を平面上に制限します。 |

## 足場への追従と物理オブジェクトとの相互作用 [#platforms-and-physics-interaction]

| メンバー |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## 速度と摩擦 [#speeds-and-friction]

| 調整項目 | メンバー |
| --- | --- |
| 歩行 | `Get/SetMaxWalkSpeed`、`Get/SetMinAnalogWalkSpeed`、`Get/SetMaxAcceleration`、`Get/SetBrakingDecelerationWalking`、`Get/SetGroundFriction` |
| 落下 | `Get/SetMaxFallSpeed`、`Get/SetBrakingDecelerationFalling`、`Get/SetFallingLateralFriction`、`GetFallingTime`、`Get/SetAirControl` |
| 飛行 | `Get/SetMaxFlySpeed`、`Get/SetBrakingDecelerationFlying`、`Get/SetFlyingFriction` |
| 遊泳 | `Get/SetMaxSwimSpeed`、`Get/SetBrakingDecelerationSwimming`、`Get/SetSwimmingFriction`、`Get/SetBuoyancy` |
| 制動時の摩擦と減速度の上書き | `Get/SetUseSeparateBrakingFriction`、`Get/SetBrakingFriction`、`Get/SetUseSeparateBrakingDeceleration`、`Get/SetBrakingDeceleration` |
| 立っているときにかかる下向きの力 | `Get/SetApplyStandingDownwardForce`、`Get/SetStandingDownwardForceScale` |
| 速度の取得 | `GetSpeed()`、`GetForwardSpeed()`、`GetSidewaysSpeed()` |

## ジャンプ [#jumping]

| メンバー |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## 力と速度 [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

`forceMode` に渡す値は、対応する `UnityEngine.ForceMode` の整数値です。

## 位置と回転の操作、テレポート [#position-rotation-and-teleport]

```csharp
public static void TeleportTo(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity);
public static void TeleportTo(Vector3 position, bool interpolate, bool updateGround, bool preserveVelocity);
public static void OffsetBy(Vector3 offset);
public static void MoveTo(Vector3 position);
public static Vector3 GetPosition();
public static void SetPosition(Vector3 position, bool updateGround);
public static Quaternion GetRotation();
public static void SetRotation(Quaternion rotation);
public static void SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround);
public static void SignalDiscontinuity();
```

スクリプトで位置を直接変えたときに `SignalDiscontinuity()` を呼び出すと、ローカルプレイヤーの移動の連続性を表すバージョン番号が進み、ほかのシステムは変更前後の位置を補間しなくなります。`TeleportTo` はコントローラーのテレポート処理を経由します。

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

`alignmentMode` には、ゲーム側の `GravitySystem.PlayerAlignmentMode` の整数値を指定します。`0` は Auto、`1` は Disabled、`2` は Instantly、`3` は Custom に対応し、Custom を指定すると `customAlignmentSpeed` が使われます。

`SetImmobilized` はコントローラーに名前付きロックをかけるため、ほかのシステムもプレイヤーの移動を固定している場合に、そのロックを上書きせずに併用できます。

`Reset()` を呼び出すと、傾斜制限、段差、足場の縁での接地、速度、摩擦、ジャンプの各設定が既定値に戻り、重力の上書きと移動を固定するロックも解除されます。

## 低重力エリアのサンプル [#example]

このサンプルでは、プレイヤーが低重力エリアに入ると、そのプレイヤーのクライアントでだけジャンプ力と重力が変わり、エリアから出ると設定が元に戻ります。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LowGravityZone : WasmBehaviour
{
    public float jumpImpulse = 8f;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player.GetNetworkId() != LocalPlayer.PlayerObject.GetNetworkId()) return;
        LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
        LocalPlayer.CharacterController.SetOverrideGravity(new Vector3(0f, -3f, 0f), 0, 0f);
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player.GetNetworkId() != LocalPlayer.PlayerObject.GetNetworkId()) return;
        LocalPlayer.CharacterController.Reset(); // also clears the gravity override
    }
}
```

## 関連ページ [#related]

`CVR` モジュールのほかの機能は[CVR のホスト関数](cvr-bindings.md)で確認できます。コントローラーを直接操作する代わりに入力で移動を制御する方法は[CVR の入力](cvr-input.md)、アクセス条件の詳細は[権限](../permissions.md)で説明しています。
