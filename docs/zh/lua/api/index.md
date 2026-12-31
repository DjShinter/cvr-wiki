---
title: "Lua API 参考"
description: "ChilloutVR Lua API 的索引，涵盖全局名称、事件、游戏 API、存储、绑定和权限模型。"
tags: [lua, api]
sourceHash: "528b7858f4f3"
---

此处汇集了 ChilloutVR Lua 脚本可调用的所有接口。初次接触这些接口时，可以先查阅[全局名称](./globals)，了解每个脚本无需调用 `require` 即可使用的功能，再查阅[事件](./events)，了解游戏会调用脚本中的哪些函数。如果调用报错导致脚本停止运行，通常可从[上下文与权限](./context-and-permissions)找到原因。

## 脚本基础 [#script-basics]

| 页面 | 内容 |
| --- | --- |
| [全局名称](./globals) | 每个脚本启动时可用的全局名称、Bound Objects、模块和标准库。 |
| [事件](./events) | Unity 和游戏的事件函数、启动顺序、时间限制及错误处理。 |
| [Lua 脚本组件](./lua-behaviour) | 全局对象 `Script` 和跨脚本调用。 |
| [上下文与权限](./context-and-permissions) | 哪些玩家的客户端会运行脚本、脚本可修改的内容、仅限所有者的调用及访问错误。 |

## 游戏 API [#game-apis]

| 页面 | 内容 |
| --- | --- |
| [PlayerAPI](./player-api) | 玩家、核心参数、移动和 IK 控制。 |
| [AvatarAPI](./avatar-api) | avatar、骨骼、Animator 参数和 avatar 图片。 |
| [InstancesAPI](./instances-api) | 当前实例。 |
| [SpawnableAPI](./spawnable-api) | 道具。 |
| [WorldAPI](./world-api) | 当前世界。 |
| [DebugAPI](./debug-api) | 运行时辅助标记。 |
| [Storage](./storage) | 本地持久化存储。 |

## 绑定 [#bindings]

| 页面 | 内容 |
| --- | --- |
| [绑定目录](./bindings) | Unity 类型在 Lua 中的行为、游戏 API 对象、组件查找，以及 `System`、`CVR` 和 `TextMeshPro` 模块。 |
| [UnityEngine 绑定](./bindings-unityengine) | `UnityEngine`、`UnityEngine.AI` 和 `UnityEngine.UI`。 |
| [CCK 与 RCC 绑定](./bindings-cck) | `CVR.CCK` 和 `RCC`。 |
