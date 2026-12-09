---
title: 权限与访问控制
description: CVR 通过世界和道具链接器区分可用接口，并在各绑定中检查所有者上下文和作用域上下文，以限制 WASM 脚本的访问范围。
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "12ac8b74d05c"
---

WASM 脚本的访问范围分两层确定。首先由内容类型决定使用哪个链接器，因此仅限世界使用的 API 不会向道具和 avatar 脚本开放。随后，各绑定内的 `WasmAccessManager.CheckAccess` 会将脚本的所有者上下文和目标对象的作用域与该绑定中硬编码的掩码逐项比对，发现不匹配就抛出 `WasmAccessDeniedException`。

## 第一层访问控制（链接器） [#layer-1-the-linker]

自 CCK 4.0.2 Preview.3 起，运行时不再检查对象上下文，而是在实例化世界时使用世界链接器，在实例化道具和 avatar 时使用道具链接器。两者的分工见[运行时架构](architecture.md#two-linkers-world-and-prop)。道具链接器没有定义 `Object.Instantiate`、`FileStorage.WriteFile` 或 `RenderSettings.fog = ...` 等仅供世界脚本使用的接口。模块加载时，运行时会用空存根补齐这些导入项。道具或 avatar 脚本调用这些接口时，只会得到默认值，且不会收到异常，因此首次遇到这种情况时，容易误以为调用已生效。

| 内容类型 | 链接器 | 仅限世界的 API |
| --- | --- | --- |
| 世界 | 世界链接器 | 可用 |
| 道具 | 道具链接器 | 不可用 |
| avatar | 道具链接器 | 不可用 |

如需按内容类型进行条件编译，可使用 `CVR_SCRIPTING_CONTEXT_WORLD`、`CVR_SCRIPTING_CONTEXT_PROP` 和 `CVR_SCRIPTING_CONTEXT_AVATAR` 三个编译常量，具体用法见[编写 WASM 脚本](authoring.md#compile-defines)。

## 第二层访问控制（脚本上下文） [#layer-2-the-script-context]

`CVRScriptContext` 根据内容根对象上的 `ICleanableContent` 组件，为虚拟机确定对象上下文和所有者上下文。

| 内容根对象的组件 | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| 本地玩家生成的 `CVRSpawnable` | `Prop` | `Self` |
| 其他玩家生成的 `CVRSpawnable` | `Prop` | `Other` |
| 其他组件（包括 `CVRAvatar`） | `None` | `None` |

运行时使用 `CVRScriptObjectContext` 等枚举表示这些上下文，CCK 中也有对应的定义，例如 `WasmScripting.CVRScriptObjectContext`。

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar` 已从 `CVRScriptObjectContext` 的枚举值中移除，但虚拟机的计算预算仍由对象上下文决定，规则见[限制](limits.md#compute-budget)。

:::caution[当前游戏版本中的 avatar 脚本]
avatar 根对象对应的所有者上下文为 `None`，任何所有者掩码都无法匹配 `None`，包括 `Any`。因此，在 public-scripting 分支 2026-12-08 的版本（构建 ID 27217775）中，avatar 脚本调用任何会执行 `CheckAccess` 的绑定都会失败。无需检查的绑定仍可调用，包括 `Player.GetAllPlayers`、`Avatar.GetWearer` 等大多数 CVR 读取方法，以及网络通信接口。自动生成的 Unity 绑定则会抛出 `WasmAccessDeniedException`，读取 `Transform.position` 这样的简单操作也会触发该异常。由于 CCK 的编辑器测试模式始终使用 `Self` 和 `Any`，这一问题只有在游戏客户端中测试时才会出现。
:::

## 目标对象的作用域 [#scope-of-a-target-object]

宿主将对象包装为句柄时，`WasmAccessManager.GetWrappedObjectScope` 会依次检查以下规则，并按第一条符合条件的规则记录对象的作用域。

1. 将预制件资源中的对象标记为 `None`，此类对象无法通过任何作用域检查。
2. 将通过 `ContentTools.IsInternalObject` 识别的 CVR 内部对象标记为 `ExternalContent`。
3. 将道具根对象下的子对象标记为 `Self`（适用于道具虚拟机）。
4. 将世界场景中的对象标记为 `Self`（适用于世界虚拟机，`DontDestroyOnLoad` 中的对象除外）。
5. 将其余对象标记为 `ExternalContent`，例如其他玩家、avatar 和道具。

传给脚本的行为句柄一律按 `Self` 作用域包装。虽然枚举和错误消息中都有 `GameInternal`，当前游戏版本并没有为对象分配这一作用域的代码路径。

脚本可用 `WasmUtils.GetScopeContext(obj)` 查询对象的作用域，也可用 `WasmUtils.GetOwnerContext()` 查询自身的所有者上下文。

## CheckAccess [#checkaccess]

`WasmScripting.WasmAccessManager` 中的访问检查方法签名如下。

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

方法先检查作用域，若 `scopeContextMask & targetScopeContext` 的结果为零，立即抛出异常。作用域检查通过后，再检查所有者上下文，若 `ownerContextMask & OwnerContext` 的结果为零，同样抛出异常。作用域检查失败时，错误消息形如 `Transform_set_position_1 requires Self scope, the target object is ExternalContent.`，而所有者上下文检查失败时，错误消息形如 `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`。

绑定通过 `WasmBindingUtils.CheckAccess` 执行检查，并在捕获异常后通过 `WasmBindingUtils.RaiseException` 将异常转发给模块，因此脚本可用 `try` 和 `catch` 捕获该异常。宿主也会将每个转发的异常记录为错误。

## 访问检查示例 [#worked-examples]

### Transform.position [#transformposition]

`TransformLinks` 为读取和写入位置分别使用不同的作用域掩码。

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

只要脚本能取得目标变换的句柄，就能读取其位置，预制件资源除外。写入位置以移动对象时，目标变换必须属于脚本所在的内容。

### Prop.Destroy [#propdestroy]

`PropBindings` 要求所有者上下文匹配 `Self`，不限制作用域。世界脚本的所有者上下文为 `Any`，可以通过检查。对于道具，同一脚本只有在生成者的客户端上运行时才能调用此方法。

### LocalPlayer.Respawn [#localplayerrespawn]

`LocalPlayerBindings` 使用 `(Any, Any, Any)` 检查访问权限，且两个链接器均提供该函数，因此世界脚本和道具脚本都能调用它让本地玩家重生。

## 常见访问检查规则 [#rules-of-thumb]

下表列出大多数自动生成的绑定所用的检查规则，个别绑定可能有所不同。

| 调用类型 | 所有者上下文 | 作用域 |
| --- | --- | --- |
| 实例读取方法 | `Any` | `Self` 或 `ExternalContent` |
| 实例写入方法和修改方法 | `Any` | `Self` |
| 以包装对象为参数的调用 | `Any` | 通常使用与目标对象相同的掩码检查参数 |
| 值类型的静态辅助方法（`Vector3`、`Mathf`、`Quaternion`） | 不检查 | 在模块内运行，无需检查 |
| CVR 读取方法（`Player`、`Avatar`、`Prop`、`Portal`、`Networking`） | 大多不检查 | 大多不检查 |
| CVR 修改方法（`Portal.SetPosition`、`Prop.SetCollisionExcludeLayers`、`LocalPlayer.CharacterController.*`） | 通常为 `Any`，`Prop.Destroy` 要求 `Self` | `Any` 或目标对象的作用域 |

一般而言，脚本可读取各类对象，但只能修改脚本所在内容中的对象。调用失败时，可根据下表中的现象定位原因。

| 现象 | 原因及处理方式 |
| --- | --- |
| “requires Self scope” | 目标对象位于脚本所在内容的根对象之外，应改为引用该根对象下的子对象。 |
| “requires Self owner context” | 只有内容所有者的客户端能执行此调用，先检查 `WasmUtils.GetOwnerContext()` 的返回值。 |
| 调用未抛出异常，也未生效 | 道具或 avatar 脚本调用了仅供世界脚本使用的函数。 |

## 源码索引 [#source]

| 类型 | 用途 |
| --- | --- |
| `CVRScriptContext` | 读取内容根对象上的组件，以确定对象上下文和所有者上下文。 |
| `WasmAccessManager` | 维护句柄表，并提供 `GetWrappedObjectScope` 和 `CheckAccess`。 |
| `WasmBindingUtils` | 提供 `CheckAccess` 的包装方法、`RaiseException`，以及作用域和所有者上下文的名称。 |
| `WasmAccessDeniedException` | 拒绝访问时所抛出的异常类型。 |
| `WasmScripting.CVRScriptContext` | CCK 中的对应类型，提供仅在编辑器中使用的默认值 `Self` 和 `Any`。 |

## 相关文档 [#related]

[世界权限](world-permissions.md)说明哪些功能在上述检查之外还需获得用户授权，[运行时架构](architecture.md)介绍两个链接器的分工，[CVR 宿主函数](api/cvr-bindings.md)列出各函数使用的掩码。
