---
title: HnFClimbing 移植版
description: 将 HeroesNFools 为 VRChat 编写的 Udon 脚本 HnFClimbing 移植到 CVR WASM，使用 CVRInput 的握持轴和头部视点实现抓墙攀爬。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

HnFClimbing 让 VR 玩家能抓住墙面攀爬。原版通过手柄的握持输入判断何时抓握，并以发起抓握的手作为玩家移动的基准。CVR WASM 提供握持轴（`CVRInput.GripLeft` 和 `CVRInput.GripRight`），但未开放手部 Transform，因此移植版以头部视点（`Player.GetViewPoint()`）为基准，通过 `LocalPlayer.CharacterController` 移动玩家。原版抓住其他玩家的功能需要访问远端 avatar 的骨骼，因此移植版省去了这项功能。

## 功能移植情况 [#what-ports-and-what-doesnt]

| 功能 | 移植情况 |
| --- | --- |
| 握持输入检测 | 支持，通过 `CVRInput.GripLeft` 和 `GripRight` 读取握持输入 |
| 墙面触发器检测 | 支持，通过 `OnPlayerTriggerEnter` 和 `OnPlayerTriggerExit` 检测进出 |
| 抓握期间的玩家移动 | 部分支持，以头部视点近似手部位置，并用 `LocalPlayer.CharacterController.SetPosition` 移动玩家 |
| 体力条与体力恢复 | 支持，二者只涉及数值计算 |
| HUD 附着到手部 | 部分支持，由于脚本无法取得手部 Transform，HUD 改为附着到头部 |
| 玩家缩放同步 | 部分支持，CVR 未提供 avatar 缩放事件 |
| 通过骨骼抓住其他玩家 | 不支持，脚本无法访问远端 avatar 的骨骼 |
| 跳跃高度调整 | 可用 `LocalPlayer.CharacterController.SetJumpImpulse` 实现，移植版未包含此功能 |

## 移植方案 [#port-strategy]

任意玩家进入墙面的触发区域时，都会在墙面上的脚本行为中触发 `OnPlayerTriggerEnter(Player player)`。脚本只处理本地玩家（`LocalPlayer.PlayerObject`）的事件，并用 `insideTrigger` 记录本地玩家是否处于触发区域内。在 `Update` 中，如果 `insideTrigger` 为真，且任意一侧的握持轴值超过阈值，脚本就计算头部视点相对于 `LocalPlayer.CharacterController.GetPosition()` 的偏移，让玩家沿着与偏移变化相反的方向移动同样的距离。由于偏移以玩家位置为参照，脚本自身造成的位移不会计入变化量。

抓握期间，脚本每帧先将速度归零，防止玩家因重力从墙面滑落，再调用 `LocalPlayer.CharacterController.SetPosition(..., false)` 和 `SignalDiscontinuity()`。体力在抓握时逐渐消耗，松开后逐渐恢复。

`HnFStaminaBar` 在每次 `LateUpdate` 中将 `view.GetPointPosition()` 与 `view.GetPointRotation() * headOffset` 相加，据此把 HUD 固定在头部。由于无法取得用于附着的手部 Transform，移植版省去了原版的 `renderOnLeftHand` 选项。

## 场景配置 [#wiring]

1. 为可攀爬的墙面添加碰撞体，设置 `IsTrigger = true`，再添加 `HnFClimbing`。
2. 创建独立的 HUD 根对象并添加 `HnFStaminaBar`，将 `currentStaminaOutput` 和 `maxStaminaOutput` 分别指向世界空间中的 `Text` 组件。如果配置了体力条 Animator，也将其赋给 `staminaGraphicAnimator`。最后，将 HUD 拖到 `HnFClimbing.staminaBar`。
3. 调整 `GripThreshold`（可采用 0.75 作为默认值）、`MaxStamina`（持续抓握的秒数）和 `StaminaRecoveryRate`。

## 源码 [#source]

攀爬脚本见 [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs)，体力条脚本见 [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs)。
