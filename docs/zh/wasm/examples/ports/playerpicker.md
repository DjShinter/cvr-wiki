---
title: PlayerPicker 移植版
description: "Reimajo 的 PickingAvatarsUp 从 VRChat Udon 移植到 ChilloutVR WASM，被抓起的玩家通过网络消息跟随抓取者。"
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "0154a080d394"
---

原版通过检测手与另一名玩家骨骼之间的距离来抓起对方，并每帧传送对方的原点。CVR WASM 中的客户端只能移动本地玩家，因此移植版调整了移动操作的执行端。抓取者广播消息，告知目标玩家已被抓起，目标客户端上的脚本再将本地玩家移向抓取者。这样既符合安全限制，又能呈现抓起玩家的效果。

## 功能移植对照 [#what-ports-and-what-doesnt]

| 功能 | 移植情况 |
| --- | --- |
| 查找指定半径内最近的玩家 | 已移植，结合 `Player.GetRemotePlayers()` 和 `GetViewPoint().GetPointPosition()` |
| 移动被抓起的玩家 | 已移植，目标客户端收到消息后调用 `LocalPlayer.CharacterController.SetPosition()` 移动本地玩家 |
| 白名单 | 已移植，使用逗号分隔的用户 ID 列表 |
| 手与骨骼之间的距离检测 | 未移植，无法访问远端玩家的骨骼，改用视点估算距离 |
| 旧版虚拟地面支持 | 未移植，CVR 无需此功能 |
| 日志输出及大量重复事件 | 未移植 |

## 移植方案 [#port-strategy]

移植版使用两种网络消息。

| 消息标签 | 载荷 | 发送方向 | 接收端行为 |
| --- | --- | --- | --- |
| `MSG_HOLD` | 目标玩家的网络 ID | 抓取者发给目标玩家 | 目标客户端设置 `beingHeld = true`，开始移动本地玩家 |
| `MSG_RELEASE` | 目标玩家的网络 ID | 抓取者发给目标玩家 | 目标客户端设置 `beingHeld = false`，停止移动本地玩家 |

在目标客户端上，`LateUpdate` 每帧将本地玩家移到 `PlayerPicker` 对象的位置（先将速度清零，再调用 `SetPosition` 和 `SignalDiscontinuity`）。整个移动过程均由目标客户端执行，无需跨客户端的控制权限。

## 移动操作的执行端 [#why-the-inversion-matters]

原版由抓取者一端移动被抓起的玩家，而 CVR 的 `LocalPlayer.CharacterController` 只能移动调用方客户端上的本地玩家。因此，凡是由一名玩家控制另一名玩家移动的玩法，都需要同样调整移动操作的执行端。消息模型详见[网络通信](../../networking.md)。

## 配置方法 [#wiring]

1. 将 `PlayerPicker` 添加到抓取者携带的世界对象上，例如同时配置了 `CVR Pickup Object` 和 `CVR Object Sync` 的对象。目标客户端每帧都会将被抓起的玩家移到这个对象的位置，因此该对象的位置必须在所有客户端更新。玩家持握对象时，Object Sync 会负责同步位置。
2. 在同一对象上添加 `CVR Interactable`（也可使用 UI `Button`），将一个动作的 Method Call 绑定到 `PlayerPicker.OnGrabClicked`，另一个绑定到 `OnReleaseClicked`，例如分别使用 On Pickup Use Down 和 On Pickup Use Up 触发项。将 Broadcast Type 保持为 Local Not Networked，使动作仅在抓取者的客户端执行。
3. 接收端无需额外配置。世界脚本会在每个客户端运行，目标客户端上的 `PlayerPicker` 副本会接收消息并移动本地玩家。
4. 将 `whitelist` 留空可允许所有玩家，或填入以逗号分隔的用户 ID。白名单检查调用 `GetUserId()`，如果用户尚未授予 `AccessUserIdentity` 世界权限，该方法会返回全零 GUID。因此，可在启动时请求一次该权限（参见[世界权限](../../world-permissions.md)），也可将白名单留空。

## 测试方法 [#test-it]

抓取功能使用世界脚本，需要两名玩家进行测试。上传世界，并使用两个客户端加入。将 `PlayerPicker` 对象拿到另一名玩家头部的 `Grab Radius` 范围内（默认 1 米），按下抓取按钮。检测距离以该对象为起点，与抓取者自身的位置无关。在另一个客户端上，该玩家每帧都会移到对象所在位置，因此搬动对象时，被抓起的玩家也会跟随。按下释放按钮即可停止移动。如果填写了 `whitelist`，还要确认白名单之外的玩家无法抓起其他玩家。

## 源码 [#source]

完整脚本见 [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs)。
