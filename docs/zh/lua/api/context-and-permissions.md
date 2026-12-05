---
title: "上下文与权限"
description: "BaseScriptedWrapper 在读写属性和调用方法时执行的四维访问控制，涵盖环境、对象、所有者和作用域。"
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

每个自动生成的 Lua 包装类方法在访问被包装对象前，都会调用 `CheckIfCanAccess{Property,Method,Constructor}`。检查分四个维度，在每个维度上，将调用要求的掩码与当前 `CVRLuaContext` 中对应的值按位与。环境看虚拟机运行在客户端还是服务器上。对象看脚本位于角色、道具或世界中，还是处于事件白名单上下文。所有者看本地用户是否为角色佩戴者或道具生成者。作用域看被包装对象属于脚本自身的内容、外部内容还是引擎内部。只要有一个维度的结果为零，包装类就会抛出 `ScriptRuntimeException`，并在错误消息中指出哪个维度未通过检查。

## 四个检查维度

四个维度都用 `[Flags]` 枚举表示，因此一次检查可以允许多个取值。

### 环境：虚拟机在哪里运行？

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

还有一个与之对应的环境标志枚举。它规定脚本可以订阅哪些环境的事件，而当前运行的环境由上面的枚举表示。

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

当前游戏构建版本中的每个 `CVRLuaContextPolicy` 都设为 `allowOnClient: true, allowOnServer: false`，因此脚本只在客户端运行。预留服务器环境是为了今后能加入仅在服务器端运行的 Lua 逻辑，无需重新发布包装类。

### 对象：脚本位于哪种内容中？

```csharp
[Flags]
public enum CVRLuaObjectContext {
    NONE             = 0,
    AVATAR           = 1,
    PROP             = 2,
    WORLD            = 4,
    EVENT_WHITELIST  = 8,
    ALL_BUT_EVENTS   = 7,
    ANY              = 0xF,
}
```

当 `LuaScriptFactory.ForLuaBehaviour` 构建 `CVRLuaContext` 时，会根据根内容设置对象上下文，这个值只设一次。

| 根内容 | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| 世界场景 | `WORLD` |

引擎只在走保留的事件调用路径时设为 `EVENT_WHITELIST`。普通包装类方法使用 `ALL_BUT_EVENTS` 作为掩码，因此会排除它。

### 所有者：本地用户能控制这份内容吗？

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| 内容 | 所有者取值 |
| --- | --- |
| 角色 | 仅当本地玩家佩戴该角色时为 `LOCAL`，与全局标志 `IsWornByMe` 一致。 |
| 道具 | 仅当本地玩家生成了该道具时为 `LOCAL`，与 `IsSpawnedByMe` 一致。 |
| 世界 | 实际上始终为 `LOCAL`，因为世界脚本只由本地玩家决定。 |

### 作用域：调用访问的是哪个对象？

```csharp
[Flags]
public enum CVRLuaScopeContext {
    NONE                  = 0,
    SELF                  = 1,
    EXTERNAL_CONTENT      = 2,
    INTERNAL              = 4,
    NOT_AVAILABLE         = 8,
    ANY_EXCEPT_INTERNAL   = 0xB,
    ANY                   = 0xF,
}
```

宿主将对象传入 Lua 时，会为包装对象设置作用域。Lua 包装类实现了 `IScriptedWrapper`，其中包含 `ScopeContext`。

| 作用域 | 含义 |
| --- | --- |
| `SELF` | 被包装的 `GameObject` 或 `Component` 位于脚本的根 Transform 下。这是最常见的情况。`gameObject`、`transform`、通过 `BoundObjects` 访问的对象，以及包装类为脚本创建的对象，初始作用域都是 `SELF`。 |
| `EXTERNAL_CONTENT` | 被包装的引用来自脚本根节点之外。例如远端玩家的 `Avatar`、通过 `SpawnableAPI.AllSpawnables` 找到的其他道具，或世界辅助 API 返回的外部 Transform。 |
| `INTERNAL` | 保留给引擎内部使用的包装对象，脚本不应访问。 |
| `NONE` | 对象属于预制件资源，未作为场景对象存在。只有世界脚本可以绑定预制件。 |
| `NOT_AVAILABLE` | 用于没有自身作用域的单例 API 包装对象，例如 `PlayerAPI` 和 `InstancesAPI`。如果包装对象的作用域为 `NOT_AVAILABLE`，就会跳过作用域检查，见下方代码。 |

## `CheckIfCanAccess` 访问检查

每个自动生成的包装类都会从基类的三个辅助方法中选一个调用。

```csharp
protected void CheckIfCanAccessMethod(
    string methodName,
    bool isStatic,
    CVRLuaEnvironmentContext envContextMask,
    CVRLuaObjectContext      objectContextMask,
    CVRLuaOwnerContext       ownerContextMask,
    CVRLuaScopeContext       scopeContextMask = CVRLuaScopeContext.ANY)
{
    if ((envContextMask    & Context.envContext)   == 0) throw new ScriptRuntimeException(...);
    if ((objectContextMask & Context.objContext)   == 0) throw new ScriptRuntimeException(...);
    if ((ownerContextMask  & Context.ownerContext) == 0) throw new ScriptRuntimeException(...);
    if (this is IScriptedWrapper { ScopeContext: not CVRLuaScopeContext.NOT_AVAILABLE } w
        && (scopeContextMask & w.ScopeContext) == 0)
    {
        throw new ScriptRuntimeException(...);
    }
}
```

另外两个方法 `CheckIfCanAccessProperty` 和 `CheckIfCanAccessConstructor` 的检查过程相同。属性版本多了一个 `isSet` 标志，用于在错误消息中标明操作是 `get` 还是 `set`。

如果 `ScopeContext` 为 `NOT_AVAILABLE`，检查会跳过作用域条件。因此，调用 `PlayerAPI` 或 `InstancesAPI` 等单例 API 包装对象时不受作用域限制。

## 上下文与策略

每个虚拟机的状态都保存在 `CVRLuaContext` 中。

```csharp
public class CVRLuaContext {
    public CVRBaseLuaBehaviour behaviour;
    public CVRLuaEnvironmentContext envContext;     // CLIENT | SERVER
    public CVRLuaObjectContext      objContext;     // AVATAR | PROP | WORLD | EVENT_WHITELIST
    public CVRLuaOwnerContext       ownerContext;   // LOCAL | OTHER
    public CVRLuaEnvironmentFlags   environmentFlags;

    public CVRLuaContextPolicy Policy => objContext.toPolicy();
    public bool AllowedOnServer, AllowedOnClient;
    public bool RunningOnServer, RunningOnClient;
    public bool RunningInAvatar, RunningInProp, RunningInWorld;
    public bool IsWornByMe;     public string WearerUserId;
    public bool IsSpawnedByMe;  public string SpawnerUserId;
}
```

`Policy` 会根据对象上下文从 `CVRLuaContextPolicy.AVATAR`、`...PROP` 和 `...WORLD` 中查找对应的策略。

```csharp
public class CVRLuaContextPolicy {
    public static readonly CVRLuaContextPolicy AVATAR =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy PROP   =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy WORLD  =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);

    public readonly bool allowOnClient, allowOnServer;
    public readonly CVRLuaEnvironmentFlags defaultEnvFlags;
}
```

目前这三套策略相同，都只允许在客户端运行。从枚举值到策略的映射定义在 `CVRLuaContextTypeExtensions` 中。

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

如果上下文为 `EVENT_WHITELIST`，这段分支匹配会抛出异常，因为策略只针对这三种内容类型。

## 示例解析

以下示例都来自游戏的 `Camera` 包装类（`_LUAINSTANCE_ScriptedCamera`）。

### 读取属性：`Camera.allowHDR`（get）

```csharp
public bool allowHDR {
    get {
        CheckIfCanAccessProperty("allowHDR",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY);
        return _wrapped.allowHDR;
    }
}
```

此调用允许任何虚拟机、任何内容类型（事件白名单回调期间除外）和任何所有者。作用域默认为 `ANY`，所以即使摄像机是你刚在场景层级中找到的外部内容，也可以读取它的 `allowHDR`。

### 写入属性：`Camera.allowHDR`（set）

```csharp
set {
    CheckIfCanAccessProperty("allowHDR",
        isStatic: false, isSet: true,
        CVRLuaEnvironmentContext.ANY,
        CVRLuaObjectContext.ALL_BUT_EVENTS,
        CVRLuaOwnerContext.ANY,
        CVRLuaScopeContext.SELF);   // tightened
    _wrapped.allowHDR = value;
}
```

前三个维度的条件相同，作用域则必须为 `SELF`。你可以读取任意摄像机的 HDR 标志。要修改它，摄像机必须在脚本自己的内容根节点内。

这种允许跨作用域读取、只允许写入 `SELF` 的做法贯穿整个 `UnityEngine` 模块。

### 读取 RenderTexture 句柄：`Camera.activeTexture`

```csharp
public _LUAINSTANCE_ScriptedRenderTexture activeTexture {
    get {
        CheckIfCanAccessProperty("activeTexture",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY,
            CVRLuaScopeContext.SELF);
    return new _LUAINSTANCE_ScriptedRenderTexture(base.Context, _wrapped.activeTexture);
    }
}
```

有些属性的读取也受作用域限制。读取 `activeTexture` 会返回可直接访问当前纹理的句柄，因此包装类将访问限制在 `SELF`。新建的 `_LUAINSTANCE_ScriptedRenderTexture` 从 `Context` 继承作用域。

## 各种上下文对脚本的限制

| 脚本挂载位置 | `objContext` | 常见的 `ownerContext` | 说明 |
| --- | --- | --- | --- |
| 你佩戴的角色 | `AVATAR` | `LOCAL` | `IsWornByMe == true`。`PlayerAPI.LocalPlayer` 指向你。音素口型和 AAS 的包装类只允许向 `SELF` 写入。 |
| 远端玩家的角色 | `AVATAR` | `OTHER` | `IsWornByMe == false`。尝试通过 `SetFlight` 等玩家 API 修改你自己的状态时，所有者检查会失败。 |
| 你生成的道具 | `PROP` | `LOCAL` | `IsSpawnedByMe == true`。你可以修改该道具自身的变换和材质（作用域为 `SELF`）。移动其他玩家的道具会被拒绝。 |
| 其他玩家生成的道具 | `PROP` | `OTHER` | 可以读取。尝试写入道具的脚本状态时，所有者检查会失败。 |
| 世界根节点 | `WORLD` | `LOCAL` | 在本地玩家的客户端上始终为 `LOCAL`，可访问的接口在这五种情况中最多。 |

宿主在构建虚拟机时把这些值写入 `CVRLuaContext`，之后就不会再更改它们。切换角色会重启整个虚拟机。

## 检查失败时

`ScriptRuntimeException` 是 MoonSharp 的普通异常，由 C# 包装类抛出，并作为运行时错误传给 Lua。CVR 脚本没有加载错误处理函数（`pcall`、`xpcall`、`error`），所以无法捕获这个异常。调用前，用 `IsWornByMe`、`IsSpawnedByMe` 或 `RunningIn*` 检查上下文。错误和脚本的调用栈会一起写入日志。

错误消息会指出哪个维度未通过检查，常见消息如下。

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

抛出异常前会执行 `Debug.Log(Context)`，所以玩家日志里也会记录完整的上下文取值。

## 常见权限规则

这些规则适用于约 95％ 的绑定接口，个别包装类可能有更严格的限制。

| 调用形式 | 常见的环境 × 对象 × 所有者 × 作用域 |
| --- | --- |
| 读取 Unity 对象的属性（例如 `transform.position`） | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`，可读取场景中的任意对象。 |
| 写入 Unity 对象的属性（例如 `transform.position =`） | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`，只能修改脚本自身的内容。 |
| 会修改状态的实例方法（`AudioSource:Play`、`Rigidbody:AddForce`） | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`。 |
| 静态辅助方法（`UnityEngine.Mathf.Sin`、`UnityEngine.Physics.Raycast`） | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`，没有需要检查作用域的 `this`。 |
| 仅限世界的构造函数（例如 `UnityEngine.NewMesh()`） | `(ANY, WORLD, ANY, SELF)`，只能从世界脚本调用。 |
| 单例 API（`PlayerAPI`、`InstancesAPI`、`AvatarAPI`、`SpawnableAPI`、`WorldAPI`、`DebugAPI`） | 作用域为 `NOT_AVAILABLE`，因此直接跳过作用域检查。大多数成员只允许在 `CLIENT` 环境中调用。 |

基本原则和 WASM 沙箱一样：场景中的对象可以读取，修改则有范围限制。你可以从角色脚本对世界做射线检测、查询远端玩家的位置，或枚举可生成道具，但不能写入外部内容。

如果调用包装类时抛出了 `ScriptRuntimeException`，先查看消息里提到的维度，再对照下表排查。

| 错误消息中的维度 | 含义和处理方式 |
| --- | --- |
| `environment context` | 当前调用在 `CLIENT` 或 `SERVER` 环境中不被允许。只有未来推出服务器运行时，这个区别才会影响脚本。 |
| `object context` | API 只允许世界、角色或道具中的某一种脚本调用。把相关逻辑移到对应内容类型的脚本中。 |
| `owner context` | 当前内容不归你控制。调用前先检查所有者，例如用 `if IsWornByMe then ...` 或 `if IsSpawnedByMe then ...`。 |
| `scope context` | 你访问了自身内容根节点之外的对象。把引用的对象放到根节点内，再通过 `BoundObjects`、子对象的 Transform 或 CCK 编辑器引用它，也可以改用只读 API。 |

## 源码

这个模型由游戏中的 `CVRLuaContext`、`CVRLuaContextPolicy`、`CVRLuaContextTypeExtensions` 以及 `CVRLuaEnvironmentContext`、`CVRLuaEnvironmentFlags`、`CVRLuaObjectContext`、`CVRLuaOwnerContext` 和 `CVRLuaScopeContext` 枚举定义。检查实现在 `BaseScriptedWrapper` 中，对应的方法是 `CheckIfCanAccessConstructor`、`CheckIfCanAccessMethod` 和 `CheckIfCanAccessProperty`。

## 相关资料

[绑定目录](./bindings)按模块列出所有经过包装的类型，[安全指南](../security)介绍了脚本编写时可以遵循的安全原则。WASM 运行时采用同一模型的三维版本，省略了环境维度，详见 WASM 的[权限](/wasm/permissions)页面。
