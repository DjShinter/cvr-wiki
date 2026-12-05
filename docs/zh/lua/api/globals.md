---
title: "全局对象"
description: "游戏为 ChilloutVR Lua 脚本注册的全局名称，包括 require、辅助函数、上下文标志、脚本自身的对象和游戏 API。"
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

每个脚本启动时都会获得同一组只读的全局名称，由 `LuaScriptFactory.ForLuaBehaviour` 设置。其中包括 `require`、`cast`、`typeof` 和 `IsValid`，`Running*` 上下文标志，`IsWornByMe` 和 `IsSpawnedByMe`，脚本自己的 `gameObject`、`transform`、`BoundObjects` 和 `Script`，以及 `Storage` 和六个 API 对象。需要访问其他模块时，用 `require(...)` 加载。

## 模块

`require(moduleName)` 返回模块对象，并在解释器中注册模块里的包装类型。再次加载同一模块会返回同一个对象。

| 模块名 | 内容 | 参考 |
| --- | --- | --- |
| `System` | `System.ValueType` | [绑定目录](./bindings#system) |
| `UnityEngine` | Unity 核心类型、数学结构体、物理、渲染、音频和粒子 | [UnityEngine 绑定](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`、`NavMeshAgent` 和相关类型 | [UnityEngine 绑定](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI 组件 | [UnityEngine 绑定](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`、`CVRLayers`、`CVRContentType`、`CVRHand` | [绑定目录](./bindings#cvr) |
| `CVR.CCK` | CCK 组件及其枚举 | [CCK 与 RCC 绑定](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`、`TextMeshPro`、`TextMeshProUGUI` | [绑定目录](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK 与 RCC 绑定](./bindings-cck#rcc-realistic-car-controller) |

传入其他名称都会返回 `nil`，`CVR.Network` 也一样。如果某个 `BoundObjects` 条目依赖一个模块，例如绑定了 `AudioSource`，游戏会自动加载对应模块。要访问模块的静态成员和构造函数，你仍需调用 `require`。

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## 辅助函数

| 函数 | 说明 |
| --- | --- |
| `IsValid(object) : bool` | 返回 `false` 的情况包括 `nil`、已销毁的 Unity 对象和已失效的 API 对象（例如已离开的 [Player](./player-api#player)）。检查 Unity 对象时采用 Unity 的空值判断。 |
| `typeof(object) : string` | 返回被包装值的完整 .NET 类型名，例如 `"UnityEngine.Transform"`。对已销毁的 Unity 对象和已失效的 API 对象返回 `nil`。 |
| `cast(wrapper, typeName) : value` | 用另一种类型重新包装该值，例如 `cast(component, "UnityEngine.Collider")`。`typeName` 是完整类型名。 |
| `print(...)` | 将 `print: <text>` 写入游戏日志和脚本控制台。 |

## 上下文标志

| 全局名称 | 说明 |
| --- | --- |
| `RunningOnClient` | 脚本在客户端运行时为 `true`。当前始终为 `true`。 |
| `RunningOnServer` | 脚本在服务器上运行时为 `true`。当前始终为 `false`。 |
| `RunningInAvatar` | 表示脚本位于角色上。 |
| `RunningInProp` | 表示脚本位于道具上。 |
| `RunningInWorld` | 表示脚本位于世界中。 |
| `IsWornByMe` | 对于角色，佩戴者的客户端上为 `true`，其他客户端上为 `false`。在角色以外的内容中为 `nil`。 |
| `IsSpawnedByMe` | 对于道具，生成者的客户端上为 `true`，其他客户端上为 `false`。在道具以外的内容中为 `nil`。 |

## 脚本自身的对象

| 全局名称 | 说明 |
| --- | --- |
| `gameObject` | 挂载 `CVRLuaClientBehaviour` 的 GameObject（作用域为 `SELF`）。 |
| `transform` | 该 GameObject 的 Transform。 |
| `name` | 脚本组件的名称。 |
| `Hash` | 脚本文本的 SHA-512 哈希，采用 Base64 编码。 |
| `BoundObjects` | 只读表，包含你在编辑器中为组件设置的 Bound Objects，以你给各条目起的名字为键。详见下文。 |
| [`Script`](./lua-behaviour) | 正在运行的 `CVRLuaClientBehaviour`。例如 `Script.Destroy("done")`。 |
| [`Storage`](./storage) | 当前内容的本地持久化存储。 |

### Bound Objects

条目可以是 GameObject、组件，也可以是材质、纹理等其他 Unity 对象。如果名称为空，游戏会跳过该条目并记录警告。有四种情况会让条目的值变成 `nil`：引用为空，指向脚本所属内容之外的对象（例如你的角色或道具外的对象），引用的是预制件但脚本不在世界中（只有世界脚本能绑定预制件），或者引用类型没有 Lua 绑定。遇到这些情况时，可以在脚本日志里查看具体原因。

## 游戏 API

| 全局名称 | 说明 | 示例 |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | 实例中的玩家。 | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | 本地角色和脚本所属的角色。 | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | 当前实例。 | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | 实例中的道具。 | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | 当前世界。 | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | 运行时辅助标记。 | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## 标准库

脚本可以使用 MoonSharp 的以下核心功能：基本函数、全局常量、表迭代器、元表、`string`、`table`、`math`、`coroutine`、`bit32` 和 `os` 的时间函数。加载函数（`load`、`loadstring`、`dofile`）、错误处理函数（`pcall`、`xpcall`、`error`）、`io`、`os` 的其余功能、`debug` 和 `json` 均未加载。脚本中的 `require` 使用上文介绍的 CVR 模块加载器。
