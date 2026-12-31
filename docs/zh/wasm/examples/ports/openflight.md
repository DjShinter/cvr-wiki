---
title: OpenFlight 移植版
description: "Mattshark89 的 OpenFlight（VRChat Udon）移植到 CVR WASM，保留飞行模式逻辑，移除基于手部速度的挥翼模型。"
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "30be34ef9dd5"
---

OpenFlight 根据手部位置的变化量产生升力。脚本检测到挥翼动作时，会施加与手部速度成正比的向上冲量。CVR WASM 未向脚本开放手部 Transform，因此无法复现这种挥翼模型。移植版保留了决定哪些玩家能飞行以及何时能飞行的逻辑（`FlightMode` 状态机、avatar 白名单检测、`CanFly` 和 `CannotFly` 调用入口），并添加了由 `CVRInput` 输入轴驱动的 `SimpleHoverFlight`，作为替代的飞行方式。

## 功能移植情况 [#what-ports-and-what-doesnt]

| 功能 | 移植情况 | 说明 |
| --- | --- | --- |
| `FlightMode` 枚举与状态机 | 支持 | 与原版一致 |
| `AvatarDetection` 白名单 | 支持 | 使用 `Player.GetWornAvatar().GetContentId()` 代替 VRChat avatar ID |
| 通过 `SwitchFlight(bool)` 切换子 GameObject 的激活状态 | 支持 | 沿用 `SetActive(bool)` 的写法 |
| `WingFlightPlusGlide` 挥翼升力 | 不支持 | 需要手部速度，脚本无法获取该数据 |
| 仅限 VR 的飞行模式 | 部分支持 | 没有与 `IsUserInVR()` 直接对应的接口，但在桌面模式下，`LocalPlayer.GetPlaySpaceOffset()` 始终返回 `Vector3.zero`（VR 模式则返回非零的活动空间偏移），可据此推断所用模式。特殊情况是 VR 玩家恰好位于追踪中心时，返回值也会为零，直到玩家移动。 |
| 运行时下载 JSON 格式的 avatar 白名单 | 不支持 | 世界权限中包含 HTTPS Requests 权限，但当前 CCK 模块没有可供脚本发起此类请求的 API |

## 移植方案 [#port-strategy]

原版包含三个必需的运行时脚本（`OpenFlight.cs`、`AvatarDetection.cs`、`WingFlightPlusGlide.cs`），另有许多负责 UI、集成和日志的辅助脚本。移植版同样包含三个脚本。`OpenFlight` 沿用原版结构，负责状态机和脚本连接。`AvatarDetection` 保留公有调用入口 `ReevaluateFlight()`，白名单则在 Inspector 中通过固定的 `string[]` 配置。`SimpleHoverFlight` 取代了 `WingFlightPlusGlide`，读取 `CVRInput.Movement` 及 `Jump`、`Sprint` 按钮的输入，以 `LocalPlayer.CharacterController.GetRotation()` 返回的旋转值调整速度方向，再通过 `LocalPlayer.CharacterController.SetVelocity()` 设置速度。

其他内容（`PoolController`、`PlayerInfoStore`、整套 UI 以及 `CyanPlayerObjectPool` 集成）均未移植。这些脚本用于同步 VRChat 的玩家池，在 CVR 中没有直接对应的机制。

## 场景配置 [#wiring]

1. 将 `OpenFlight` 添加到空的根对象上（世界空间中的缩放必须为 1）。
2. 在一个子 GameObject 上添加 `SimpleHoverFlight`，并将该子对象赋给 `OpenFlight.wingedFlight`。
3. 在另一个 GameObject 上添加 `AvatarDetection`，将该组件赋给 `OpenFlight.avatarDetection`，在 `flightWhitelist` 中填入 avatar 内容 ID，并将 `OpenFlight` 对象拖入 `AvatarDetection` 的 Open Flight 字段，因为该字段为空时 `ReevaluateFlight` 不会执行任何操作。
4. 在玩家更换 avatar 时调用 `avatarDetection.ReevaluateFlight()`。脚本收不到 avatar 更换事件，因此可通过按钮、定时器或 `OnPlayerRespawned` 触发调用。

## 测试 [#test-it]

OpenFlight 是世界脚本，且仅允许在 VR 中飞行。启动时，脚本将活动空间偏移为零的情况判定为桌面模式，并切换到 Off，此后 `ReevaluateFlight` 不会改变状态。在桌面模式下使用 Build & Test 测试时，先勾选 `OpenFlight` 上的 Ignore VR Check。然后换上内容 ID 位于 `flightWhitelist` 中的 avatar，并调用 `ReevaluateFlight`（例如通过按钮）。飞行功能随即开启，跳跃键和冲刺键分别控制上升和下降，移动键控制飞行方向。换成未列入白名单的 avatar，再次调用 `ReevaluateFlight`，飞行功能便会关闭。

## 源码 [#source]

移植版脚本包括 [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs)、[`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) 和 [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs)。
