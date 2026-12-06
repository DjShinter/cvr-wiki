---
title: PlayerPicker 移植版
description: Reimajo 的 PickingAvatarsUp 由 VRChat Udon 移植至 CVR WASM，被抓起的玩家收到网络消息后，由本地脚本控制其跟随抓取者。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

原版根据抓取者的手与另一名玩家的骨骼之间的距离判断能否抓取，抓住后每帧传送对方的原点。由于 CVR WASM 只允许客户端移动本地玩家，移植版由抓取者广播抓取消息，再由目标客户端上的脚本将本地玩家移向抓取者，在权限允许的范围内保留抓起玩家的效果。

## 功能移植对照 [#what-ports-and-what-doesnt]

| 原版功能 | 移植情况 |
| --- | --- |
| 在指定半径内查找距离最近的玩家 | 已移植，结合 `Player.GetRemotePlayers()` 和 `GetViewPoint().GetPointPosition()` 查找 |
| 移动被抓取的玩家 | 已移植，目标客户端收到消息后调用 `LocalPlayer.CharacterController.SetPosition()` 移动本地玩家 |
| 白名单 | 已移植，列表中的用户 ID 以逗号分隔 |
| 手与骨骼的距离检测 | CVR WASM 不提供远端玩家的骨骼数据，改用视点估算距离 |
| 旧版虚拟地面支持 | CVR 不需要虚拟地面，因此未移植 |
| 日志输出与高频事件 | 均未移植 |

## 移植方案 [#port-strategy]

抓取者通过两种网络消息控制抓取的开始和结束。

| 消息标签 | 载荷 | 发送方向 | 接收端行为 |
| --- | --- | --- | --- |
| `MSG_HOLD` | 被抓取玩家的网络 ID | 抓取者发给目标玩家 | 目标客户端设置 `beingHeld = true`，开始移动本地玩家 |
| `MSG_RELEASE` | 被抓取玩家的网络 ID | 抓取者发给目标玩家 | 目标客户端设置 `beingHeld = false`，停止移动本地玩家 |

目标客户端在每帧的 `LateUpdate` 中先将本地玩家的速度清零，再调用 `SetPosition` 和 `SignalDiscontinuity`，将本地玩家移到抓取者的 Transform 所在位置。整套移动流程仅在目标客户端执行，无需跨客户端控制玩家。

## 移动操作的执行端 [#why-the-inversion-matters]

原版由抓取者的客户端移动被抓起的玩家，而在 CVR 中，`LocalPlayer.CharacterController` 只能移动调用方的本地玩家。因此，凡是由一名玩家触发另一名玩家移动的玩法，都需要像这个移植版一样，由目标客户端执行移动。消息模型详见[网络通信](../../networking.md)。

## 配置方法 [#wiring]

1. 将 `PlayerPicker` 添加到用于抓取的触发区域或手持道具的根对象上。
2. 将 CCK 按钮或触发区域的相应事件分别绑定到 `OnGrabClicked()` 和 `OnReleaseClicked()`。
3. 沿用同一世界脚本即可，无需单独配置接收端。脚本会在每个客户端上运行，目标客户端上的 `PlayerPicker` 会接收消息并移动本地玩家。
4. 将 `whitelist` 留空以允许所有玩家，或填入以半角逗号分隔的用户 ID。白名单检查通过 `GetUserId()` 获取用户 ID，而在用户尚未授予 `AccessUserIdentity` 世界权限时，该方法只会返回全零 GUID。因此，要么在启动时请求一次该权限（见[世界权限](../../world-permissions.md)），要么将白名单留空。

## 源码 [#source]

移植版的完整脚本见 [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs)。
