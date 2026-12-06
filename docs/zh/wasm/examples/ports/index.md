---
title: UdonSharp 移植示例
description: 将 VRChat 社区的五个 UdonSharp 软件包移植到 CVR WASM，附各软件包可沿用的功能与必须调整的实现说明。
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

这五个 VRChat 社区 UdonSharp 软件包均已移植到 CVR WASM，各自附有源码，并说明哪些功能得以保留、哪些实现必须调整。有 UdonSharp 使用经验时，可先查阅 [UdonSharp 与 CVR WASM 对照](/wasm/udonsharp-mapping/)，了解 API 的对应关系，再结合各移植版了解实际写法。

## 代码片段 [#snippets]

需要快速查找某种写法的移植方式时，可查阅 [UdonSharp 代码片段移植示例](/wasm/examples/ports/snippets/)。该页将 VRChat 文档中的六段代码与对应的 CVR WASM 版本并排展示，涵盖旋转立方体、传送、获取玩家和跨脚本行为通信等用法。

## 移植软件包 [#the-packages]

| 软件包 | 核心功能 | 移植情况 |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | 自动适配 avatar 的椅子 | 部分移植，移除 Station，改用 avatar 身高代替骨骼位置来调整座位 |
| [OpenFlight](/wasm/examples/ports/openflight/) | 检测挥翼动作的有翼飞行 | 仅移植核心功能，因为挥翼飞行依赖手部追踪 |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | 抓住墙面攀爬 | 部分移植，以头部视点代替手部 Transform |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | 抓起并移动其他玩家 | 调整了实现，CVR 中通过显式收发消息来完成 |
| [UdonChat](/wasm/examples/ports/udonchat/) | 通过键盘在世界内聊天 | 仅移植控制器，键盘 UI 由创作者自行实现 |

## 通用移植限制 [#what-doesnt-translate-regardless-of-package]

Udon 的部分功能在 CVR WASM 中没有直接对应的接口。凡是依赖这些功能的软件包，都需要调整具体实现，单靠查找和替换无法完成移植。

| Udon 功能 | 在 CVR WASM 中的做法 |
| --- | --- |
| VRChat Station | WASM 未提供 Station API，可改用 CCK 的 `CVRSeat` 组件，通过其 `onEnterSeat` 和 `onExitSeat` UnityEvent 接入脚本。 |
| 手部 Transform 与追踪数据 | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` 没有对应接口，可改用 `Player.GetViewPoint()` 返回的头部视点，或根据 `CVRInput` 的输入轴驱动动作。 |
| 骨骼位置 | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` 没有对应接口，可用 `Player.GetCurrentHeight()` 返回的身高值代替骨骼位置，也可省去相关功能。 |
| `UdonSynced` 字段 | WASM 中的同步都要显式实现。通过 `Networking.SendMessage` 和 `Networking.OnReceiveMessage` 收发消息，并用 `BufferWriter` 和 `BufferReader` 打包和读取数据。 |
| `OnDeserialization` 和 `RequestSerialization` | CVR WASM 没有对应接口，可在状态发生变化时重新广播。 |
| VRChat 下载辅助工具 | CVR 没有用于下载字符串或图片的组件。世界可申请 HTTP 权限（`HttpApiAllowed`，配合 `HttpAllowedDomains` 使用），须经用户批准。 |

完整的功能对照见上文提到的 API 对照页。

## 移植版的运行配置 [#running-the-ports]

各移植版的源码均可从 `/assets/examples/ports/<package>/` 获取。将所需的 `.cs` 文件放入 CVR WASM Unity 项目的 `Assets/` 文件夹，再按对应软件包页面的说明设置 GameObject 引用字段。
