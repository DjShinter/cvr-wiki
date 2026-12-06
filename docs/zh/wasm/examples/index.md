---
title: WASM 脚本示例
description: 六个循序渐进的 WASM 示例，从输出日志到通过网络同步状态，另有按 avatar、道具和世界分类的脚本以及 UdonSharp 移植示例。
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

以下六个脚本均可独立运行，涵盖 CVR WASM 从简单的日志输出到联网状态同步的常见写法。另有按 avatar、道具和世界分类的短脚本，以及供 VRChat 创作者参考的 [UdonSharp 移植示例](/wasm/examples/ports/)。所有示例均面向 CCK 4.0.3-Preview.2-WASM。

## 使用方法 [#how-to-use]

1. 确认 Unity 项目已导入 `CVR.CCK.Wasm` 包，再将 `CCKWasmProjectDescriptor` 添加到内容根对象（世界或道具的根对象）。
2. 将示例 `.cs` 文件复制到项目的 `Assets/` 文件夹。
3. 在该内容中的游戏对象上添加组件，或将脚本加入项目描述符的 `includedScripts` 列表。
4. 在 Inspector 窗口中设置序列化引用，如 TMP 文本、按钮、Transform 和检查点数组。
5. 使用 CCK 构建。CCK 会将此内容所包含的脚本全部编译成一个模块，由游戏在运行时绑定。

## 基础示例 [#the-examples]

每个示例都在前一个的基础上引入新内容，初次编写 WASM 脚本时可按顺序练习。

| 编号 | 示例 | 上下文 | 演示内容 |
| --- | --- | --- | --- |
| 01 | [Hello World](/wasm/examples/01-hello-world/) | 世界、道具 | `Start`、`Update`、`OnDestroy`、`Debug.Log`、`Time.time`、`[WasmSerialized]` |
| 02 | [点击计数器](/wasm/examples/02-click-counter/) | 世界 | `Button.onClick` 的重新绑定、`[ExternallyVisible]`、`TextMeshProUGUI` |
| 03 | [周期摆动动画](/wasm/examples/03-timed-animator/) | 世界、道具 | 由 `Update` 驱动的变换动画、运行时控制方法、`Self` 作用域内的写入 |
| 04 | [计圈竞速系统](/wasm/examples/04-racing-system/) | 世界 | 多脚本配置、`OnPlayerTriggerEnter`、`LocalPlayer.PlayerObject`、计圈校验、HUD |
| 05 | [文件存储记事本](/wasm/examples/05-file-storage-notepad/) | 世界 | `WorldPermissions.Request`、`FileStorage`、`TMP_InputField`、存储权限不足时保留可用功能 |
| 06 | [联网计数器](/wasm/examples/06-networked-counter/) | 世界 | 通过 `Networking.SendMessage` 和 `OnReceiveMessage` 收发消息，使用 `BufferWriter` 和 `BufferReader` 读写数据，按最小网络 ID 选取权威端，在 `OnPlayerJoined` 和 `OnPlayerLeft` 中同步状态并处理权威端交接 |

## 各内容类型的示例 [#context-packs]

这些短脚本按各自运行的内容类型分类，可分别查阅 [avatar](/wasm/examples/avatar/)、[道具](/wasm/examples/prop/) 和 [世界](/wasm/examples/world/) 的示例。

## UdonSharp 移植示例 [#udonsharp-ports]

从 VRChat 迁移项目时，可参考 [移植示例索引](/wasm/examples/ports/) 中的五个社区软件包（AAChair、OpenFlight、HnFClimbing、PlayerPicker 和 UdonChat），以及 [VRChat 文档中的六段代码](/wasm/examples/ports/snippets/)。这些示例均已移植到 CVR WASM，并附有可沿用和需调整的内容说明。

## 构建准备 [#before-you-build]

确认项目已导入 `CVR.CCK.Wasm` 包。首次构建时，CCK 会下载构建工具并将其缓存到 `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`，以便后续构建直接复用，节省时间。

世界和道具使用不同的绑定集合，avatar 与道具共用同一套绑定，而世界的绑定还提供 `FileStorage`、`WorldPermissions`、`WorldSettings`、`World`，以及仅限世界的 Unity 类型，如 `Graphics`、`ComputeShader` 和 `Input`。如果道具或 avatar 模块调用了仅限世界的接口，该调用会改由空存根处理，只返回默认值。avatar 还有一项限制：当前游戏版本中，凡是执行访问检查的成员都会抛出异常，因此大多数 Unity 调用都会在 avatar 脚本中失败。详见 [avatar 上下文示例](/wasm/examples/avatar/)。

所有示例都遵循同一套权限模型，要求写入目标位于脚本所在的内容中，部分调用还要求特定的所有者上下文。详见 [权限与访问控制](/wasm/permissions/)。

## 相关文档 [#related]

脚本编写流程见 [编写 WASM 脚本](/wasm/authoring/)，构建时扫描的方法名见 [事件](/wasm/events/)，各示例所用类型的查找方式见 [API 参考](/wasm/api/)。
