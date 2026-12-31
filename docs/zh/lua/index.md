---
title: "Lua 脚本"
description: "ChilloutVR 使用经过修改的 MoonSharp 解释器，通过 CVR Lua ClientBehaviour 组件在 avatar、道具和世界上运行 Lua 脚本。"
tags: [lua, overview]
sourceHash: "cc44eca42811"
---

ChilloutVR 运行 [Lua](https://lua.org/about.html) 脚本，所用解释器为经过修改的 [MoonSharp](https://moonsharp.org)。编写 `.lua` 文件，通过 `CVR Lua ClientBehaviour` 组件将其挂载到 avatar、道具或世界上，再使用 CCK 上传内容。Lua 适合编写响应玩家操作和各类事件的小型功能，例如只为所有者开启的门、跟随玩家移动的道具，以及能记住某项设置的世界。

## 脚本运行环境 [#where-scripts-run]

玩家须主动切换到 Steam 的 public-scripting 或 public-nightly 分支才能运行脚本，其中 public-scripting 跟随正式版更新。默认的 public 分支会移除所有内容中的 Lua 组件，因此制作内容时要确保缺少脚本也能正常使用。

每个玩家都在自己的设备上运行一份脚本副本。当前游戏版本不支持 Lua 网络通信，因此不同设备上的脚本副本无法相互通信。哪些玩家会运行脚本取决于内容类型。

| 内容 | 运行脚本的玩家 |
| --- | --- |
| avatar | 默认仅限佩戴者。关闭组件上的 Run only for Avatar's Wearer 开关后，每个加载该 avatar 的客户端均可运行脚本。 |
| 道具 | 默认仅限生成者。关闭组件上的 Run only for Prop's Spawner 开关后，每个加载该道具的客户端均可运行脚本。 |
| 世界 | 世界中的所有玩家。 |

玩家也可以在内容过滤设置中通过 Scripts 过滤项屏蔽 avatar 和道具上的脚本。默认只允许运行好友所使用的 avatar 或生成的道具上的脚本，本地玩家自己的内容也按好友内容处理。世界脚本无法通过此设置屏蔽。详见[上下文与权限](/lua/api/context-and-permissions/)。

## 脚本功能 [#what-a-script-can-do]

在脚本中定义供游戏调用的函数，即可响应 Unity 事件，例如 `Start`、`Update` 和碰撞事件，也可响应玩家加入、avatar 加载或实例连接状态变化等游戏事件。在这些函数内可以使用游戏的全局 API（`PlayerAPI`、`AvatarAPI`、`InstancesAPI`、`SpawnableAPI`、`WorldAPI`、`DebugAPI`），通过 `Storage` 使用本地持久化存储，并使用 `require(...)` 加载 Unity 和 CCK 类型。

脚本几乎可以读取场景中的任何内容，但只能设置自身所属内容内对象的属性，大部分会修改对象状态的方法也有这一限制。少数操作仍可用于其他内容，例如 `AudioSource.Play`、`Rigidbody.AddForce`、通过 `renderer.material` 修改材质，以及调用其他脚本中的函数。有些调用仅限内容所有者执行，或只适用于某种内容类型。调用未获允许的接口会引发错误并停止脚本，游戏不会向玩家显示提示。可在游戏日志或主菜单的 Lua 控制台中查看错误。

由于无法使用 `pcall` 和 `xpcall`，脚本不能捕获错误，因此应在使用值之前先检查其有效性，例如使用 `IsValid`。脚本停止后，只有重新加载内容才能再次运行。解释器遵循 Lua 5.2，应使用 `bit32` 库代替 Lua 5.3 的按位运算符。可用的标准库见[全局名称](/lua/api/globals#standard-library)。

语言名称写作 *Lua*，是葡萄牙语中表示月亮的完整单词，并非缩写。

## 入门与参考 [#start-here]

| 页面 | 涵盖内容 |
| --- | --- |
| [Lua 开发环境配置](/lua/getting-started/) | 为 CCK 项目配置 VSCode。 |
| [第一个 Lua 脚本](/lua/hello-world/) | 编写、上传并测试输出“Hello, world!”的道具。 |
| [API 参考](/lua/api/) | 全局名称、事件、游戏 API、绑定和权限。 |
| [脚本安全指南](/lua/security/) | 客户端脚本的保护能力及其局限。 |
| [AI 辅助编写 Lua 脚本](/lua/ai-assisted-authoring/) | 确保大语言模型编写的脚本只调用实际提供的 API。 |

## 脚本示例与常用写法 [#examples-and-recipes]

[脚本示例](/lua/examples/)提供从射线检测、持久化存储到运行时生成网格的完整脚本及其配置方法，[常用写法](/lua/recipes/)则提供适用于常见任务的简短代码片段。各游戏版本之间的 API 变更见[更新日志](/lua/changelog/)。
