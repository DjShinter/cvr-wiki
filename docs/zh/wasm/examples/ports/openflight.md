---
title: OpenFlight 移植版
description: 将 Mattshark89 的 VRChat Udon 脚本 OpenFlight 移植到 CVR WASM，保留飞行模式逻辑，移除根据手部速度产生升力的挥翼模型。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

原版 OpenFlight 根据手部位置的变化计算升力。检测到挥翼动作时，脚本会施加一个向上的冲量，大小与手部速度成正比。CVR WASM 没有向脚本开放手部 Transform，所以无法复现这种挥翼模型。移植版保留了决定谁能飞、何时能飞的逻辑，包括 `FlightMode` 状态机、角色白名单检测以及 `CanFly` 和 `CannotFly` 的调用入口，并加入由 `CVRInput` 输入轴控制的 `SimpleHoverFlight` 来实现飞行。

## 功能移植情况

| 功能 | 移植情况 | 说明 |
| --- | --- | --- |
| `FlightMode` 枚举和状态机 | 已移植 | 与原版相同 |
| `AvatarDetection` 白名单 | 已移植 | 用 `Player.GetWornAvatar().GetContentId()` 获取 CVR 的角色内容 ID |
| `SwitchFlight(bool)` 切换子 GameObject 的激活状态 | 已移植 | 沿用 `SetActive(bool)` |
| `WingFlightPlusGlide` 的挥翼升力 | 未移植 | 需要手部速度，接口尚未开放 |
| 仅允许 VR 玩家飞行 | 部分移植 | 没有直接对应的 `IsUserInVR()`，但桌面模式下 `LocalPlayer.GetPlaySpaceOffset()` 始终返回 `Vector3.zero`，而 VR 模式通常会返回非零的活动空间偏移量，可以据此粗略判断。如果 VR 玩家刚好在追踪空间的正中心，返回值也会为零，直到玩家移动。 |
| 运行时下载 JSON 格式的角色白名单 | 未移植 | 世界权限包含 HTTP 权限标志（`HttpApiAllowed`），下载逻辑由创作者自行实现 |

## 移植方案

原版除了 UI、集成和日志等辅助脚本，还包含三个必需的运行时脚本（`OpenFlight.cs`、`AvatarDetection.cs`、`WingFlightPlusGlide.cs`）。移植版也有三个脚本。`OpenFlight` 继续负责状态机和各脚本的连接，结构与原版相同。`AvatarDetection` 保留公有入口 `ReevaluateFlight()`，白名单在 Inspector 中配置为固定的 `string[]`。`SimpleHoverFlight` 取代 `WingFlightPlusGlide`，读取 `CVRInput.Movement` 以及 `Jump`、`Sprint` 按钮输入，根据 `LocalPlayer.CharacterController.GetRotation()` 旋转速度向量，再通过 `LocalPlayer.CharacterController.SetVelocity()` 设置速度。

其余部分没有移植，包括 `PoolController`、`PlayerInfoStore`、UI 以及与 `CyanPlayerObjectPool` 的集成。这些脚本用于同步 VRChat 的玩家池，在 CVR 中没有直接对应的功能。

## 配置方法

1. 把 `OpenFlight` 挂到一个空的根对象上，确保它在世界空间中的缩放为 1。
2. 把 `SimpleHoverFlight` 挂到一个子 GameObject 上，再把该子对象赋给 `OpenFlight.wingedFlight`。
3. 把 `AvatarDetection` 挂到另一个 GameObject 上，将它接到 `OpenFlight.avatarDetection`，并用角色内容 ID 填好 `flightWhitelist`。
4. 玩家更换角色时，调用 `avatarDetection.ReevaluateFlight()`。脚本收不到角色更换事件，可以用按钮、定时器或 `OnPlayerRespawned` 触发调用。

## 源码

移植版的脚本是 [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs)、[`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) 和 [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs)。
