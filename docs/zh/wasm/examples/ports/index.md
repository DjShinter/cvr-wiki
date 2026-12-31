---
title: UdonSharp 移植示例
description: 五个从 VRChat 社区移植到 CVR WASM 的 UdonSharp 软件包，附各软件包保留的功能和必须调整的内容说明。
tags: [wasm, ports, udonsharp, examples]
sourceHash: "bc40654b6ced"
---

以下五个软件包来自 VRChat 社区，已从 UdonSharp 移植到 CVR WASM，各自附有源码，并说明了哪些功能得以保留、哪些实现需要调整。有 UdonSharp 使用经验时，可以先通过 [UdonSharp 与 CVR WASM 对照](/wasm/udonsharp-mapping/) 了解 API 的对应关系，再参考本节各页面中的实际写法。

## 代码片段 [#snippets]

如果只需移植某种常见写法，可参考 [UdonSharp 代码片段移植示例](/wasm/examples/ports/snippets/)，其中将 VRChat 文档中的六段简短代码（如旋转立方体、传送、获取玩家和跨脚本行为通信）与各自的 CVR WASM 版本并排展示。

## 移植软件包 [#the-packages]

| 软件包 | 核心功能 | 移植情况 |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | 自动适配 avatar 的椅子 | 部分移植，移除 Station，改用身高代替骨骼位置计算 |
| [OpenFlight](/wasm/examples/ports/openflight/) | 通过检测挥翼动作实现有翼飞行 | 仅移植核心功能，挥翼飞行依赖手部追踪 |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | 抓住墙面攀爬 | 部分移植，以视点近似手部 Transform |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | 抓起并移动其他玩家 | 调整了实现，CVR 通过显式收发消息完成 |
| [UdonChat](/wasm/examples/ports/udonchat/) | 通过键盘在世界内聊天 | 仅移植控制器，键盘 UI 留作练习 |

## 通用移植限制 [#what-doesnt-translate-regardless-of-package]

Udon 的部分机制在 CVR WASM 中没有直接的对应实现。依赖这些机制的软件包都需要实际调整逻辑，单靠查找并替换代码无法完成移植。

| Udon 功能 | 在 CVR WASM 中的做法 |
| --- | --- |
| VRChat Station | WASM 没有 Station API。添加 CVR Interactable，配置 Sit At Position 操作，将 On Enter Seat 和 On Exit Seat 事件绑定到脚本中带有 `[ExternallyVisible]` 特性的方法。 |
| 手部 Transform 与追踪数据 | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` 没有对应接口。可改用 `Player.GetViewPoint()` 返回的头部视点，或根据 `CVRInput` 的输入轴驱动移动。 |
| 骨骼位置 | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` 没有对应接口。使用 `Player.GetCurrentHeight()` 返回的身高标量值，或省去相关功能。 |
| `UdonSynced` 字段 | WASM 中所有同步均需显式实现。改用 `Networking.SendMessage` 和 `Networking.OnReceiveMessage`，通过 `BufferWriter` 和 `BufferReader` 打包和读取数据。 |
| `OnDeserialization` 和 `RequestSerialization` | 没有对应接口，在状态改变时重新广播即可。 |
| VRChat 下载辅助工具 | 没有用于下载字符串或图像的接口。世界权限中包含 HTTPS Requests 权限（`HttpApiAllowed`，配合 `HttpAllowedDomains` 使用），但当前 CCK 模块没有可供脚本发起此类请求的 API。 |

完整的对应关系列在上文提到的 API 对照页中。

## 移植版的运行配置 [#running-the-ports]

各移植版的源码均可从 `/assets/examples/ports/<package>/` 获取。将相应软件包的脚本放入 Unity 项目的 `Assets/` 文件夹，并按该软件包页面的说明配置字段。五个软件包均面向世界编写。

CCK 构建界面中的 Build & Test 会在本地客户端上加载世界，足以测试 OpenFlight 和 HnFClimbing。AAChair、PlayerPicker 和 UdonChat 需要在玩家之间传递消息，因此应上传世界，并用第二个客户端（另一位玩家或另一个账号）加入同一实例测试。各页面都列出了测试时需要检查的内容。
