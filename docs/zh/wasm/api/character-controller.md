---
title: LocalPlayer.CharacterController
description: "通过 CVR.LocalPlayer.CharacterController，WASM 脚本可以读取和调整本地玩家的移动、跳跃、重力和位置。"
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

用 `CVR.LocalPlayer.CharacterController` 可以改变本地玩家的移动方式，实现低重力区域、弹跳台、传送或加速等效果。这个静态类有 138 个宿主函数，涵盖碰撞体形状、接地状态、行走、下落、飞行和游泳参数，以及跳跃、施力、传送和重力覆盖。

世界脚本和道具脚本都能使用这组绑定。读取方法不做访问检查，修改方法只检查所有者是否符合 `Any`，因此在这个版本中，任何道具脚本都可以改变本地玩家的移动方式。世界卸载时，这些调整都会重置。

## 实现位置

| 层级 | 类型 |
| --- | --- |
| 编译时使用的 C# API | `CVR.LocalPlayer` |
| CCK 宿主绑定 | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| 游戏宿主绑定 | `LocalPlayerCharacterControllerBindings` |
| 绑定调用的游戏包装类 | `CVRCharacterController` |

导入项位于 `CVR` 模块，命名格式为 `CharacterController_fn_<Method>_<n>`。因此，`TeleportTo` 的两个重载对应 `CharacterController_fn_TeleportTo_1` 和 `CharacterController_fn_TeleportTo_2`。

## 访问范围

| 类别 | 所有者 | 作用域 | 效果 |
| --- | --- | --- | --- |
| 读取方法（`Get*`、`Is*`、`Was*`、`Has*`）以及 `ConstrainVectorToPlane` 和 `ConstrainDirectionToPlane` | none | none | 所有脚本都能调用 |
| 其他方法（写入、施力、传送和 `Reset`） | Any | Any | 所有客户端上的世界脚本和道具脚本都能调用。这个版本拒绝角色脚本的调用 |

两个链接器都绑定了整个类（`BindingManager.BindManualShared`）。这个游戏版本允许世界脚本和任意客户端上的道具脚本调用修改方法。这对道具尤其重要：如果道具脚本调用 `SetMaxWalkSpeed`，每个加载该道具的客户端都会执行这次调用，并修改各自本地玩家的控制器。如果你只想影响生成者，请在脚本中加上判断，例如 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`。

`WorldManager.OnWorldUnloaded` 会调用 `CVRCharacterController.Reset()`，同时恢复其他全局状态，这样你调整的参数就不会带到下一个世界。脚本也可以主动调用 `Reset()`。

## 碰撞体与接地状态

| 成员 | 说明 |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | 只读 |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset` 会将坡度上限恢复为 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset` 会恢复为 0.3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset` 会分别恢复为 0.5 和 0.4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | 向上弹起玩家之前，先暂停地面约束 |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | `Was*` 对应上一个模拟步 |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | 将移动限制在一个平面内 |

## 平台与物理交互

| 成员 |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## 速度与摩擦

| 模式 | 成员 |
| --- | --- |
| 行走 | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| 下落 | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| 飞行 | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| 游泳 | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| 制动参数覆盖 | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| 站立时的向下作用力 | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| 速度读取 | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## 跳跃

| 成员 |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## 施力与速度

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

`forceMode` 传入 `UnityEngine.ForceMode` 对应的整数值。

## 位置、旋转与传送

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

`SignalDiscontinuity()` 会递增本地玩家的连续性版本号，避免其他系统对你手动造成的位置突变做插值。`TeleportTo` 则走控制器自身的传送逻辑。

## 重力与移动锁定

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

`alignmentMode` 取游戏中 `GravitySystem.PlayerAlignmentMode` 的整数值。`0` 对应 Auto，`1` 对应 Disabled，`2` 对应 Instantly，`3` 对应 Custom（使用 `customAlignmentSpeed`）。

`SetImmobilized` 会在控制器上加一把命名锁，因此它能与其他限制玩家移动的系统同时生效，各自的锁互不覆盖。

`Reset()` 会恢复坡度、迈步、边缘支撑、速度、摩擦和跳跃参数的默认值，清除重力覆盖，并解除移动锁定。

## 示例

这个低重力区域只在进入区域的玩家自己的客户端上调整跳跃和重力，并在该玩家离开时重置。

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

## 相关页面

[CVR 宿主函数](cvr-bindings.md)介绍了 `CVR` 模块的其他部分。[CVR 输入](cvr-input.md)介绍了如何通过输入驱动移动。另见[权限](../permissions.md)。
