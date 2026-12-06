---
title: "Lua 脚本"
description: "ChilloutVR 使用经过修改的 MoonSharp 解释器运行 Lua 脚本。通过 CVRLuaClientBehaviour 组件，可将脚本挂载到 avatar、道具或世界上。"
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR 运行 [Lua](https://lua.org/about.html) 时使用的是经过修改的 [MoonSharp](https://moonsharp.org) 解释器。通过 `CVRLuaClientBehaviour` 组件将脚本挂载到 avatar、道具或世界后，每个加载该内容的客户端都会运行这份脚本。

玩家须在 Steam 中主动切换到 public-scripting 或 public-nightly 分支，客户端才会运行这些脚本。public-scripting 跟随正式版更新，默认的 public 分支不运行 Lua 或 WASM 脚本。

## 脚本功能 [#what-a-script-can-do]

脚本既能接收 Unity 风格的事件，如 `Start`、`Update` 和碰撞事件，也能接收 CVR 游戏事件，包括玩家加入、avatar 加载和实例连接状态变化。脚本还可调用全局 API（`PlayerAPI`、`AvatarAPI`、`InstancesAPI`、`SpawnableAPI`、`WorldAPI`、`DebugAPI`），通过 `Storage` 使用本地持久化存储，以及用 `require(...)` 加载 Unity 和 CCK 类型的包装类。访问包装类的任一成员时，都须通过四个维度的权限检查，详见[上下文与权限](/lua/api/context-and-permissions/)。

Lua 脚本只在客户端运行，每个玩家的客户端各自运行一份副本。当前游戏版本没有 Lua 网络模块。

语言名称写作 *Lua*，沿用葡萄牙语中“月亮”一词的完整拼写。

## 入门与参考 [#start-here]

| 页面 | 涵盖内容 |
| --- | --- |
| [Lua 开发环境配置](/lua/getting-started/) | 配置用于编辑 CCK 项目脚本的 VSCode。 |
| [第一个 Lua 脚本](/lua/hello-world/) | 编写输出“Hello, world!”的脚本并将道具上传。 |
| [API 参考](/lua/api/) | 查阅全局名称、事件、绑定和权限。 |
| [脚本安全指南](/lua/security/) | 了解客户端脚本能保护哪些内容，以及保护范围的局限。 |
| [AI 辅助编写 Lua 脚本](/lua/ai-assisted-authoring/) | 确保大语言模型生成的脚本只调用游戏实际提供的 API。 |

## 脚本示例与常用写法 [#examples-and-recipes]

[脚本示例](/lua/examples/)收录了射线检测、持久化存储、运行时生成网格等完整脚本，[常用写法](/lua/recipes/)则提供处理常见任务的简短代码片段。各游戏版本的 API 变更见[更新日志](/lua/changelog/)。
