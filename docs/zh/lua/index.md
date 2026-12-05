---
title: "Lua 脚本"
description: "ChilloutVR 通过修改过的 MoonSharp 解释器运行角色、道具和世界上的 Lua 脚本。使用 CVRLuaClientBehaviour 组件挂载脚本。"
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR 支持运行 [Lua](https://lua.org/about.html)，使用的是修改过的 [MoonSharp](https://moonsharp.org) 解释器。你可以用 `CVRLuaClientBehaviour` 组件将脚本挂载到角色、道具或世界上。每个加载该内容的客户端都会运行这个脚本。

只有主动在 Steam 上切换到 public-scripting 或 public-nightly 分支的玩家才会运行脚本。public-scripting 跟随稳定版。默认的 public 分支不会运行 Lua 或 WASM 脚本。

## 脚本能做什么

脚本可以接收 Unity 风格的事件（如 `Start`、`Update` 和碰撞），也可以接收 CVR 游戏事件，例如玩家加入、角色加载和实例连接状态变化。你可以调用全局 API（`PlayerAPI`、`AvatarAPI`、`InstancesAPI`、`SpawnableAPI`、`WorldAPI`、`DebugAPI`），通过 `Storage` 使用本地持久化存储，也可以用 `require(...)` 加载经过包装的 Unity 和 CCK 类型。访问这些包装类的任何成员都要经过四个维度的权限检查，详见[上下文与权限](/lua/api/context-and-permissions/)。

脚本只在客户端上运行。每个玩家各自运行一份脚本，当前游戏版本没有提供 Lua 网络模块。

语言名称写作 *Lua*，在葡萄牙语中意为“月亮”。它不是缩写。

## 从这里开始

| 页面 | 内容 |
| --- | --- |
| [Lua 入门](/lua/getting-started/) | 为 CCK 项目配置 VSCode。 |
| [你的第一个脚本](/lua/hello-world/) | 编写脚本并上传一个会输出“Hello, world!”的道具。 |
| [API 参考](/lua/api/) | 全局对象、事件、绑定和权限。 |
| [脚本安全指南](/lua/security/) | 了解客户端脚本的保护范围与局限。 |
| [用 AI 辅助编写 Lua 脚本](/lua/ai-assisted-authoring/) | 让大语言模型生成的脚本只用游戏实际提供的 API。 |

## 脚本示例和常用写法

[脚本示例](/lua/examples/)提供完整脚本，涵盖射线检测、持久化存储和运行时生成网格等用途。[常用写法](/lua/recipes/)提供处理常见任务的简短代码片段。不同游戏版本之间的 API 变更记录在[更新日志](/lua/changelog/)中。
