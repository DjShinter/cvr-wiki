---
title: 权限与访问控制
description: 介绍 CVR 如何通过世界链接器或道具链接器、所有者上下文、作用域上下文及各绑定的访问检查，限制 WASM 脚本的访问范围。
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

WASM 脚本的访问范围由两层机制决定。首先，内容类型决定使用哪个链接器，所以道具和角色根本没有世界专用的 API。然后，在各绑定内部，`WasmAccessManager.CheckAccess` 用绑定中写死的掩码检查脚本的所有者上下文和目标对象的作用域。检查未通过时会抛出 `WasmAccessDeniedException`。

## 第一层：链接器

从 CCK 4.0.2 Preview.3 开始，运行时取消了对象上下文检查。实例化世界时使用世界链接器，道具和角色则使用道具链接器，详见[运行时架构](architecture.md#two-linkers-world-and-prop)。`Object.Instantiate`、`FileStorage.WriteFile` 或 `RenderSettings.fog = ...` 这类世界专用接口在道具链接器中没有定义。加载时，其导入项会由空存根补齐，因此从道具或角色中调用它们时，只会得到默认值，也不会抛出异常。

| 内容 | 链接器 | 能否使用世界专用 API |
| --- | --- | --- |
| 世界 | 世界链接器 | 能 |
| 道具 | 道具链接器 | 不能 |
| 角色 | 道具链接器 | 不能 |

如果你想在编译时区分内容类型，可以用 `CVR_SCRIPTING_CONTEXT_WORLD`、`CVR_SCRIPTING_CONTEXT_PROP` 和 `CVR_SCRIPTING_CONTEXT_AVATAR` 这几个编译常量，详见[编写 WASM 脚本](authoring.md#compile-defines)。

## 第二层：脚本上下文

`CVRScriptContext` 根据根对象上的 `ICleanableContent` 组件判定虚拟机的上下文。

| 根对象上的组件 | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| 本地玩家生成的 `CVRSpawnable` | `Prop` | `Self` |
| 其他玩家生成的 `CVRSpawnable` | `Prop` | `Other` |
| 其他组件，包括 `CVRAvatar` | `None` | `None` |

相关枚举包括 `CVRScriptObjectContext` 等，CCK 中也有对应的 `WasmScripting.CVRScriptObjectContext` 等枚举。

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar` 已从 `CVRScriptObjectContext` 的取值中移除。计算预算仍由对象上下文决定，详见[限制](limits.md#compute-budget)。

:::caution[当前版本的角色脚本]
角色根对象的所有者上下文为 `None`。任何所有者掩码都无法匹配 `None`，包括 `Any`。因此，在 public-scripting 2026-11-28（构建 ID 27001621）中，角色脚本调用任何会执行 `CheckAccess` 的绑定都会失败。角色脚本仍能调用跳过检查的绑定，包括 `Player.GetAllPlayers`、`Avatar.GetWearer` 等大多数 CVR 读取方法，以及网络通信接口。自动生成的 Unity 绑定都会抛出 `WasmAccessDeniedException`，即使只是读取 `Transform.position`。CCK 的编辑器测试模式始终使用 `Self`／`Any`，所以你要在游戏客户端中测试才能看到这个问题。
:::

## 目标对象的作用域

宿主将对象包装成句柄时，`WasmAccessManager.GetWrappedObjectScope` 会从上到下采用第一条适用的规则来记录作用域。

1. 属于预制件资源的对象记为 `None`。所有作用域检查都不会接受它。
2. CVR 内部对象（`ContentTools.IsInternalObject`）记为 `ExternalContent`。
3. 对道具虚拟机来说，道具根对象下的子对象记为 `Self`。
4. 对世界虚拟机来说，位于世界场景中的对象记为 `Self`（`DontDestroyOnLoad` 中的对象除外）。
5. 其余对象记为 `ExternalContent`，例如其他玩家、角色和道具。

传给脚本的行为句柄始终以 `Self` 作用域包装。`GameInternal` 出现在枚举和错误消息中，但当前版本没有任何代码路径会给对象分配这个作用域。

在脚本中，用 `WasmUtils.GetScopeContext(obj)` 查看对象的作用域，用 `WasmUtils.GetOwnerContext()` 查看脚本自身的所有者上下文。

## CheckAccess

检查逻辑位于 `WasmScripting.WasmAccessManager`。

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

它先检查作用域，如果 `scopeContextMask & targetScopeContext` 为零，就抛出异常。然后检查所有者，如果 `ownerContextMask & OwnerContext` 为零，也会抛出异常。作用域检查失败时，错误消息类似 `Transform_set_position_1 requires Self scope, the target object is ExternalContent.`，所有者检查失败时则类似 `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`。

绑定通过 `WasmBindingUtils.CheckAccess` 执行检查。绑定捕获异常后，会用 `WasmBindingUtils.RaiseException` 把它转发给模块，因此你可以用 `try`／`catch` 捕获异常。宿主还会将每个转发的异常记入错误日志。

## 示例

### Transform.position

在 `TransformLinks` 中，读取方法和写入方法使用不同的作用域掩码。

```csharp
// Transform_get_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent,
    current.AccessManager.GetScope(selfId), "Transform_get_position_1");

// Transform_set_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self,
    current.AccessManager.GetScope(selfId), "Transform_set_position_1");
```

只要能拿到变换的句柄，你就可以读取它的位置（预制件资源除外）。要移动对象，目标变换必须在你自己的内容内。

### Prop.Destroy

`PropBindings` 要求所有者上下文匹配 `Self`，作用域不限。世界脚本的所有者上下文为 `Any`，可以调用这个方法。道具脚本只有在生成者的客户端上运行时才能调用。

### LocalPlayer.Respawn

`LocalPlayerBindings` 用 `(Any, Any, Any)` 检查权限，且该函数在两个链接器中都有提供，因此世界脚本和道具脚本都能让本地玩家重生。

## 常见规则

下表适用于大多数自动生成的绑定，个别绑定可能不同。

| 调用类型 | 所有者 | 作用域 |
| --- | --- | --- |
| 实例读取方法 | `Any` | `Self` 或 `ExternalContent` |
| 实例写入方法和修改方法 | `Any` | `Self` |
| 包装后的对象作为参数 | `Any` | 通常按与目标对象相同的掩码检查 |
| 值类型的静态辅助方法（`Vector3`、`Mathf`、`Quaternion`） | 不检查 | 不检查，这些方法在模块内运行 |
| CVR 读取方法（`Player`、`Avatar`、`Prop`、`Portal`、`Networking`） | 大多不检查 | 大多不检查 |
| CVR 修改方法（`Portal.SetPosition`、`Prop.SetCollisionExcludeLayers`、`LocalPlayer.CharacterController.*`） | `Any`，其中 `Prop.Destroy` 要求 `Self` | `Any` 或目标对象的作用域 |

一般来说，脚本可读取各类对象，但只能修改自身内容中的对象。调用失败时，你可以根据现象判断是哪条检查拦住了调用。

| 现象 | 原因与处理方法 |
| --- | --- |
| “requires Self scope” | 你访问了内容根对象之外的对象。改为引用自己根对象下的子对象。 |
| “requires Self owner context” | 这个调用只能在拥有该内容的客户端上执行。先检查 `WasmUtils.GetOwnerContext()`。 |
| 没有异常，也没有效果 | 函数仅供世界使用，你在道具或角色里调用了它。 |

## 源码

| 类型 | 作用 |
| --- | --- |
| `CVRScriptContext` | 根据根对象上的组件确定对象上下文和所有者上下文。 |
| `WasmAccessManager` | 管理句柄表，提供 `GetWrappedObjectScope` 和 `CheckAccess`。 |
| `WasmBindingUtils` | 提供 `CheckAccess` 包装方法、`RaiseException`，以及作用域和所有者上下文的名称。 |
| `WasmAccessDeniedException` | 访问被拒绝时抛出的异常类型。 |
| `WasmScripting.CVRScriptContext` | CCK 中的对应类型，包含仅供编辑器使用的 `Self`／`Any` 默认值。 |

## 相关页面

[世界权限](world-permissions.md)介绍在这些检查之外，还需要用户批准的功能。[运行时架构](architecture.md)解释为什么有两个链接器。[CVR 宿主函数](api/cvr-bindings.md)列出了各函数使用的掩码。
