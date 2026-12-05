---
title: UdonSharp 移植示例
description: 将五个 VRChat 社区的 UdonSharp 软件包移植到 CVR WASM，并说明各移植版保留和调整了哪些功能。
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

这里有五个从 VRChat 移植到 CVR WASM 的社区 UdonSharp 软件包。每个示例都附有源码，并说明保留了哪些功能、哪些地方需要调整。如果你用过 UdonSharp，可以先看 [UdonSharp 与 CVR WASM 对照表](/wasm/udonsharp-mapping/)，查找对应的 API，再看这里的实例怎么写。

## 代码片段

如果你只想查一种常见写法，可以看 [UdonSharp 代码片段移植示例](/wasm/examples/ports/snippets/)。它把 VRChat 文档中的六段短代码与对应的 CVR WASM 版本并排展示，包括旋转立方体、传送、获取玩家和跨脚本行为通信等。

## 软件包

| 软件包 | 核心玩法 | 移植情况 |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | 自动适配角色的椅子 | 部分移植，去掉 Station，改按角色身高计算座位高度 |
| [OpenFlight](/wasm/examples/ports/openflight/) | 检测挥动动作的翼式飞行 | 只移植核心功能，挥动双翼飞行依赖手部追踪 |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | 抓住墙面攀爬 | 部分移植，用头部视点近似手部 Transform |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | 抓起并移动其他玩家 | 改为在 CVR 中显式收发消息 |
| [UdonChat](/wasm/examples/ports/udonchat/) | 用键盘在世界内聊天 | 只移植控制器，键盘 UI 留给你自行实现 |

## 各移植版共有的限制

Udon 的部分功能在 CVR WASM 中没有直接对应的接口。软件包用到这些功能时，需要调整实现方式。

| Udon 功能 | 在 CVR WASM 中的做法 |
| --- | --- |
| VRChat 的 Station | WASM 没有 Station API。使用 CCK 的 `CVRSeat` 组件及其 `onEnterSeat` 和 `onExitSeat` UnityEvent。 |
| 手部 Transform 和追踪数据 | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` 没有对应接口。可以改用 `Player.GetViewPoint()` 返回的头部视点，或让 `CVRInput` 的输入轴驱动动作。 |
| 骨骼位置 | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` 没有对应接口。可以用 `Player.GetCurrentHeight()` 返回的身高标量，也可以省去这项功能。 |
| `UdonSynced` 字段 | WASM 中的同步都需要显式实现。使用 `Networking.SendMessage` 和 `Networking.OnReceiveMessage` 收发消息，并用 `BufferWriter` 和 `BufferReader` 打包和读取数据。 |
| `OnDeserialization` 和 `RequestSerialization` | 没有对应接口。在状态改变时重新广播。 |
| VRChat 下载工具 | CVR 的世界权限包含 HTTP 权限标志（`HttpApiAllowed`，配合 `HttpAllowedDomains` 使用），须经用户批准。CVR 没有专门下载字符串或图片的组件。 |

完整对照表见前面链接的 API 对照页面。

## 运行移植版

移植版的源码都位于 `/assets/examples/ports/<package>/`。把要用的 `.cs` 文件放进 CVR WASM Unity 项目的 `Assets/` 文件夹，然后按各软件包页面的说明给 GameObject 字段赋值。
