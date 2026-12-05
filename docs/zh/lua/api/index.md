---
title: "Lua API 参考"
description: "ChilloutVR Lua API 的索引，涵盖全局对象、事件、游戏 API、存储、绑定和权限模型。"
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

这里列出了 ChilloutVR Lua 脚本可以调用的接口。刚开始写脚本时，先看[全局对象](./globals)，了解无需调用 `require` 就能使用的功能，再看[事件](./events)，了解 CVR 会调用脚本中的哪些函数。如果某次调用抛出了异常，可以查阅[上下文与权限](./context-and-permissions)。

## 脚本基础

| 页面 | 内容 |
| --- | --- |
| [全局对象](./globals) | 预先注册的全局名称、模块和辅助函数。 |
| [事件](./events) | Unity 和 CVR 的事件函数。 |
| [Lua Behaviour](./lua-behaviour) | 全局对象 `Script`，以及如何调用其他脚本。 |
| [上下文与权限](./context-and-permissions) | 包装类成员访问时执行的四维检查。 |

## 游戏 API

| 页面 | 内容 |
| --- | --- |
| [PlayerAPI](./player-api) | 玩家、核心参数、移动和 IK 控制。 |
| [AvatarAPI](./avatar-api) | 角色、骨骼、Animator 参数和图片。 |
| [InstancesAPI](./instances-api) | 当前实例。 |
| [SpawnableAPI](./spawnable-api) | 道具。 |
| [WorldAPI](./world-api) | 当前世界。 |
| [DebugAPI](./debug-api) | 运行时辅助标记。 |
| [Storage](./storage) | 本地持久化存储。 |

## 绑定

| 页面 | 内容 |
| --- | --- |
| [绑定目录](./bindings) | 包装类的工作方式、`_CVRSpecial`、`System`、`CVR`、`TextMeshPro` 和组件辅助方法。 |
| [UnityEngine 绑定](./bindings-unityengine) | `UnityEngine`、`UnityEngine.AI` 和 `UnityEngine.UI`。 |
| [CCK 与 RCC 绑定](./bindings-cck) | `CVR.CCK` 和 `RCC`。 |
