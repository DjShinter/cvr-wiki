---
title: OpenFlight 移植版
description: 将 Mattshark89 为 VRChat 编写的 Udon 脚本 OpenFlight 移植到 CVR WASM，保留飞行模式逻辑，省去依赖手部速度的挥翼升力模型。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

原版 OpenFlight 根据手部位置的变化判断挥翼动作，检测到挥翼时便施加向上的冲量，大小与手部速度成正比。由于 CVR WASM 未向脚本开放手部 Transform，移植版无法复现这种升力模型。移植版保留了判断哪些玩家可以飞行、何时可以飞行的逻辑，包括 `FlightMode` 状态机、avatar 白名单检测以及 `CanFly` 和 `CannotFly` 的调用入口，并加入由 `CVRInput` 输入轴驱动的 `SimpleHoverFlight` 作为替代的飞行方式。

## 功能移植情况 [#what-ports-and-what-doesnt]

| 功能 | 移植情况 | 说明 |
| --- | --- | --- |
| `FlightMode` 枚举与状态机 | 已移植 | 完整沿用原版逻辑 |
| `AvatarDetection` 白名单 | 已移植 | 改用 `Player.GetWornAvatar().GetContentId()` 返回的 CVR avatar 内容 ID 匹配白名单 |
| 通过 `SwitchFlight(bool)` 切换子对象的激活状态 | 已移植 | 保留通过 `SetActive(bool)` 切换的做法 |
| `WingFlightPlusGlide` 的挥翼升力 | 未移植 | 依赖手部速度，而脚本无法获取该数据 |
| 仅限 VR 的飞行模式 | 部分移植 | CVR 没有与 `IsUserInVR()` 直接对应的接口，但桌面模式下 `LocalPlayer.GetPlaySpaceOffset()` 始终返回 `Vector3.zero`，VR 模式下通常返回非零的活动空间偏移，因此可以据此估计玩家是否处于 VR 模式。如果 VR 玩家恰好位于追踪空间中心，返回值也会为零，直到玩家移动。 |
| 在运行时下载 JSON 格式的 avatar 白名单 | 未移植 | 世界权限提供 HTTP 权限标志（`HttpApiAllowed`），具体下载逻辑由创作者自行实现 |

## 移植方案 [#port-strategy]

原版包含三个必需的运行时脚本（`OpenFlight.cs`、`AvatarDetection.cs`、`WingFlightPlusGlide.cs`），另有多个负责 UI、集成和日志的辅助脚本。移植版同样包含三个运行时脚本，其中 `OpenFlight` 沿用原版结构，负责状态机和各脚本之间的连接。`AvatarDetection` 保留公有入口 `ReevaluateFlight()`，并在 Inspector 中以固定的 `string[]` 配置白名单。`SimpleHoverFlight` 取代了 `WingFlightPlusGlide`，根据 `CVRInput.Movement` 以及 `Jump` 和 `Sprint` 按钮的输入计算速度，用 `LocalPlayer.CharacterController.GetRotation()` 返回的旋转值调整速度方向，再调用 `LocalPlayer.CharacterController.SetVelocity()` 设置速度。

移植版省去了 `PoolController`、`PlayerInfoStore`、整套 UI 和与 `CyanPlayerObjectPool` 的集成。这些脚本用于同步 VRChat 的玩家池，在 CVR 中没有直接对应的机制。

## 场景配置 [#wiring]

1. 将 `OpenFlight` 添加到空的根对象，并确保根对象在世界空间中的缩放为 1。
2. 在一个子对象上添加 `SimpleHoverFlight`，再将该子对象赋给 `OpenFlight.wingedFlight`。
3. 在另一个游戏对象上添加 `AvatarDetection`，将该组件赋给 `OpenFlight.avatarDetection`，并在 `flightWhitelist` 中填入 avatar 内容 ID。
4. 在玩家更换 avatar 时调用 `avatarDetection.ReevaluateFlight()`。由于脚本收不到 avatar 更换事件，可通过按钮、定时器或 `OnPlayerRespawned` 触发调用。

## 源码 [#source]

移植版的三个脚本为 [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs)、[`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) 和 [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs)。
