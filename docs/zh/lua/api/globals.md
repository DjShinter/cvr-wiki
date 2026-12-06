---
title: "全局名称"
description: "ChilloutVR 为 Lua 脚本预先注册的全局名称，包括 require、辅助函数、上下文标志、脚本关联的对象和游戏 API。"
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

`LuaScriptFactory.ForLuaBehaviour` 会在脚本启动时为其设置同一组只读的全局名称。其中有 `require`、`cast`、`typeof` 和 `IsValid` 等函数，`Running*` 系列上下文标志以及 `IsWornByMe` 和 `IsSpawnedByMe`，还有与脚本关联的 `gameObject`、`transform`、`BoundObjects` 和 `Script`，以及 `Storage` 和六个 API 对象。其他功能通过 `require(...)` 加载。

## 模块 [#modules]

`require(moduleName)` 会返回模块对象，并向解释器注册该模块的包装类型。再次加载同一模块时，仍会返回原来的模块对象。

| 模块名 | 内容 | 参考 |
| --- | --- | --- |
| `System` | `System.ValueType` | [绑定目录](./bindings#system) |
| `UnityEngine` | Unity 核心类型、数学结构体，以及物理、渲染、音频和粒子相关类型 | [UnityEngine 绑定](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`、`NavMeshAgent` 等相关类型 | [UnityEngine 绑定](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI 组件 | [UnityEngine 绑定](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`、`CVRLayers`、`CVRContentType`、`CVRHand` | [绑定目录](./bindings#cvr) |
| `CVR.CCK` | CCK 组件及相关枚举 | [CCK 与 RCC 绑定](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`、`TextMeshPro`、`TextMeshProUGUI` | [绑定目录](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK 与 RCC 绑定](./bindings-cck#rcc-realistic-car-controller) |

模块名不在表中时会返回 `nil`，例如 `CVR.Network`。如果 `BoundObjects` 中的条目需要用到某个模块，例如绑定了 `AudioSource`，游戏会自动加载对应模块，但要访问它的静态成员和构造函数，仍需调用 `require`。

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## 辅助函数 [#helper-functions]

| 函数 | 说明 |
| --- | --- |
| `IsValid(object) : bool` | 会返回 `false` 的值包括 `nil`、已销毁的 Unity 对象和已失效的 API 对象（例如已离开实例的 [Player](./player-api#player)）。Unity 对象是否为空按 Unity 的规则判断。 |
| `typeof(object) : string` | 返回底层值的完整 .NET 类型名，例如 `"UnityEngine.Transform"`。Unity 对象已销毁或 API 对象已失效时，返回 `nil`。 |
| `cast(wrapper, typeName) : value` | 按另一种类型重新包装传入的值，例如 `cast(component, "UnityEngine.Collider")`，其中 `typeName` 须为完整类型名。 |
| `print(...)` | 在游戏日志和脚本控制台中输出 `print: <text>`。 |

## 上下文标志 [#context-flags]

| 全局名称 | 说明 |
| --- | --- |
| `RunningOnClient` | 脚本在客户端运行时为 `true`，目前该值始终为 `true`。 |
| `RunningOnServer` | 脚本在服务器上运行时为 `true`，目前该值始终为 `false`。 |
| `RunningInAvatar` | 标记脚本是否在 avatar 上运行。 |
| `RunningInProp` | 标记脚本是否在道具上运行。 |
| `RunningInWorld` | 标记脚本是否在世界中运行。 |
| `IsWornByMe` | 对 avatar 脚本而言，佩戴者的客户端取值为 `true`，其他客户端为 `false`。脚本位于 avatar 之外时取值为 `nil`。 |
| `IsSpawnedByMe` | 对道具脚本而言，生成者的客户端取值为 `true`，其他客户端为 `false`。脚本位于道具之外时取值为 `nil`。 |

## 脚本关联的对象 [#the-scripts-own-objects]

| 全局名称 | 说明 |
| --- | --- |
| `gameObject` | `CVRLuaClientBehaviour` 所在的 GameObject，作用域为 `SELF`。 |
| `transform` | 上述 GameObject 的 Transform。 |
| `name` | 脚本组件的名称。 |
| `Hash` | 以 Base64 编码表示的脚本文本 SHA-512 哈希值。 |
| `BoundObjects` | 将编辑器中组件的 Bound Objects 字段公开为只读表，以编辑器中设置的条目名称为键，详见下节。 |
| [`Script`](./lua-behaviour) | The running `CVRLuaClientBehaviour`，例如，可调用 `Script.Destroy("done")`。 |
| [`Storage`](./storage) | 脚本所在内容的本地持久化存储。 |

### Bound Objects [#bound-objects]

每个条目可以引用 GameObject、组件或其他 Unity 对象，例如材质或纹理。游戏会跳过名称为空的条目，并记录警告。如果引用未设置、指向脚本所在内容以外的对象（例如 avatar 或道具之外的对象）、指向预制件而脚本不在世界中（只有世界脚本可以绑定预制件），或所引用对象的类型没有 Lua 绑定，条目值都会是 `nil`。具体原因可在脚本日志中查看。

## 游戏 API [#game-apis]

| 全局名称 | 说明 | 示例 |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | 实例中的玩家。 | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | 本地 avatar 和脚本所在的 avatar。 | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | 当前实例。 | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | 实例中的道具。 | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | 当前世界。 | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | 绘制运行时辅助标记。 | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## 标准库 [#standard-library]

游戏为脚本加载 MoonSharp 的基本函数、全局常量、表迭代器、元表、`string`、`table`、`math`、`coroutine`、`bit32` 和 `os` 的时间函数。游戏省去了加载函数（`load`、`loadstring`、`dofile`）、错误处理函数（`pcall`、`xpcall`、`error`）、`io`、`os` 的其余功能、`debug` 和 `json`，并以上文介绍的 CVR 模块加载器取代标准 `require`。
