---
title: 示例
description: 从写日志到同步状态的六个渐进式 WASM 示例，另有按角色、道具和世界归类的示例，以及一组 UdonSharp 移植示例。
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

这里有六个可以独立运行的脚本，涵盖 CVR WASM 脚本的常见写法，从简单的日志输出到通过网络同步状态。你也可以按角色、道具和世界查看更短的示例。如果你以前用 VRChat 制作内容，可以参考 [UdonSharp 移植示例](/wasm/examples/ports/)。所有示例均适用于 CCK 4.0.3-Preview.2-WASM。

## 使用方法

1. 在装有 `CVR.CCK.Wasm` 包的 Unity 项目里，把 `CCKWasmProjectDescriptor` 加到内容根对象（世界或道具的根对象）上。
2. 把示例的 `.cs` 文件复制到项目的 `Assets/` 文件夹。
3. 把组件加到该内容里的一个 GameObject 上，或者把脚本加入描述符的 `includedScripts` 列表。
4. 在 Inspector 中给序列化引用赋值，例如 TMP 文本、按钮、Transform 和检查点数组。
5. 用 CCK 构建。构建时，CCK 会把该内容包含的所有脚本编译成一个模块，并在运行时绑定该模块。

## 渐进示例

每个示例都在前一个的基础上多讲一点。刚开始写 WASM 脚本时，可以按顺序做一遍。

| 编号 | 示例 | 上下文 | 演示内容 |
| --- | --- | --- | --- |
| 01 | [Hello World](/wasm/examples/01-hello-world/) | 世界、道具 | `Start`、`Update`、`OnDestroy`、`Debug.Log`、`Time.time`、`[WasmSerialized]` |
| 02 | [点击计数器](/wasm/examples/02-click-counter/) | 世界 | 重新绑定 `Button.onClick`、`[ExternallyVisible]`、`TextMeshProUGUI` |
| 03 | [周期摆动动画](/wasm/examples/03-timed-animator/) | 世界、道具 | 用 `Update` 驱动变换动画、运行时控制方法、在 `Self` 作用域内写入 |
| 04 | [计圈竞速系统](/wasm/examples/04-racing-system/) | 世界 | 多脚本协作、`OnPlayerTriggerEnter`、`LocalPlayer.PlayerObject`、圈数校验、HUD |
| 05 | [文件存储记事本](/wasm/examples/05-file-storage-notepad/) | 世界 | `WorldPermissions.Request`、`FileStorage`、`TMP_InputField`、权限不足时保留可用功能 |
| 06 | [联网计数器](/wasm/examples/06-networked-counter/) | 世界 | 用 `Networking.SendMessage` 和 `OnReceiveMessage` 收发消息，通过 `BufferWriter` 和 `BufferReader` 读写数据，由网络 ID 最小的玩家担任权威端，通过 `OnPlayerJoined` 和 `OnPlayerLeft` 同步状态和处理交接 |

## 按上下文分类的示例

这些短脚本按运行它们的内容类型分组，分别是 [角色](/wasm/examples/avatar/)、[道具](/wasm/examples/prop/) 和 [世界](/wasm/examples/world/)。

## UdonSharp 移植示例

如果你要从 VRChat 迁移项目，可以查阅 [移植示例索引](/wasm/examples/ports/) 中的五个社区软件包（AAChair、OpenFlight、HnFClimbing、PlayerPicker 和 UdonChat），以及 [VRChat 文档中的六段代码](/wasm/examples/ports/snippets/)。它们都已移植到 CVR WASM，示例里说明了哪些功能可以沿用，哪些需要调整。

## 构建前

确认已导入 `CVR.CCK.Wasm` 包。首次构建会下载构建工具并缓存到 `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`，以后构建时可以直接使用缓存。

世界和道具使用不同的绑定集合。角色和道具共用道具绑定集合，世界绑定集合则额外提供 `FileStorage`、`WorldPermissions`、`WorldSettings`、`World`，以及仅限世界使用的 Unity 类型（例如 `Graphics`、`ComputeShader`、`Input`）。如果道具或角色模块调用了世界专用接口，该调用会被替换成空存根，什么也不执行，只返回默认值。角色还有一层限制。当前游戏版本中，凡是执行访问检查的成员都会抛出异常，所以大多数 Unity 调用在角色中都会失败。详见 [角色上下文示例](/wasm/examples/avatar/)。

所有示例都遵循 [权限](/wasm/permissions/) 页面介绍的模型。写入目标必须位于你自己的内容中，部分调用还要求特定的所有者上下文。

## 相关文档

[编写 WASM 脚本](/wasm/authoring/) 介绍了基本流程，[事件](/wasm/events/) 列出了构建时会扫描的方法名，[API 参考](/wasm/api/) 说明了在哪里查找各示例用到的类型。
