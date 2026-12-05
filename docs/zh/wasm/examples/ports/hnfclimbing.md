---
title: HnFClimbing 移植版
description: 将 HeroesNFools 的 VRChat Udon 脚本 HnFClimbing 移植到 CVR WASM，通过 CVRInput 的握持轴和头部视点实现抓墙攀爬。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

HnFClimbing 让 VR 玩家可以抓住墙面攀爬。它检测手柄的握持输入，并将玩家的移动基准固定在发起抓握的那只手上。CVR WASM 开放了握持轴（`CVRInput.GripLeft`、`CVRInput.GripRight`），但没有开放手部 Transform，因此移植版用头部视点（`Player.GetViewPoint()`）代替手部，并通过 `LocalPlayer.CharacterController` 移动玩家。移植版去掉了抓住其他玩家的功能，因为它需要访问远端角色的骨骼。

## 功能移植情况

| 功能 | 移植情况 |
| --- | --- |
| 握持检测 | 支持，使用 `CVRInput.GripLeft` 和 `GripRight` |
| 墙面触发器检测 | 支持，使用 `OnPlayerTriggerEnter` 和 `OnPlayerTriggerExit` |
| 抓握期间移动玩家 | 部分支持，用头部视点代替手部，通过 `LocalPlayer.CharacterController.SetPosition` 移动玩家 |
| 体力条和体力恢复 | 支持，只需做数值计算 |
| HUD 固定到手部 | 部分支持，改为固定到头部，因为手部 Transform 未开放 |
| 同步玩家缩放 | 部分支持，CVR 没有角色缩放事件 |
| 按骨骼抓住其他玩家 | 不支持，无法访问远端角色的骨骼 |
| 调整跳跃高度 | 可以通过 `LocalPlayer.CharacterController.SetJumpImpulse` 实现，移植版未加入此功能 |

## 移植方案

任意玩家进入墙面的触发区域时，墙面上的脚本行为都会收到 `OnPlayerTriggerEnter(Player player)`。脚本只处理本地玩家（`LocalPlayer.PlayerObject`）的事件，并用 `insideTrigger` 记录玩家是否在触发区域内。在 `Update` 中，如果 `insideTrigger` 为真，且任意一侧的握持轴超过阈值，脚本就计算头部视点相对于 `LocalPlayer.CharacterController.GetPosition()` 的偏移，按偏移量变化的反方向移动玩家。用相对于玩家的位置计算偏移，脚本自身造成的移动就不会算进变化量。

抓握期间，脚本每帧先把速度归零，避免重力让玩家从墙面滑落，然后调用 `LocalPlayer.CharacterController.SetPosition(..., false)` 和 `SignalDiscontinuity()`。抓握时消耗体力，松开后恢复。

HUD（`HnFStaminaBar`）每次执行 `LateUpdate` 时，都会用 `view.GetPointPosition()` 加上 `view.GetPointRotation() * headOffset`，把自己固定在头部。由于没有可用于附着的手部 Transform，移植版去掉了原版的 `renderOnLeftHand` 选项。

## 配置方法

1. 在可攀爬墙面上加一个碰撞体，将它设为 `IsTrigger = true`，再添加 `HnFClimbing`。
2. 创建独立的 HUD 根对象并添加 `HnFStaminaBar`。给 `currentStaminaOutput` 和 `maxStaminaOutput` 分配世界空间中的 `Text` 组件。如果你有体力条动画，也给 `staminaGraphicAnimator` 赋值。然后把这个 HUD 拖到 `HnFClimbing.staminaBar`。
3. 调整 `GripThreshold`（默认可用 0.75）、`MaxStamina`（可持续抓握的秒数）和 `StaminaRecoveryRate`。

## 源码

移植版的脚本是 [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) 和 [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs)。
