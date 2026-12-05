---
title: PlayerPicker 移植版
description: 将 Reimajo 的 VRChat Udon 脚本 PickingAvatarsUp 移植到 CVR WASM，让被抓起的玩家收到网络消息后主动跟随抓取者。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

原版会检测手与其他玩家骨骼之间的距离，抓住玩家后每帧传送其原点。CVR WASM 中每个客户端只能移动自己的本地玩家，因此移植版把移动逻辑放到了被抓取的一端。抓取者广播一条「你被抓住了」的消息，目标客户端上的脚本收到后，就把本地玩家移到抓取者身边。这样既符合客户端的权限限制，也保留了抓起玩家的效果。

## 功能移植情况

| 功能 | 移植情况 |
| --- | --- |
| 查找指定半径内最近的玩家 | 已移植，使用 `Player.GetRemotePlayers()` 和 `GetViewPoint().GetPointPosition()` |
| 移动被抓起的玩家 | 已移植，目标收到消息后通过 `LocalPlayer.CharacterController.SetPosition()` 移动自己 |
| 白名单 | 已移植，使用以逗号分隔的用户 ID 列表 |
| 检测手与骨骼之间的距离 | 未直接移植，远端玩家的骨骼未开放，改用视点近似 |
| 旧版虚拟地面支持 | 未移植，CVR 无需此功能 |
| 日志和高频事件 | 未移植 |

## 移植方案

移植版使用两种网络消息。

| 标签 | 载荷 | 发送方向 | 接收端行为 |
| --- | --- | --- | --- |
| `MSG_HOLD` | 目标的网络 ID | 从抓取者发给目标 | 目标设置 `beingHeld = true`，开始自行移动 |
| `MSG_RELEASE` | 目标的网络 ID | 从抓取者发给目标 | 目标设置 `beingHeld = false`，停止自行移动 |

在目标客户端上，`LateUpdate` 每帧将本地玩家移到抓取者的 Transform 所在位置。它先清零速度，再调用 `SetPosition` 和 `SignalDiscontinuity`。这些操作全在目标客户端执行，无需把移动权限交给其他客户端。

## 为什么由目标自行移动

原版在抓取者一端移动被抓起的玩家。在 CVR 中，`LocalPlayer.CharacterController` 只能移动发起调用的客户端上的本地玩家。凡是让一个玩家移动另一个玩家的玩法，都要改由目标客户端执行移动。[网络通信](../../networking.md) 详细介绍了这种消息模型。

## 配置方法

1. 把 `PlayerPicker` 挂到用于抓取的触发器区域或手持道具的根对象上。
2. 把 CCK 按钮或触发器区域的事件接到 `OnGrabClicked()` 和 `OnReleaseClicked()`。
3. 接收端无需额外配置。世界脚本在每个客户端上运行，目标客户端上的 `PlayerPicker` 会收到消息并移动自己的本地玩家。
4. 将 `whitelist` 留空以允许所有玩家，或者填入以半角逗号分隔的用户 ID。白名单检查会调用 `GetUserId()`。如果用户未授予 `AccessUserIdentity` 世界权限，该方法会返回全零 GUID。使用白名单时，在启动时请求一次该权限，详见 [世界权限](../../world-permissions.md)。

## 源码

完整脚本见 [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs)。
