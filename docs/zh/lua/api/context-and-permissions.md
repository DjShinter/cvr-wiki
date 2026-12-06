---
title: "上下文与权限"
description: "BaseScriptedWrapper 如何在每次读写属性或调用方法时，按环境、对象、所有者和作用域四个维度检查访问权限。"
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

自动生成的 Lua 包装类在访问底层对象之前，都会先调用 `CheckIfCanAccess{Property,Method,Constructor}`，按四个维度将调用要求的掩码与当前 `CVRLuaContext` 中的对应值按位与。环境上下文区分虚拟机运行在客户端还是服务器，对象上下文区分脚本是挂载在 avatar、道具或世界上，还是处于事件白名单上下文。所有者上下文检查本地玩家是否为 avatar 的佩戴者或道具的生成者，作用域则区分包装的对象属于脚本所在内容、外部内容还是引擎内部。只要任一维度的按位与结果为零，包装类就会抛出 `ScriptRuntimeException`，并在错误消息中注明未通过检查的维度。

## 访问检查的四个维度 [#the-four-axes]

四个维度均以 `[Flags]` 枚举表示，因此同一项检查可以接受多个取值。

### 环境上下文 [#environment-where-is-the-vm-running]

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

上面的枚举记录虚拟机当前运行在哪一端，与之对应的环境标志枚举则规定脚本可以订阅哪一端的事件。

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

在当前游戏版本中，所有 `CVRLuaContextPolicy` 均设为 `allowOnClient: true, allowOnServer: false`，因此脚本只在客户端运行。预留服务器环境后，将来添加仅在服务器端运行的 Lua 逻辑时，无需重新发布包装类。

### 对象上下文 [#object-what-kind-of-content-hosts-the-script]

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

`LuaScriptFactory.ForLuaBehaviour` 创建 `CVRLuaContext` 时，会检查脚本所在内容的根，据此确定对象上下文。这个值只在创建时设置。

| 脚本所在内容 | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| 世界场景 | `WORLD` |

引擎只有经由预留的事件路径发起调用时才会使用 `EVENT_WHITELIST`，普通的包装类方法则用 `ALL_BUT_EVENTS` 掩码排除这一取值。

### 所有者上下文 [#owner-does-the-local-user-control-the-content]

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| 内容类型 | 所有者上下文的取值 |
| --- | --- |
| avatar | 只有本地玩家佩戴该 avatar 时才为 `LOCAL`，判断依据与全局标志 `IsWornByMe` 相同。 |
| 道具 | 只有道具由本地玩家生成时才为 `LOCAL`，判断依据与 `IsSpawnedByMe` 相同。 |
| 世界 | 世界脚本的行为只由本地玩家决定，因此实际取值始终为 `LOCAL`。 |

### 作用域上下文 [#scope-what-object-is-the-call-touching]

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

宿主把对象传给 Lua 时，会给包装对象设置作用域。Lua 包装类通过实现 `IScriptedWrapper` 来保存 `ScopeContext`。

| 作用域 | 适用范围 |
| --- | --- |
| `SELF` | 包装的 `GameObject` 或 `Component` 位于脚本的根 Transform 下，这是最常见的作用域。`gameObject`、`transform`、经由 `BoundObjects` 访问的对象，以及包装类为脚本创建的对象，初始作用域均为 `SELF`。 |
| `EXTERNAL_CONTENT` | 包装的引用来自脚本根对象之外，例如远端玩家的 `Avatar`、通过 `SpawnableAPI.AllSpawnables` 找到的其他道具，或世界辅助 API 返回的外部 Transform。 |
| `INTERNAL` | 引擎内部专用，脚本不应访问具有此取值的包装对象。 |
| `NONE` | 对象来自预制件资源，在场景中没有对应的场景对象。预制件仅供世界脚本绑定。 |
| `NOT_AVAILABLE` | 表示包装对象没有适用的作用域，`PlayerAPI` 和 `InstancesAPI` 等单例 API 使用此值。包装对象带有 `NOT_AVAILABLE` 时，访问检查会跳过作用域，见下方代码。 |

## `CheckIfCanAccess` 访问检查 [#the-checkifcanaccess-gate]

自动生成的包装类会调用基类提供的三个检查方法之一，以下是其中一个。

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

`CheckIfCanAccessProperty` 和 `CheckIfCanAccessConstructor` 的检查方式相同，唯一的区别是属性检查会额外接收 `isSet` 标志，以便在错误消息中区分 `get` 和 `set`。

当 `ScopeContext` 为 `NOT_AVAILABLE` 时，方法会跳过作用域检查，因此调用 `PlayerAPI` 或 `InstancesAPI` 等单例 API 的包装对象不受作用域限制。

## 上下文与策略 [#context--policy]

`CVRLuaContext` 存放各虚拟机自己的状态。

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

`Policy` 按对象上下文选用 `CVRLuaContextPolicy.AVATAR`、`...PROP` 或 `...WORLD`。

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

这三种策略目前的设置完全相同，均只允许脚本在客户端运行。`CVRLuaContextTypeExtensions` 定义了枚举值与策略的对应关系。

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

如果对象上下文为 `EVENT_WHITELIST`，上述分支会抛出异常，因为上下文策略仅适用于三种内容类型。

## 属性访问示例 [#worked-examples]

以下示例均取自游戏的 `Camera` 包装类（`_LUAINSTANCE_ScriptedCamera`）。

### `Camera.allowHDR` 属性读取（get） [#read-a-property-cameraallowhdr-get]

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

读取操作不限制虚拟机的运行环境、内容类型或所有者，但不能在事件白名单回调期间调用。由于作用域的默认值为 `ANY`，即使在场景层级中找到的是外部内容中的摄像机，脚本也可以读取它的 `allowHDR`。

### `Camera.allowHDR` 属性写入（set） [#write-a-property-cameraallowhdr-set]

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

写入时，前三个维度沿用读取规则，但作用域必须为 `SELF`。因此，脚本能读取任意摄像机的 HDR 标志，却只能修改自身内容根对象下的摄像机。

只允许写入 `SELF`、允许跨作用域读取是整个 `UnityEngine` 模块通用的权限模式。

### RenderTexture 句柄读取（`Camera.activeTexture`） [#read-a-rendertexture-handle-cameraactivetexture]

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

部分属性在读取时也会检查作用域。由于读取 `activeTexture` 会取得可直接访问当前纹理的句柄，包装类仅在作用域为 `SELF` 时允许读取。新建的 `_LUAINSTANCE_ScriptedRenderTexture` 包装对象会继承 `Context` 中的作用域。

## 各类脚本的访问范围 [#how-a-script-is-narrowed-in-each-context]

| 脚本挂载位置 | `objContext` | 典型 `ownerContext` | 说明 |
| --- | --- | --- | --- |
| 本地玩家佩戴的 avatar | `AVATAR` | `LOCAL` | 此时 `IsWornByMe == true`，`PlayerAPI.LocalPlayer` 指向本地玩家。音素口型和 AAS 的包装类仅允许写入作用域为 `SELF` 的对象。 |
| 远端玩家的 avatar | `AVATAR` | `OTHER` | 此时 `IsWornByMe == false`，如果该 avatar 的脚本试图通过 `SetFlight` 等玩家 API 修改本地玩家的状态，所有者检查就会失败。 |
| 本地玩家生成的道具 | `PROP` | `LOCAL` | 此时 `IsSpawnedByMe == true`。脚本可以修改道具自己的变换和材质（作用域为 `SELF`），但不能推动其他玩家的道具。 |
| 其他玩家生成的道具 | `PROP` | `OTHER` | 可以读取道具状态，但尝试写入其脚本状态会因所有者检查失败而被拒绝。 |
| 世界根对象 | `WORLD` | `LOCAL` | 对本地玩家而言始终为 `LOCAL`，在表中五种情况下，可调用的接口范围最广。 |

宿主创建虚拟机时会将上述取值写入 `CVRLuaContext`，之后便不再更改。切换 avatar 会重启整个虚拟机。

## 运行时异常与日志 [#failure-mode]

`ScriptRuntimeException` 是 MoonSharp 提供的异常，由 C# 包装类抛出，Lua 会收到运行时错误。CVR 脚本没有可用的错误处理函数（`pcall`、`xpcall`、`error`），无法捕获此异常，因此应在调用前用 `IsWornByMe`、`IsSpawnedByMe` 或 `RunningIn*` 判断上下文。运行时会将错误与脚本的调用栈一同写入日志。

下列错误消息分别指出了未通过检查的维度。

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

抛出异常前还会执行 `Debug.Log(Context)`，因此四个维度的完整取值也会写入游戏日志。

## 常用权限规则 [#rules-of-thumb]

以下规则覆盖约 95% 的绑定范围，个别包装类可能施加更严格的限制。

| 调用形式 | 典型取值（环境 × 对象 × 所有者 × 作用域） |
| --- | --- |
| 读取 Unity 端的属性值（例如 `transform.position`） | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`，可读取场景中任意对象的属性。 |
| 设置 Unity 端的属性值（例如 `transform.position =`） | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`，仅能修改脚本所在内容中的对象。 |
| 修改状态的实例方法（`AudioSource:Play`、`Rigidbody:AddForce`） | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`。 |
| 静态辅助方法（`UnityEngine.Mathf.Sin`、`UnityEngine.Physics.Raycast`） | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`，调用时没有需要检查作用域的 `this` 实例。 |
| 仅限世界的构造函数（例如 `UnityEngine.NewMesh()`） | `(ANY, WORLD, ANY, SELF)`，仅供世界脚本调用。 |
| 单例 API（`PlayerAPI`、`InstancesAPI`、`AvatarAPI`、`SpawnableAPI`、`WorldAPI`、`DebugAPI`） | 作用域为 `NOT_AVAILABLE`，会完全跳过作用域检查。大部分成员仅在 `CLIENT` 环境下可用。 |

这里沿用 WASM 沙箱的原则，脚本可广泛读取场景中的对象，但写入权限受限。例如，avatar 脚本可以对世界执行射线检测，脚本也可以查询远端玩家的位置或枚举可生成道具，但不能向外部内容写入数据。

调用包装类的成员时如果抛出 `ScriptRuntimeException`，可按错误消息所列的维度查阅下表。

| 错误消息中的维度 | 含义与处理方式 |
| --- | --- |
| `environment context` | 当前的 `CLIENT` 或 `SERVER` 环境不允许此调用。只有将来发布服务器运行时，两种环境的区别才会影响脚本。 |
| `object context` | 该 API 仅向某一类内容的脚本开放，例如只允许世界、avatar 或道具脚本调用。将相关逻辑移到对应内容类型的脚本中。 |
| `owner context` | 本地玩家并非内容的所有者。先检查所有权，通过后再调用，例如使用 `if IsWornByMe then ...` 或 `if IsSpawnedByMe then ...`。 |
| `scope context` | 脚本访问了自身内容根对象之外的对象。通过 `BoundObjects`、子对象的 Transform 或 CCK 编辑器，将引用指向根对象以内的目标，也可改用只读 API。 |

## 源代码 [#source]

游戏通过 `CVRLuaContext`、`CVRLuaContextPolicy`、`CVRLuaContextTypeExtensions`，以及 `CVRLuaEnvironmentContext`、`CVRLuaEnvironmentFlags`、`CVRLuaObjectContext`、`CVRLuaOwnerContext` 和 `CVRLuaScopeContext` 等枚举定义了这套模型。访问限制由 `BaseScriptedWrapper` 的 `CheckIfCanAccessConstructor`、`CheckIfCanAccessMethod` 和 `CheckIfCanAccessProperty` 实施。

## 相关资料 [#related]

[绑定目录](./bindings)按模块列出所有经包装而开放的类型，[脚本安全指南](../security)说明编写脚本时应遵循的安全原则。WASM 运行时采用同一模型的三维版本，省略环境维度，详见 WASM 的[权限](/wasm/permissions)。
