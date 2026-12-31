---
title: "全局名称"
description: "ChilloutVR Lua 脚本启动时可用的所有全局名称，包括 require、辅助函数、上下文标志、脚本关联的对象、Bound Objects、游戏 API 和标准库。"
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "abab6e93d630"
---

每个脚本启动时都可以使用同一组全局名称，包括 `require`，辅助函数 `cast`、`typeof` 和 `IsValid`，用于判断脚本运行环境的标志，脚本关联的 `gameObject`、`transform`、`BoundObjects` 和 `Script`，用于本地持久化存储的 `Storage`，以及六个游戏 API 对象。自行定义变量时不要占用这些名称。其他功能均通过 `require(...)` 加载。

## 模块 [#modules]

`require(moduleName)` 加载并返回指定模块。再次调用时返回同一个模块。

| 模块名 | 内容 | 参考 |
| --- | --- | --- |
| `System` | `System.ValueType` | [绑定目录](./bindings#system) |
| `UnityEngine` | Unity 核心类型、数学结构体，以及物理、渲染、音频和粒子相关类型 | [UnityEngine 绑定](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`、`NavMeshAgent` 等相关类型 | [UnityEngine 绑定](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI 组件 | [UnityEngine 绑定](./bindings-unityengine#unityengineui) |
| `CVR` | `CVRLayers`、`CVRContentType`、`CVRHand`、`ControllerRay` | [绑定目录](./bindings#cvr) |
| `CVR.CCK` | CCK 组件及其枚举 | [CCK 与 RCC 绑定](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`、`TextMeshPro`、`TextMeshProUGUI` | [绑定目录](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK 与 RCC 绑定](./bindings-cck#rcc-realistic-car-controller) |

传入其他任何名称均返回 `nil`，包括 `CVR.Network` 和所有未加载的 Lua 标准库。当 `BoundObjects` 中的条目需要某个模块时（例如绑定了 `AudioSource`），游戏会自动加载该模块，但访问模块的静态成员、枚举和构造函数时仍需调用 `require`。

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## 辅助函数 [#helper-functions]

| 函数 | 说明 |
| --- | --- |
| `IsValid(object) : bool` | 返回 `false` 的情况包括传入 `nil`、已销毁的 Unity 对象或已失效的 API 对象（例如已离开实例的 [Player](./player-api#player)）。使用先前保存的对象前，先用此函数检查。 |
| `typeof(object) : string` | 返回值的完整类型名，例如 `"UnityEngine.Transform"`。Unity 对象已销毁或 API 对象已失效时返回 `nil`。 |
| `cast(object, typeName) : value` | 将同一个对象作为另一种类型返回，例如 `cast(component, "UnityEngine.Collider")`。`typeName` 为完整类型名。 |
| `print(...)` | 将 `print: <text>` 写入脚本日志（见下文）。换行符和其他控制字符会被移除，因此每次 `print` 只输出一行。 |
| `error(message)`、`assert(value, message)` | 引发 Lua 错误。脚本无法捕获错误，因此在事件中引发错误会使脚本停止运行，详见[事件](./events#when-something-goes-wrong)。 |

`print` 的输出、游戏发出的警告和脚本错误都会记录到两处。游戏的 `Player.log` 中，每行以 `[Lua]` 开头，随后是脚本所在对象的路径和名称。游戏主菜单的 Lua 控制台则以脚本资源名列出所有正在运行的脚本。关于 `Player.log` 的位置，参见[游戏日志](/logs/)。

## 上下文标志 [#context-flags]

| 全局名称 | 说明 |
| --- | --- |
| `RunningOnClient` | 脚本在客户端运行时为 `true`。当前始终为 `true`。 |
| `RunningOnServer` | 脚本在服务器上运行时为 `true`。当前始终为 `false`。 |
| `RunningInAvatar` | 脚本是否位于 avatar 上。 |
| `RunningInProp` | 脚本是否位于道具上。 |
| `RunningInWorld` | 脚本是否位于世界中。 |
| `IsWornByMe` | 对于 avatar 脚本，佩戴者的客户端为 `true`，其他客户端为 `false`。在 avatar 之外为 `nil`。 |
| `IsSpawnedByMe` | 对于道具脚本，生成者的客户端为 `true`，其他客户端为 `false`。在道具之外为 `nil`。 |

组件的运行开关默认开启，此时 avatar 脚本只在佩戴者的客户端运行，道具脚本只在生成者的客户端运行，因此相应的 `IsWornByMe` 和 `IsSpawnedByMe` 始终为 `true`。关闭该开关后，这两个标志才有区分不同客户端的作用。开关的具体用法见[上下文与权限](./context-and-permissions#which-players-run-your-script)。

## 脚本关联的对象 [#the-scripts-own-objects]

| 全局名称 | 说明 |
| --- | --- |
| `gameObject` | 挂有 `CVR Lua ClientBehaviour` 的 GameObject。它属于脚本所在的内容，因此脚本可以修改它。 |
| `transform` | 该 GameObject 的 Transform。 |
| `name` | 该 GameObject 的名称。 |
| `Hash` | 脚本文本的 SHA-512 哈希值，采用 Base64 编码。 |
| `BoundObjects` | 组件上设置的 Bound Objects 对应的只读表，以设置的条目名称为键。详见下节。 |
| [`Script`](./lua-behaviour) | 正在运行的 `CVRLuaClientBehaviour`。例如可调用 `Script.Destroy("done")`。 |
| [`Storage`](./storage) | 此内容的本地持久化存储。 |

### Bound Objects [#bound-objects]

脚本通过 Bound Objects 访问同一内容中的其他对象。在组件上点击 Add Bound Object，在左列输入名称，再将对象拖入右列。GameObject 旁的 C 按钮可用于选择其上的某个组件，以绑定该组件而非 GameObject 本身。脚本中通过 `BoundObjects.<name>` 访问对应条目。

条目可以引用 GameObject、组件或其他 Unity 对象，例如材质、纹理或音频片段。绑定的组件会以其自身的组件类型传给脚本，因此需要调用渲染器成员时，应直接绑定 `MeshRenderer`。如果两个条目同名，以最后一个为准。

某些条目会以 `nil` 传给脚本，具体原因会写入脚本日志。

| 情况 | 日志内容 |
| --- | --- |
| 名称为空或只包含空格。 | 游戏忽略该条目并发出警告。 |
| 引用为空。 | `Found a null reference assigned to BoundObjects.<name>` |
| GameObject 或组件位于脚本所在的 avatar 或道具之外。 | `You're probably trying to access something you shouldn't, like a prefab, or something outside of your avatar or prop.` |
| 引用的是预制件，但脚本不在世界中。 | 只有世界脚本才能绑定预制件，游戏日志会注明已跳过该预制件。 |
| Lua 不支持该对象的类型。 | `There are currently no bindings for <type>.` |

使用条目前先检查其值，例如 `if not BoundObjects.Door then return end`，以免缺少绑定时脚本报错并停止运行。

## 游戏 API [#game-apis]

| 全局名称 | 说明 | 示例 |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | 实例中的玩家。 | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | 本地 avatar 和脚本所在的 avatar。 | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | 当前实例。 | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | 实例中的道具。 | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | 当前世界。 | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | 运行时辅助标记。 | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## 标准库 [#standard-library]

脚本运行在 Lua 5.2 解释器 MoonSharp 中，可使用标准库的一部分。

| 可用功能 | 函数 |
| --- | --- |
| 基本函数 | `print`、`type`、`tostring`、`tonumber`、`select`、`assert`、`error`、`collectgarbage`、`ipairs`、`pairs`、`next`、`unpack`、`pack` |
| 元表 | `setmetatable`、`getmetatable`、`rawget`、`rawset`、`rawequal`、`rawlen` |
| 库 | `string`、`table`、`math`、`coroutine`、`bit32` |
| 时间 | `os.time`、`os.clock`、`os.date`、`os.difftime` |
| 常量 | `_G`、`_VERSION` |

不可用的功能包括 `pcall` 和 `xpcall`、加载函数（`load`、`loadstring`、`loadfile`、`dofile`）、`io`、`os` 的其余功能、`debug` 和 `json`。标准 `require` 已由上文所述的模块加载器取代。由于没有 `pcall`，脚本无法捕获错误，因此使用值之前应通过 `IsValid` 或判断是否为 `nil` 来检查。
