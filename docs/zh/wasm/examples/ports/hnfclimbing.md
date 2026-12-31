---
title: HnFClimbing 移植版
description: "HeroesNFools 的 HnFClimbing（VRChat Udon）移植到 CVR WASM，以 CVRInput 握持轴和头部视点实现抓握攀爬。"
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "6dd076a053da"
---

HnFClimbing 让 VR 玩家能够抓住墙面攀爬。它通过手柄的握持输入检测抓握动作，并以开始抓握的那只手作为玩家移动的参照点。CVR WASM 开放了握持轴（`CVRInput.GripLeft`、`CVRInput.GripRight`），但没有开放手部 Transform，因此移植版以头部视点（`Player.GetViewPoint()`）代替手部位置，并通过 `LocalPlayer.CharacterController` 移动玩家。原版中抓住其他玩家的功能需要访问远端骨骼，因此移植版省去了该功能。

## 功能移植情况 [#what-ports-and-what-doesnt]

| 功能 | 移植情况 |
| --- | --- |
| 握持输入检测 | 支持，使用 `CVRInput.GripLeft` 和 `GripRight` |
| 墙面触发器检测 | 支持，使用 `OnPlayerTriggerEnter` 和 `OnPlayerTriggerExit` |
| 抓握期间的玩家移动 | 部分支持，以头部视点近似手部位置，通过 `LocalPlayer.CharacterController.SetPosition` 移动玩家 |
| 体力条、体力恢复 | 支持，只涉及数值计算 |
| HUD 附着到手部 | 部分支持，改为附着到头部，因为脚本无法访问手部 Transform |
| 玩家缩放同步 | 部分支持，CVR 没有 avatar 缩放事件 |
| 通过骨骼抓住其他玩家 | 不支持，无法访问远端骨骼 |
| 跳跃高度调整 | 可通过 `LocalPlayer.CharacterController.SetJumpImpulse` 实现，移植版未包含此功能 |

## 移植方案 [#port-strategy]

任意玩家进入墙面的触发区域时，墙面上的脚本行为都会触发 `OnPlayerTriggerEnter(Player player)`。脚本只处理本地玩家（`LocalPlayer.PlayerObject`）的事件，用 `insideTrigger` 记录本地玩家是否在触发区域内。在 `Update` 中，只要 `insideTrigger` 为真且一侧握持轴的值超过阈值，脚本就会测量头部视点相对于 `LocalPlayer.CharacterController.GetPosition()` 的偏移，并根据该偏移的变化量反向移动玩家。由于以玩家位置为参照进行测量，脚本造成的玩家位移不会计入变化量。

抓握期间，脚本每帧都将速度归零，防止玩家因重力从墙面滑落，然后调用 `LocalPlayer.CharacterController.SetPosition(..., false)` 和 `SignalDiscontinuity()`。抓握时体力逐渐消耗，未抓握时则逐渐恢复。

HUD（`HnFStaminaBar`）在每次 `LateUpdate` 中根据 `view.GetPointPosition()` 加上 `view.GetPointRotation() * headOffset` 得出的位置，将自身固定在头部。由于没有可供附着的手部 Transform，移植版取消了原版的 `renderOnLeftHand` 选项。

## 场景配置 [#wiring]

1. 在可攀爬的墙面上添加碰撞体，设置 `IsTrigger = true`，再添加 `HnFClimbing`。
2. 创建独立的 HUD 根对象，添加 `HnFStaminaBar`。为 `currentStaminaOutput` 和 `maxStaminaOutput` 指定世界空间中的 `Text` 组件，如有体力条 Animator，也将其指定给 `staminaGraphicAnimator`，然后将 HUD 拖入 `HnFClimbing.staminaBar`。
3. 调整 `GripThreshold`（建议默认值为 0.75）、`MaxStamina`（可持续抓握的秒数）和 `StaminaRecoveryRate`。

## 测试 [#test-it]

攀爬脚本用于世界。使用 CCK 构建界面中的 Build & Test，并在 VR 中测试：走入墙面的触发区域，将握持键按至握持轴值超过阈值，然后向下移动头部，玩家就会沿墙面上升。抓握期间体力条会逐渐耗尽，松开后则会恢复。体力耗尽时，玩家会掉落。

## 源码 [#source]

移植版包括 [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) 和 [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs)。
