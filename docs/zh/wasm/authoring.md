---
title: 编写 WASM 脚本
description: "从零编写 CVR WASM 脚本，包括创建 C# 文件、继承 WasmBehaviour、接入事件，以及将脚本登记到项目描述符。"
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

WASM 脚本是继承 `WasmBehaviour` 的 C# 类。在装有 CCK Wasm 包的 Unity 项目中，用 `Assets > Create > CVR Wasm Behavior (C#)` 创建脚本。给角色、道具或世界的根对象添加 `CCKWasmProjectDescriptor`，然后把脚本组件挂到任意子对象上，或者把脚本加到描述符的 `includedScripts` 列表中。只要方法名与 `UnityEvents` 或 `GameEvents` 枚举中的某一项相同，构建时就会自动识别，运行时会在对应事件触发时调用。

## 准备工作

使用与 CVR CCK 匹配的 Unity 版本，并在项目中导入 `CVR.CCK.Wasm` 包。首次构建还需要联网，因为构建流程会把 .NET 10 预览版 SDK、WASI SDK 25 和 CCK WASM 模块 0.0.86 下载到 `ChilloutVR/CVRBuildTools/`，即本地应用数据目录（Windows 上是 `%LOCALAPPDATA%`）下的同名子目录。

## 创建脚本组件

在 Unity 中选择 Assets > Create > CVR Wasm Behavior (C#)。新文件使用以下模板。

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

脚本类必须直接或间接继承 `WasmBehaviour`。如果你要把它作为组件挂到 GameObject 上，就要用非抽象类，因为 `WasmBuildProcessor` 会跳过描述符列表中的抽象类型。

保留 `partial` 关键字。`WasmBehaviour` 的子类和你用 `[WasmSerialized]` 标记的自定义类都必须用这个关键字声明。构建流程会生成类的另一部分，接入序列化器。`WasmBehaviour` 类即使漏写 `partial`，也仍能通过编译，但无法正确序列化，很容易漏查。

你可以使用文件范围的命名空间，也可以在每个文件中只定义一个顶级类型。CCK 只编译构建时收集到的文件路径，不会把整个 Unity `asmdef` 所包含的代码都编译进去。

## 接入事件

构建处理器按方法名识别事件。给公有或私有方法取一个与任一枚举成员相同的名称，对应事件触发时就会自动调用它。

### 常用 Unity 事件

下面是几个常用事件。完整列表见[事件](./events.md)页。

```csharp
void Awake()            { }
void Start()            { }
void Update()           { }
void LateUpdate()       { }
void FixedUpdate()      { }
void OnEnable()         { }
void OnDisable()        { }
void OnDestroy()        { }
void OnTriggerEnter(Collider other) { }
void OnCollisionEnter(Collision hit) { }
```

### 游戏事件

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` 只在所有者变更时触发，而当前游戏构建版本中的 `Networking.GetInstanceOwner()` 无法返回真实玩家。因此脚本不能靠这两个接口查询当前所有者。要让一位玩家负责决定共享状态，可以采用[网络](networking.md#authority-patterns)一节中按最小网络 ID 选出权威端的做法。

### 不可用的 Unity 事件

`WasmBehaviour` 为 `OnServerInitialized`、`OnConnectedToServer`、`OnGUI`、`OnApplicationQuit`、`OnApplicationFocus(bool)` 和 `OnApplicationPause(bool)` 提供的是空存根。即使你定义了这些方法，运行时也不会调用。这些存根定义在 `#if !CVR_SCRIPTING_ENVIRONMENT` 条件编译块中，所在类是 `WasmScripting.WasmBehaviour`。

## 序列化状态

公有字段默认会序列化。你可以用 `WasmScripting` 中的特性逐个调整字段的行为。

```csharp
using WasmScripting;

public partial class Score : WasmBehaviour
{
    public int points;                 // serialized

    [NonWasmSerialized]
    public float uiJiggleTimer;        // NOT serialized (transient UI state)

    [WasmSerialized]
    private int hiddenCombo;           // private, BUT serialized

    [WasmSerialized]
    private CustomBag savedBag;        // custom class must also carry [WasmSerialized]
}
```

未标记任何特性时，C# 基本类型（如 `int`、`bool`、`string`、`float`）、`UnityEngine.Object` 引用、数组、`IList<T>` 和 `IDictionary<K,V>` 默认会序列化（来源为 `WasmScripting.allow`）。完整规则见[序列化](serialization.md)。

## 挂到内容根对象上

角色、道具或世界的根 GameObject 必须带有 `CCKWasmProjectDescriptor`。在 Inspector 中选择 `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor` 添加它。下面是 `WasmScripting.CCKWasmProjectDescriptor` 的字段。

| 字段 | 用途 |
| --- | --- |
| `enableDebugging` | 用 `Debug` 配置构建。构建较慢，产物包含调试符号。在 Play Mode 中也会自动切换。 |
| `enableReflection` | 在生成的 csproj 中省略 `<IlcDisableReflection>true</IlcDisableReflection>`。这样可以用运行时反射，但 `.wasm` 文件会大很多。 |
| `includedScripts[]` | 列出的 C# 脚本都会编译进模块，即使层级中没有组件用到它们。每项包含 `isActive` 和一个 `MonoScript` 引用。 |
| `projectDefines[]` | 自定义预处理器符号（`isActive` 和 `define`）。名称会自动转换为合法的标识符。 |
| `externalProjectPath` | 你自己的 `.csproj` 路径。设置后，构建流程会跳过 csproj 生成，直接对该项目运行 `dotnet publish`，并将其产物用作模块。 |

构建流程有两种方式纳入脚本。通常把你的 `WasmBehaviour` 子类挂到根对象下的任意 GameObject 上即可，构建处理器会扫描这个层级。对于辅助类型，或者只在运行时动态调用、从不挂成组件的回调，可以把对应的 `MonoScript` 加到 `includedScripts`。

## 编译符号

生成的 csproj 会根据正在构建的内容类型，在 `CVR_SCRIPTING_CONTEXT_AVATAR`、`CVR_SCRIPTING_CONTEXT_PROP` 和 `CVR_SCRIPTING_CONTEXT_WORLD` 中定义且只定义一个符号。它还会添加 `projectDefines` 中的自定义符号。

从 CCK 4.0.2 Preview.3 起，这个上下文符号尤其重要。世界模块使用世界链接器，道具和角色模块则使用道具链接器。道具链接器没有对象创建、全局渲染和物理设置、`Input`、计算功能、`World`、`WorldSettings`、`WorldPermissions` 或 `FileStorage` 对应的绑定。在道具或角色脚本中调用这些接口可以通过编译，但运行时没有效果，因此要把仅限世界的代码放在 `#if CVR_SCRIPTING_CONTEXT_WORLD` 条件编译块里。详见权限页的[链接器](permissions.md#layer-1-the-linker)一节。

脚本环境中还定义了 `CVR_SCRIPTING_ENVIRONMENT`（`WasmScripting.WasmBehaviour` 在文件开头用到了这个符号）。它可以把 Unity 编辑器工具和编译到 WASM 的代码分开。例如，可以用 `#if !CVR_SCRIPTING_ENVIRONMENT` 将仅在编辑器中可用的类型排除在 WASM 编译之外。

## 调用脚本方法

脚本内部按普通 C# 方法调用来写。对于 Unity 的 `UnityEvent` 系统发起的脚本组件调用（例如 `Button.onClick`），构建处理器会自动改写持久化调用，让它们经过 `TriggerScriptEvent(...)`。具体过程见[Unity 事件重新绑定](unity-events-rewiring.md)。

## 当前限制

所有 `WasmBehaviour` 子类和带 `[WasmSerialized]` 的自定义类都要声明为 `partial`，序列化代码生成器需要这个关键字。

主场景以外的预制件上的脚本不会编译进 WASM 模块，这是 CCK 的限制。把你需要的对象放进主场景，先保持停用，需要时再用它们创建实例。遍历场景外预制件的层级也会报权限错误，因为作用域解析器会把其中的对象标记为 `CVRScriptScopeContext.None`，而所有访问检查都会拒绝这个作用域。

角色脚本在当前客户端中无法通过访问检查。角色根对象会被解析为所有者上下文 `None`，因此所有调用 `CheckAccess` 的绑定都会对角色脚本抛出异常。具体原因见权限页的[脚本上下文](permissions.md#layer-2-the-script-context)一节。

目前不支持 `ScriptableObject` 字段。把共享数据放在 `WasmBehaviour` 组件的序列化字段中。

`[DefaultExecutionOrder]` 不会改变脚本相对于 Unity 或 CVR 内置系统的执行顺序。同一虚拟机中的脚本组件也没有可依赖的执行顺序。需要在其他逻辑都跑完后执行时，用 `PostUpdate`、`PostLateUpdate` 或 `PostFixedUpdate`（见事件页的[执行顺序](events.md#execution-order)）。

`Animator` 无法给 `WasmBehaviour` 的字段做动画。需要驱动这些状态时，从脚本调用方法。

`StartCoroutine` 和异步写法都在 WASM 的单个线程上运行，等待期间不会把执行权交还给 Unity。需要定期执行的任务放在 `Update` 或 `FixedUpdate` 中。

## 构建前检查

检查根对象上有没有 `CCKWasmProjectDescriptor`，以及每个引用的 `MonoScript` 类型是否都继承了 `WasmBehaviour` 并声明为 `partial`。脚本要避开 `Application`、`System.IO` 和 `System.Net` 等不可用的 API，道具和角色脚本也要避开仅限世界的 API（见[未开放的 API](api/not-exposed.md)），同时别依赖上面列出的不可用 Unity 事件。

要保留到游戏运行时的状态，必须放在符合默认序列化规则或带有 `[WasmSerialized]` 的字段里。运行时要实例化的 GameObject 必须已经放在主场景中，停用也可以。`WasmBehaviour` 不能含有 `ScriptableObject` 字段。

## 来源

| 来源 | 内容 |
| --- | --- |
| `WasmScripting.WasmBehaviour` | WASM 脚本继承的 `MonoBehaviour` 基类。它也包含 `OnGUI`、`OnApplicationQuit`、`OnApplicationFocus`、`OnApplicationPause`、`OnServerInitialized` 和 `OnConnectedToServer` 的空存根。 |
| `WasmScripting` 命名空间（Assembly-CSharp.dll） | `ExternallyVisibleAttribute`、`SerializationAttributes`（`WasmSerialized`、`NonWasmSerialized`）、`WasmRuntimeInitializeOnLoadMethod`。 |
| `WasmScripting.CCKWasmProjectDescriptor` | 描述符的字段（`enableDebugging`、`enableReflection`、`includedScripts`、`projectDefines`、`externalProjectPath`）。 |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | `Assets > Create > CVR Wasm Behavior (C#)` 使用的模板。 |

## 相关页面

[事件](events.md)列出了完整的事件清单和签名，[权限](permissions.md)解释了调用为什么可能抛出 `WasmAccessDeniedException`，[构建流程](build-pipeline.md)介绍点击 CCK 的构建按钮后会发生什么。
