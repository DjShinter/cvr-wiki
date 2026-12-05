---
title: LocalPlayer.CharacterController
description: "CVR.LocalPlayer.CharacterController を使うと、WASM スクリプトでローカルプレイヤーの移動、ジャンプ、重力、位置を取得して調整できます。"
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

`CVR.LocalPlayer.CharacterController` は、ローカルプレイヤーの動きを変えるための静的クラスです。低重力エリア、ジャンプ台、テレポート、加速などに使います。138 個のホスト関数があり、コライダーの形状、接地状態、歩行・落下・飛行・遊泳時の挙動、ジャンプ、力の適用、テレポート、重力の上書きを扱えます。

ワールドとプロップの両方のスクリプト向けにバインドされています。ゲッターにはアクセスチェックがなく、状態を変更する関数はオーナーを `Any` でチェックするだけなので、このビルドではどのプロップのスクリプトからでもローカルプレイヤーの動きを変更できます。ワールドがアンロードされると、変更はすべてリセットされます。

## API と実装

| 層 | 型 |
| --- | --- |
| コンパイル時に参照する C# API | `CVR.LocalPlayer` |
| CCK のホストバインディング | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| ゲームのホストバインディング | `LocalPlayerCharacterControllerBindings` |
| バインディングが呼び出すゲーム側のラッパー | `CVRCharacterController` |

インポートは `CVR` モジュールにあり、名前は `CharacterController_fn_<Method>_<n>` の形式です。たとえば、`TeleportTo` の 2 つのオーバーロードは `CharacterController_fn_TeleportTo_1` と `CharacterController_fn_TeleportTo_2` です。

## アクセス

| 種類 | オーナー | スコープ | 利用できるスクリプト |
| --- | --- | --- | --- |
| ゲッター（`Get*`、`Is*`、`Was*`、`Has*`）、`ConstrainVectorToPlane` と `ConstrainDirectionToPlane` | なし | なし | すべてのスクリプトで使えます。 |
| その他（セッター、力の適用、テレポート、`Reset`） | Any | Any | ワールドのスクリプトと、各クライアントで動くプロップのスクリプトで使えます。このビルドではアバターのスクリプトからの呼び出しは拒否されます。 |

どちらのリンカーもクラス全体をバインドします（`BindingManager.BindManualShared`）。このゲームビルドでは、状態を変更する関数の呼び出しは、ワールドのスクリプトやプロップをスポーンした本人のクライアントに限定されません。特にプロップでは、`SetMaxWalkSpeed` を呼び出すスクリプトが、そのプロップを読み込んでいるすべてのクライアントで動き、それぞれのローカルプレイヤーのコントローラーを変更します。プロップをスポーンしたプレイヤーだけに適用する場合は、たとえば `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` を条件にして呼び出してください。

ワールドを離れると、`WorldManager.OnWorldUnloaded` が `CVRCharacterController.Reset()` を呼び出し、ほかのグローバルな状態も元に戻すため、調整した値が次のワールドに持ち越されることはありません。スクリプトから `Reset()` を呼び出すこともできます。

## コライダーと接地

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

## 足場と物理オブジェクトとの相互作用

| メンバー |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## 速度と摩擦

| 調整項目 | メンバー |
| --- | --- |
| 歩行 | `Get/SetMaxWalkSpeed`、`Get/SetMinAnalogWalkSpeed`、`Get/SetMaxAcceleration`、`Get/SetBrakingDecelerationWalking`、`Get/SetGroundFriction` |
| 落下 | `Get/SetMaxFallSpeed`、`Get/SetBrakingDecelerationFalling`、`Get/SetFallingLateralFriction`、`GetFallingTime`、`Get/SetAirControl` |
| 飛行 | `Get/SetMaxFlySpeed`、`Get/SetBrakingDecelerationFlying`、`Get/SetFlyingFriction` |
| 遊泳 | `Get/SetMaxSwimSpeed`、`Get/SetBrakingDecelerationSwimming`、`Get/SetSwimmingFriction`、`Get/SetBuoyancy` |
| 制動時の摩擦と減速度の上書き | `Get/SetUseSeparateBrakingFriction`、`Get/SetBrakingFriction`、`Get/SetUseSeparateBrakingDeceleration`、`Get/SetBrakingDeceleration` |
| 立っているときにかかる下向きの力 | `Get/SetApplyStandingDownwardForce`、`Get/SetStandingDownwardForceScale` |
| 速度の取得 | `GetSpeed()`、`GetForwardSpeed()`、`GetSidewaysSpeed()` |

## ジャンプ

| メンバー |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## 力と速度

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

`forceMode` には `UnityEngine.ForceMode` の整数値を渡してください。

## 位置、回転、テレポート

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

`SignalDiscontinuity()` はローカルプレイヤーの移動の連続性を管理するバージョン番号を進め、位置を直接変更したときに、ほかのシステムが変更前後の位置を補間しないようにします。`TeleportTo` はコントローラー自身のテレポート処理を使います。

## 重力と移動の固定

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

`alignmentMode` には、ゲームの `GravitySystem.PlayerAlignmentMode` の整数値を指定します。`0` は Auto、`1` は Disabled、`2` は Instantly、`3` は Custom です。Custom では `customAlignmentSpeed` が使われます。

`SetImmobilized` はコントローラーに名前付きロックをかけます。別のシステムがプレイヤーの移動を固定していても、そのシステムのロックを上書きせずに使えます。

`Reset()` は傾斜制限、段差、足場の縁での接地、速度、摩擦、ジャンプの設定を既定値に戻し、重力の上書きと移動を固定するロックを解除します。

## サンプル

この低重力エリアでは、中に入ったプレイヤーのジャンプ力と重力を本人のクライアントでだけ変更し、外に出ると元に戻します。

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

## 関連項目

[CVR のホスト関数](cvr-bindings.md)では、`CVR` モジュールのほかの機能を説明します。[CVR Input](cvr-input.md) を使うと、コントローラーを直接操作せず、入力を通じて移動を制御できます。[権限](../permissions.md)も参照してください。
