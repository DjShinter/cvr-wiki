---
title: LocalPlayer.CharacterController
description: "LocalPlayer.CharacterController 读取和调整本地玩家移动：速度、摩擦、跳跃、重力、施力、传送和移动锁定。"
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "83fdd653a7cc"
---

`CVR.LocalPlayer.CharacterController` 可调整本地玩家的移动方式，用于实现低重力区域、弹跳台、加速、传送，以及调整游泳和飞行参数。这个静态类包含 138 个成员，始终作用于执行该行代码的客户端上的本地玩家。

## 适用范围与作用对象 [#where-it-works-and-whom-it-moves]

所有读取方法（`Get*`、`Is*`、`Was*`、`Has*`，以及 `ConstrainVectorToPlane` 和 `ConstrainDirectionToPlane`）均适用于世界、道具和 avatar 脚本。所有修改方法（写入、施力、传送、`PauseGroundConstraint`、`Reset`）均适用于世界和道具脚本，在当前游戏版本中，avatar 脚本调用这些方法会抛出异常。

调用只会改变本地玩家，但世界脚本会在每个客户端上运行，道具脚本也会在每个允许运行该脚本的客户端上运行。因此，在道具脚本中无条件调用 `SetMaxWalkSpeed(6f)`，会在各客户端上分别改变运行该道具脚本的玩家的速度。游戏并不限制这些调用只能来自世界或道具生成者。需要由脚本自行判断调用条件，例如在触发器事件中比较 `player == LocalPlayer.PlayerObject`。若道具应仅影响生成者，则检查 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`（在世界中该调用返回 `Any`，而非 `Self`）。

玩家离开世界时，游戏会调用 `Reset()`，因此调整后的参数不会带入下一个世界。在当前世界内，这些参数会一直保留，直到脚本将其改回、调用 `Reset()` 或执行 `CVRWorld` 的写入方法（见下文）。与 Unity 中的其他参数一样，距离以米为单位，速度以米每秒为单位，时间以秒为单位。

## 世界的移动设置 [#the-worlds-movement-settings]

世界的 `CVRWorld` 组件也会写入其中一些值（参见 [CVRWorld](/cck/components/cvr-world#advanced-settings-movement-and-gravity)）。启用 Advanced Settings 后，Base Movement Speed 设置行走、游泳和飞行速度，Jump Height 设置跳跃冲量，数值为高度乘以 36 后的平方根。默认高度为 1 时冲量为 6，高度为 2 时约为 8.5。未启用 Advanced Settings 时，组件会分别写入 2 和 6。世界加载时，以及 UnityEvent 每次调用 `ApplyMovementSettings` 或 `CVRWorld` 的写入方法（如 `SetBaseMovementSpeed`、`SetJumpHeight`、`SetGravity`）时，组件都会重新写入这四个值，覆盖脚本先前设置的值。

`Reset()` 会写入下表中的游戏默认值，而非恢复 `CVRWorld` 设置的值。如果世界有自定义移动设置，应在修改前通过读取方法保存原值，并在需要恢复时自行写回。

这些速度均为基础速度。玩家冲刺时，行走和游泳速度会乘以世界的 Sprint Multiplier（默认为 2）。蹲下和趴下时则分别使用 Crouch 和 Prone 倍率（0.5 和 0.3），全身追踪模式除外。玩家横向移动或处于空中时，还会应用 Strafe 和 In-Air Movement 倍率。飞行速度会乘以 Fly Multiplier（默认为 5，在 VR 中，除非开启 VR Fast Flight，否则仅在按住跳跃键时生效），冲刺时再乘以 2.5。因此，在默认倍率下，调用 `SetMaxFlySpeed(10f)` 可让桌面模式玩家以 50 m/s 飞行，冲刺时可达 125 m/s。如果玩家在游戏设置中启用了 Scale Movement Speed with Avatar Scale，所有速度还会乘以限制在 0.05 到 1 之间的 `LocalPlayer.GetPlaySpaceScale()`，因此使用小体型 avatar 时移动较慢。

## 碰撞体与接地状态 [#collider-and-ground]

| 设置 | 读取 | 写入 | `Reset()` 设置的值 |
| --- | --- | --- | --- |
| 碰撞体中心 | `Vector3 GetColliderCenterWorld()`, `Vector3 GetColliderCenterLocal()` | | |
| 碰撞体尺寸 | `float GetColliderRadius()`, `float GetColliderHeight()` | | |
| 移动中心 | `Vector3 GetWorldCenter()` | | |
| 移动胶囊体 | `float GetMovementRadius()`, `float GetMovementHeight()` | `SetMovementRadius(float radius)`, `SetMovementHeight(float height)` | 不重置 |
| 坡度上限（度） | `float GetSlopeLimit()` | `SetSlopeLimit(float slopeLimit)` | `70` |
| 坡度上限覆盖 | `bool GetSlopeLimitOverride()` | `SetSlopeLimitOverride(bool value)` | `false` |
| 台阶高度 | `float GetStepOffset()` | `SetStepOffset(float stepOffset)` | `0.3681` |
| 边缘支撑偏移 | `float GetPerchOffset()` | `SetPerchOffset(float perchOffset)` | `0.5` |
| 边缘支撑额外高度 | `float GetPerchAdditionalHeight()` | `SetPerchAdditionalHeight(float perchAdditionalHeight)` | `0.4` |
| 玩家发生碰撞的层 | `int GetCollisionLayers()` | `SetCollisionLayers(int layerMask)` | 不重置 |
| 使玩家保持贴地 | `bool GetConstrainToGround()` | `SetConstrainToGround(bool value)` | `true` |

| 接地状态（只读） | 含义 |
| --- | --- |
| `bool IsOnGround()`, `bool WasOnGround()` | 当前或上一个移动步是否接触地面 |
| `bool IsOnWalkableGround()`, `bool WasOnWalkableGround()` | 是否接触坡度不超过上限的地面 |
| `bool IsGrounded()`, `bool WasGrounded()` | 是否站在可行走的地面上 |
| `Vector3 GetLandedVelocity()` | 上次落地时的速度 |
| `bool IsConstrainedToGround()`, `bool IsGroundConstraintPaused()`, `float GetUnconstrainedTimer()` | 地面约束的状态 |

`void PauseGroundConstraint(float seconds = 0.1f)` 允许玩家在指定时间内离开地面。将玩家向上弹起或推动之前，应先调用该方法，否则控制器会使玩家保持贴地。

| 平面约束 | 含义 |
| --- | --- |
| `void SetPlaneConstraint(Vector3 planeNormal)` | 将移动限制在具有指定法线的平面内，例如侧视玩法可使用 `Vector3.forward` |
| `void ResetPlaneConstraint()` | 解除平面约束，`Reset()` 也会解除该约束 |
| `bool IsConstrainedToPlane()`, `Vector3 GetPlaneConstraintNormal()` | 当前平面约束的状态 |
| `Vector3 ConstrainVectorToPlane(Vector3 vector)`, `Vector3 ConstrainDirectionToPlane(Vector3 direction)` | 将传入的向量投影到该平面上 |

## 平台与物理对象 [#platforms-and-physics-objects]

| 设置 | 读取 | 写入 | `Reset()` 设置的值 |
| --- | --- | --- | --- |
| 随脚下平台移动 | `bool GetImpartPlatformMovement()` | `SetImpartPlatformMovement(bool value)` | `true` |
| 随平台旋转 | `bool GetImpartPlatformRotation()` | `SetImpartPlatformRotation(bool value)` | `true` |
| 离开平台时保留平台速度 | `bool GetImpartPlatformVelocity()` | `SetImpartPlatformVelocity(bool value)` | `true` |
| 推动刚体 | `bool GetEnablePhysicsInteraction()` | `SetEnablePhysicsInteraction(bool value)` | `true` |
| 推力强度 | `float GetPushForceScale()` | `SetPushForceScale(float pushForceScale)` | `1` |

`void IgnoreCollision(Collider collider, bool ignore)` 可让玩家穿过指定的碰撞体，或恢复与该碰撞体的碰撞。

## 移动速度与摩擦 [#speeds-and-friction]

| 设置 | 读取 | 写入 | `Reset()` 设置的值 |
| --- | --- | --- | --- |
| 行走速度 | `float GetMaxWalkSpeed()` | `SetMaxWalkSpeed(float maxWalkSpeed)` | `2` |
| 模拟输入下的最低行走速度 | `float GetMinAnalogWalkSpeed()` | `SetMinAnalogWalkSpeed(float minAnalogWalkSpeed)` | `0` |
| 加速度 | `float GetMaxAcceleration()` | `SetMaxAcceleration(float maxAcceleration)` | `25` |
| 行走时的制动减速度 | `float GetBrakingDecelerationWalking()` | `SetBrakingDecelerationWalking(float brakingDecelerationWalking)` | `25` |
| 地面摩擦 | `float GetGroundFriction()` | `SetGroundFriction(float groundFriction)` | `8` |
| 下落速度上限 | `float GetMaxFallSpeed()` | `SetMaxFallSpeed(float maxFallSpeed)` | `40` |
| 下落时的制动减速度 | `float GetBrakingDecelerationFalling()` | `SetBrakingDecelerationFalling(float brakingDecelerationFalling)` | `0` |
| 下落时的侧向摩擦 | `float GetFallingLateralFriction()` | `SetFallingLateralFriction(float fallingLateralFriction)` | `0` |
| 空中控制 | `float GetAirControl()` | `SetAirControl(float airControl)` | `1` |
| 飞行速度 | `float GetMaxFlySpeed()` | `SetMaxFlySpeed(float maxFlySpeed)` | `2` |
| 飞行时的制动减速度 | `float GetBrakingDecelerationFlying()` | `SetBrakingDecelerationFlying(float brakingDecelerationFlying)` | `20` |
| 飞行摩擦 | `float GetFlyingFriction()` | `SetFlyingFriction(float flyingFriction)` | `0.5` |
| 游泳速度 | `float GetMaxSwimSpeed()` | `SetMaxSwimSpeed(float maxSwimSpeed)` | `2` |
| 游泳时的制动减速度 | `float GetBrakingDecelerationSwimming()` | `SetBrakingDecelerationSwimming(float brakingDecelerationSwimming)` | `4` |
| 游泳摩擦 | `float GetSwimmingFriction()` | `SetSwimmingFriction(float swimmingFriction)` | `0.5` |
| 浮力 | `float GetBuoyancy()` | `SetBuoyancy(float buoyancy)` | `1` |
| 使用独立的制动摩擦 | `bool GetUseSeparateBrakingFriction()` | `SetUseSeparateBrakingFriction(bool value)` | `false` |
| 制动摩擦 | `float GetBrakingFriction()` | `SetBrakingFriction(float brakingFriction)` | `0` |
| 使用独立的制动减速度 | `bool GetUseSeparateBrakingDeceleration()` | `SetUseSeparateBrakingDeceleration(bool value)` | `false` |
| 制动减速度 | `float GetBrakingDeceleration()` | `SetBrakingDeceleration(float brakingDeceleration)` | `0` |
| 向玩家站立的物体施加向下的力 | `bool GetApplyStandingDownwardForce()` | `SetApplyStandingDownwardForce(bool value)` | `true` |
| 向下力的强度 | `float GetStandingDownwardForceScale()` | `SetStandingDownwardForceScale(float standingDownwardForceScale)` | `0.2` |

可通过 `float GetSpeed()`、`float GetForwardSpeed()`、`float GetSidewaysSpeed()` 和 `float GetFallingTime()` 读取当前移动状态。

## 跳跃 [#jumping]

| 设置 | 读取 | 写入 | `Reset()` 设置的值 |
| --- | --- | --- | --- |
| 允许跳跃 | `bool GetCanEverJump()` | `SetCanEverJump(bool value)` | `true` |
| 落地前可跳跃的次数 | `int GetJumpMaxCount()` | `SetJumpMaxCount(int jumpMaxCount)` | `1` |
| 跳跃冲量 | `float GetJumpImpulse()` | `SetJumpImpulse(float jumpImpulse)` | `6` |
| 增加跳跃高度的最长按键时间 | `float GetJumpMaxHoldTime()` | `SetJumpMaxHoldTime(float jumpMaxHoldTime)` | `0` |
| 落地前提前按下跳跃键仍有效的时间 | `float GetJumpMaxPreGroundedTime()` | `SetJumpMaxPreGroundedTime(float jumpMaxPreGroundedTime)` | `0` |
| 离地后延迟按下跳跃键仍有效的时间 | `float GetJumpMaxPostGroundedTime()` | `SetJumpMaxPostGroundedTime(float jumpMaxPostGroundedTime)` | `0` |

`float GetJumpInputHoldTime()`、`float GetJumpForceTimeRemaining()` 和 `int GetJumpCurrentCount()` 返回当前跳跃的状态。调用 `SetJumpMaxCount(2)` 即可让玩家进行二段跳。

## 施力与速度 [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

为 `forceMode` 传入由 `UnityEngine.ForceMode` 转换而来的 `int` 值，其中 `(int)ForceMode.Force` 为 0，`Impulse` 为 1，`VelocityChange` 为 2，`Acceleration` 为 5。`LaunchCharacter` 将 `launchVelocity` 加到玩家当前速度上。对应标志为真时，则直接替换该方向的速度分量（垂直或水平分量）。

这个弹跳台示例是挂在触发器碰撞体上的世界脚本，会在踏上弹跳台的玩家自己的客户端上将该玩家弹起：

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

## 位置、旋转与传送 [#position-rotation-and-teleport]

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

`GetPosition()` 返回玩家的位置，在桌面模式下为玩家对象的位置，在 VR 中为头显正下方的地面位置。`GetRotation()` 返回桌面模式下玩家对象的旋转，或 VR 中头显的朝向。

| 调用 | 用途 |
| --- | --- |
| `TeleportTo` | 将玩家移至 `position`，清除作用力和玩家此前站立的平台，除非 `preserveVelocity` 为真，否则将速度清零。`updateGround` 用于在新位置检测地面。使用 `interpolate: false` 时，其他玩家会看到玩家瞬间移至目标位置。使用 `true` 时，不带旋转参数的重载可让其他玩家看到平滑的移动，带旋转参数的重载始终表现为瞬移 |
| `MoveTo`、`OffsetBy` | 将玩家移至 `position` 或按 `offset` 移动，保留原速度 |
| `SetPosition`、`SetRotation`、`SetPositionAndRotation` | 直接设置控制器，不进行 `TeleportTo` 和 `MoveTo` 所做的 VR 位置修正，因此 VR 玩家最终的位置会产生与活动空间偏移量相等的偏差 |
| `SignalDiscontinuity()` | 让其他玩家的客户端在脚本通过其他方式使玩家位置突变时，跳过突变前后的平滑插值 |

如果目标距世界原点超过 50,000 m，或目标坐标不是数值，`TeleportTo`、`MoveTo` 和 `OffsetBy` 会拒绝移动玩家，改为在日志中写入 `Attempted to teleport further than the maximum allowed bounds.` 或 `Attempted to move player further than the maximum allowed bounds.`。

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

`SetOverrideGravity` 会覆盖玩家受到的重力，包括重力区域提供的重力，直到调用 `ResetOverrideGravity()`。`alignmentMode` 指定玩家如何调整朝向以适应重力，`0` 为自动调整，`1` 为不调整，`2` 为立即调整，`3` 为按 `customAlignmentSpeed` 调整。

`SetImmobilized(true)` 会锁定玩家移动，该锁定可与游戏自身因其他原因施加的移动锁定同时生效，不会覆盖已有锁定。当前客户端上的所有脚本（包括世界脚本和所有已加载的道具脚本）共用这一移动锁定。任意脚本调用 `SetImmobilized(false)` 或 `Reset()` 都会解除它，因此道具也能解除世界脚本对玩家施加的移动锁定。`GetImmobilize()` 在共用锁定生效时返回 `1`，仅有其他移动锁定生效时返回 `2`，完全没有移动锁定时返回 `0`。如果世界必须持续锁定玩家移动，应检查 `GetImmobilize()` 并重新设置锁定。

`Reset()` 会写入上表所列的数值，清除重力覆盖和平面约束，并解除脚本共用的移动锁定。移动胶囊体和碰撞层保持原样。

## 示例 [#example]

这个低重力区域示例是挂在触发器碰撞体上的世界脚本。玩家进入区域时，脚本会在该玩家自己的客户端上修改跳跃参数和重力，离开区域时恢复相应设置：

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

使用 Build & Test 测试该区域。通过 Build & Test 运行世界时，本地测试实例中只有一名玩家。若要确认第二名玩家仅在自己进入区域时才会受到影响，需要上传世界，再通过第二个客户端加入同一实例。

## 相关页面 [#related]

[CVR API](cvr-bindings.md#localplayer)介绍 `LocalPlayer` 的其余接口，包括 `Respawn()`。[CVR 输入](cvr-input.md)介绍如何通过输入驱动移动，而无需直接操作控制器。[事件](../events.md)列出触发器事件。
