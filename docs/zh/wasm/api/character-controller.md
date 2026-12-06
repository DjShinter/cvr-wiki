---
title: LocalPlayer.CharacterController
description: "CVR.LocalPlayer.CharacterController 供 WASM 脚本查询和调整本地玩家的移动状态、跳跃参数、重力和位置。"
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

使用 `CVR.LocalPlayer.CharacterController` 可调整本地玩家的移动方式，从而实现低重力区域、弹跳台、传送和加速等效果。这个静态类提供 138 个宿主函数，涵盖碰撞体形状、接地状态及行走、下落、飞行和游泳的参数，还提供跳跃、施力、传送及重力覆盖等功能。

世界脚本和道具脚本均可使用这组绑定。由于读取方法不执行访问检查，而修改方法只要求所有者匹配 `Any`，当前游戏版本允许任何道具脚本改变本地玩家的移动方式，所有改动都会在世界卸载时重置。

## API 与绑定实现 [#where-it-lives]

| 实现层 | 类型 |
| --- | --- |
| 脚本编译所用的 C# API | `CVR.LocalPlayer` |
| CCK 宿主绑定 | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| 游戏宿主绑定 | `LocalPlayerCharacterControllerBindings` |
| 游戏中的包装类（由绑定调用） | `CVRCharacterController` |

所有导入项均位于 `CVR` 模块，按 `CharacterController_fn_<Method>_<n>` 命名，例如 `TeleportTo` 的两个重载分别对应 `CharacterController_fn_TeleportTo_1` 和 `CharacterController_fn_TeleportTo_2`。

## 访问限制 [#access]

| 方法类别 | 所有者 | 作用域 | 可用范围 |
| --- | --- | --- | --- |
| 读取方法（`Get*`、`Is*`、`Was*`、`Has*`）以及 `ConstrainVectorToPlane` 和 `ConstrainDirectionToPlane` | none | none | 任意脚本均可调用 |
| 其他方法（写入、施力、传送及 `Reset`） | Any | Any | 各客户端上的世界脚本和道具脚本均可调用，当前版本会拒绝 avatar 脚本的调用 |

两个链接器均通过 `BindingManager.BindManualShared` 绑定整个类。当前版本允许世界脚本调用修改方法，道具脚本也可在生成者以外的客户端调用这些方法。因此，道具脚本调用 `SetMaxWalkSpeed` 时，每个加载该道具的客户端都会修改各自本地玩家的控制器。若要让改动只作用于道具生成者，需由脚本自行限制调用，例如先用 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` 检查所有者上下文。

世界卸载时，`WorldManager.OnWorldUnloaded` 会调用 `CVRCharacterController.Reset()` 并恢复其他全局状态，因此调整过的参数不会带入下一个世界。脚本也可主动调用 `Reset()`。

## 碰撞体与接地状态 [#collider-and-grounding]

| 成员 | 说明 |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | 只读 |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | 调用 `Reset` 后，坡度上限恢复为 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | 调用 `Reset` 后，台阶偏移恢复为 0.3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | 调用 `Reset` 后，边缘支撑的偏移和额外高度分别恢复为 0.5 和 0.4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | 先暂停地面约束，再将玩家向上弹起 |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | `Was*` 返回上一个模拟步的状态 |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | 约束玩家在指定平面内移动 |

## 平台与物理交互 [#platforms-and-physics-interaction]

| 成员 |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## 移动速度与摩擦 [#speeds-and-friction]

| 模式或用途 | 成员 |
| --- | --- |
| 行走 | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| 下落 | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| 飞行 | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| 游泳 | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| 制动参数覆盖 | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| 站立时施加的向下力 | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| 速度查询 | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## 跳跃 [#jumping]

| 成员 |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## 施力与速度 [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

为 `forceMode` 传入所需 `UnityEngine.ForceMode` 枚举项对应的整数值。

## 位置、旋转与传送 [#position-rotation-and-teleport]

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

脚本直接改变玩家位置后，可调用 `SignalDiscontinuity()` 递增本地玩家的连续性版本号，使其他系统跳过位置突变前后两点之间的插值。`TeleportTo` 则由控制器自身的传送逻辑处理。

## 重力与移动锁定 [#gravity-and-immobilize]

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

`alignmentMode` 接收游戏枚举 `GravitySystem.PlayerAlignmentMode` 的整数值，其中 `0` 对应 Auto，`1` 对应 Disabled，`2` 对应 Instantly，`3` 对应 Custom（此模式使用 `customAlignmentSpeed`）。

`SetImmobilized` 会在控制器上加一把带名称的锁，因此脚本可以锁定玩家移动，同时保留其他系统施加的移动锁定。

`Reset()` 会恢复坡度上限以及台阶、边缘支撑、速度、摩擦和跳跃的默认设置，同时清除重力覆盖并解除相应的移动锁定。

## 低重力区域示例 [#example]

玩家步入低重力区域时，脚本只在该玩家的客户端调整跳跃和重力，待玩家离开区域后再重置这些设置。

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

## 相关页面 [#related]

[CVR 宿主函数](cvr-bindings.md)介绍 `CVR` 模块的其余接口。[CVR 输入](cvr-input.md)介绍如何通过输入驱动移动，无需直接操作控制器。访问限制详见[权限](../permissions.md)。
