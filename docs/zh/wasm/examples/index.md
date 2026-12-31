---
title: WASM 脚本示例
description: 六个循序渐进的 WASM 示例，从日志输出到联网状态同步，另有按 avatar、道具和世界分类的脚本及一组 UdonSharp 移植示例。
tags: [wasm, examples]
sourceHash: "3527be6aa954"
---

这六个完整脚本涵盖了 CVR WASM 的常见写法，从简单的日志输出到整个实例内共享状态。本节还提供按 avatar、道具和世界分类的短脚本，以及供 VRChat 创作者参考的 [UdonSharp 移植示例](/wasm/examples/ports/)。所有示例均面向 CCK 4.0.3-Preview.2-WASM，并已在游戏版本 public-scripting 27800895 上核对。

## 示例使用方法 [#how-to-use-an-example]

1. 将包含 `CVR.CCK.Wasm` 包的 CCK 导入 Unity 项目。
2. 将示例脚本复制到项目的 `Assets/` 文件夹。所有脚本也都可从 `/assets/examples/` 获取，点击相应页面中的链接即可下载。
3. 按各示例页面的场景设置说明，在世界、道具或 avatar 内的 GameObject 上添加组件。
4. 在 Inspector 窗口中设置字段（文本标签、按钮、Transform、检查点数组等），并将按钮绑定到相应的脚本方法。
5. 使用 CCK 构建，再按照示例页面的测试说明在游戏中验证。

这些示例无需配置 `CCK Wasm Project Descriptor`。构建时，CCK 会将内容上发现的所有 `WasmBehaviour` 编译成一个模块。只有需要额外编译其他脚本文件、设置项目编译常量，或开启 Enable Debugging 或 Enable Reflection 时，才需要在内容根对象上添加项目描述符。

## 基础示例 [#the-examples]

每个示例都在前一个的基础上引入一些新内容，初次编写 WASM 脚本时适合按顺序学习。

| 编号 | 示例 | 内容类型 | 演示内容 |
| --- | --- | --- | --- |
| 01 | [Hello World](/wasm/examples/01-hello-world/) | 世界、道具 | `Start`、`Update`、`OnDestroy`、`Debug.Log`、`Time.time`、`[WasmSerialized]` |
| 02 | [点击计数器](/wasm/examples/02-click-counter/) | 世界 | 通过 UI 按钮调用脚本方法、`[ExternallyVisible]`、`TextMeshProUGUI` |
| 03 | [周期摆动动画](/wasm/examples/03-timed-animator/) | 世界、道具 | 由 `Update` 驱动的变换动画、通过按钮调用方法、修改脚本所在内容中的对象 |
| 04 | [计圈竞速系统](/wasm/examples/04-racing-system/) | 世界 | 两个脚本协同工作、`OnPlayerTriggerEnter`、`LocalPlayer.PlayerObject`、计圈校验、HUD |
| 05 | [文件存储记事本](/wasm/examples/05-file-storage-notepad/) | 世界 | `WorldPermissions.Request`、`FileStorage`、`TMP_InputField`、玩家拒绝授权时继续运行 |
| 06 | [联网计数器](/wasm/examples/06-networked-counter/) | 世界 | `Networking.SendMessage` 和 `OnReceiveMessage`、`BufferWriter` 和 `BufferReader`、按最小网络 ID 选取唯一的权威端、在 `OnPlayerJoined` 和 `OnPlayerLeft` 中处理权威端交接 |

## 各内容类型的示例 [#context-packs]

这些短脚本按各自运行的内容类型分类，分别见 [avatar](/wasm/examples/avatar/)、[道具](/wasm/examples/prop/)和[世界](/wasm/examples/world/)的示例。

## UdonSharp 移植示例 [#udonsharp-ports]

从 VRChat 迁移项目时，可参考[移植示例索引](/wasm/examples/ports/)中的五个社区软件包（AAChair、OpenFlight、HnFClimbing、PlayerPicker、UdonChat），以及 [VRChat 文档中的六段代码](/wasm/examples/ports/snippets/)。这些示例均已移植到 CVR WASM，并附有可沿用和无法沿用的功能说明。

## 构建准备 [#before-you-build]

在一台计算机上首次构建时，CCK 会将构建工具下载到 `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`，因此需要等待一段时间，后续构建会直接复用这些工具。

脚本能够使用哪些调用，取决于脚本所在的内容类型。世界脚本可用的功能最多。`FileStorage`、`WorldPermissions`、`WorldSettings`、`World`、创建对象的调用（`Instantiate`、`AddComponent`、`new GameObject()`、`new Material()`），以及 `Graphics`、`ComputeShader` 和 `Input` 等仅限世界的 Unity 类型，均只能在世界中使用。在道具或 avatar 上，这些调用虽然能编译通过，却不会产生效果，只返回默认值，可能导致错误难以察觉。当前游戏版本对 avatar 脚本还有远比这些更严格的限制，详见 [avatar 上下文示例](/wasm/examples/avatar/)。

写入操作仅对脚本所在内容内的对象有效。世界脚本可以修改世界场景中的对象，道具脚本可以修改自身道具下的对象。尝试修改其他对象时会抛出异常，并说明原因。具体规则见[权限与访问控制](/wasm/permissions/)。

## 测试 [#testing]

在 CCK 的构建界面中，Build & Test 会构建世界或 avatar，并在本机的 ChilloutVR 中打开该内容。如果游戏尚未运行，CCK 会启动游戏。这是检查大多数示例最快的方法。道具是个例外，在当前游戏版本中，Build & Test 无法生成道具（ChilloutVR 显示 "Loading local test prop" 后没有出现道具），因此需要上传道具并在游戏中生成。联网示例需要同一实例内的第二个客户端（另一位玩家或另一个账号），因此应先上传内容，再用两个客户端加入同一实例。测试道具时，第二位玩家必须是生成者的好友，或将道具的 Scripts 过滤设置设为 Show，否则该客户端不会运行道具脚本。`Debug.Log` 的输出和脚本异常都会写入游戏日志，日志位置见[游戏日志](/logs/)。

## 相关文档 [#related]

脚本制作流程见[编写 WASM 脚本](/wasm/authoring/)，脚本可定义的方法名称见[事件](/wasm/events/)，各示例所用的类型可通过 [API 参考](/wasm/api/) 查找。
