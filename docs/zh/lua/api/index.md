---
title: "Lua API 参考"
description: "ChilloutVR Lua API 各项参考资料的索引，涵盖全局名称、事件、游戏 API、存储、绑定和权限模型。"
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

这里汇集了 ChilloutVR Lua 脚本可调用的接口。初次编写脚本时，可先从[全局名称](./globals)了解无需调用 `require` 即可使用的功能，再查阅[事件](./events)，了解 CVR 会调用脚本中的哪些函数。如果调用抛出异常且原因不明，通常可在[上下文与权限](./context-and-permissions)中找到解释。

## 脚本基础 [#script-basics]

| 页面 | 内容 |
| --- | --- |
| [全局名称](./globals) | 游戏预先注册的全局名称、可加载的模块和辅助函数。 |
| [事件](./events) | Unity 和 CVR 的事件回调函数。 |
| [Lua 脚本组件](./lua-behaviour) | 全局对象 `Script` 与跨脚本调用。 |
| [上下文与权限](./context-and-permissions) | 访问任何包装类成员前执行的四维权限检查。 |

## 游戏 API [#game-apis]

| 页面 | 内容 |
| --- | --- |
| [PlayerAPI](./player-api) | 玩家、核心参数，以及移动和 IK 控制。 |
| [AvatarAPI](./avatar-api) | avatar、骨骼、Animator 参数和 avatar 图片。 |
| [InstancesAPI](./instances-api) | 当前实例。 |
| [SpawnableAPI](./spawnable-api) | 道具。 |
| [WorldAPI](./world-api) | 当前世界。 |
| [DebugAPI](./debug-api) | 运行时辅助标记。 |
| [Storage](./storage) | 本地持久化存储。 |

## 绑定 [#bindings]

| 页面 | 内容 |
| --- | --- |
| [绑定目录](./bindings) | 包装类的工作方式，`_CVRSpecial`、`System`、`CVR` 和 `TextMeshPro`，以及组件查找辅助方法。 |
| [UnityEngine 绑定](./bindings-unityengine) | `UnityEngine`、`UnityEngine.AI` 和 `UnityEngine.UI`。 |
| [CCK 与 RCC 绑定](./bindings-cck) | `CVR.CCK` 和 `RCC`。 |
