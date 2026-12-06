---
title: 编写 WASM 脚本
description: "CVR WASM 脚本编写流程，包括创建 C# 文件、继承 WasmBehaviour、接入事件，以及通过项目描述符登记脚本。"
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

WASM 脚本是继承自 `WasmBehaviour` 的 C# 类。在已导入 CCK Wasm 包的 Unity 项目中，通过 `Assets > Create > CVR Wasm Behavior (C#)` 创建脚本，再为 avatar、道具或世界的根对象添加 `CCKWasmProjectDescriptor`。可以将脚本作为组件添加到任意子对象，也可以将脚本加入项目描述符的 `includedScripts` 列表。只要方法的名称与 `UnityEvents` 或 `GameEvents` 的某个枚举值相同，构建时就会自动识别该方法，运行时则在相应事件触发时调用它。

## 准备工作 [#prerequisites]

使用与 CVR CCK 相匹配的 Unity 版本，并向项目导入 `CVR.CCK.Wasm` 包。首次构建需要联网，以便构建流程将 .NET 10 预览版 SDK、WASI SDK 25 和 CCK WASM 模块 0.0.86 下载到 `ChilloutVR/CVRBuildTools/`，即本地应用数据目录（Windows 下为 `%LOCALAPPDATA%`）中的同名子目录。

## 脚本组件的创建 [#create-a-behaviour]

在 Unity 中选择 Assets > Create > CVR Wasm Behavior (C#)，即可按以下模板生成脚本文件。

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

脚本类必须直接或间接继承 `WasmBehaviour`。要将脚本作为组件添加到 GameObject，脚本类必须是非抽象类，因为 `WasmBuildProcessor` 会跳过项目描述符列表中的抽象类型。

保留 `partial` 关键字。`WasmBehaviour` 的子类和以 `[WasmSerialized]` 标记的自定义类都必须用这个关键字声明，构建流程才能为这些类补生成接入序列化器所需的代码。`WasmBehaviour` 子类即使漏写 `partial` 也能通过编译，因此这个错误往往要到序列化时才显现。

支持文件范围的命名空间，也支持每个文件只声明一个顶级类型。CCK 构建流程只编译收集到的文件路径所指向的源文件，范围并不覆盖整个 Unity `asmdef`。

## 事件接入 [#hook-events]

构建处理器根据方法名识别事件。将公有或私有方法命名为上述任一枚举中的成员名称，运行时便会在对应事件触发时自动调用该方法。

### 常用 Unity 事件 [#unity-events-subset]

以下列出常用事件，完整列表见[事件](./events.md)。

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

### 游戏事件 [#game-events]

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` 只在实例所有者变更时触发，而当前游戏版本中的 `Networking.GetInstanceOwner()` 不会返回实际的玩家，因此脚本无法通过这两者查询当前实例所有者。需要由一名玩家决定共享状态时，可按[网络通信](networking.md#authority-patterns)所述，选取网络 ID 最小的玩家作为权威端。

### 不可用的 Unity 事件 [#disallowed-unity-events]

`WasmBehaviour` 为 `OnServerInitialized`、`OnConnectedToServer`、`OnGUI`、`OnApplicationQuit`、`OnApplicationFocus(bool)` 和 `OnApplicationPause(bool)` 提供了空存根，因此即使在脚本中定义了这些方法，运行时也不会调用。这些存根位于 `#if !CVR_SCRIPTING_ENVIRONMENT` 条件编译块中，定义在 `WasmScripting.WasmBehaviour` 类内。

## 状态序列化 [#serialize-state]

公有字段默认会序列化，可用 `WasmScripting` 中的特性逐个调整字段的序列化行为。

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

未应用特性时，C# 基本类型（如 `int`、`bool`、`string`、`float` 等）、`UnityEngine.Object` 引用、数组、`IList<T>` 和 `IDictionary<K,V>` 均按默认规则序列化（规则见 `WasmScripting.allow`）。完整规则见[序列化](serialization.md)。

## 内容根对象与项目描述符 [#attach-to-a-content-root]

avatar、道具和世界的根 GameObject 都必须带有 `CCKWasmProjectDescriptor`。在 Inspector 中选择 `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor` 即可添加。下表列出 `WasmScripting.CCKWasmProjectDescriptor` 的字段。

| 字段 | 用途 |
| --- | --- |
| `enableDebugging` | 使用 `Debug` 配置构建，耗时更长，产物带有调试符号。进入 Play Mode 时也会自动切换此设置。 |
| `enableReflection` | 在生成的 csproj 中省略 `<IlcDisableReflection>true</IlcDisableReflection>`，以启用运行时反射。启用后，`.wasm` 文件会明显增大。 |
| `includedScripts[]` | 即使层级中没有使用这些 C# 脚本的组件，构建时也会将它们编译进模块。列表中的每项包含 `isActive` 和一个 `MonoScript` 引用。 |
| `projectDefines[]` | 自定义预处理器编译常量，每项包含 `isActive` 和 `define`。构建流程会自动将名称转换为有效的标识符。 |
| `externalProjectPath` | 自定义 `.csproj` 文件的路径。设置后，构建流程会跳过项目文件生成，直接对指定的项目运行 `dotnet publish`，并将输出作为模块纳入构建产物。 |

构建流程有两种收录脚本的方式。通常，将 `WasmBehaviour` 子类作为组件添加到根对象下的任一 GameObject 即可，构建处理器会扫描整个层级。对于辅助类型，或只通过动态调用使用、从未作为组件添加的回调，可将相应的 `MonoScript` 加入 `includedScripts`。

## 编译常量 [#compile-defines]

构建流程会根据内容类型，在生成的 csproj 中从 `CVR_SCRIPTING_CONTEXT_AVATAR`、`CVR_SCRIPTING_CONTEXT_PROP` 和 `CVR_SCRIPTING_CONTEXT_WORLD` 三者中仅定义一个，并一并写入 `projectDefines` 中的自定义编译常量。

从 CCK 4.0.2 Preview.3 起，内容类型会影响模块所用的链接器，因此区分上下文的编译常量比以往更重要。世界模块使用世界链接器，道具和 avatar 模块则使用道具链接器。后者未开放对象创建、全局渲染和物理设置、`Input`、计算功能，以及 `World`、`WorldSettings`、`WorldPermissions` 和 `FileStorage`。从道具或 avatar 脚本调用这些接口虽然可以通过编译，运行时却无效果，因此应将仅限世界的代码放入 `#if CVR_SCRIPTING_CONTEXT_WORLD` 条件编译块。两种链接器的区别见权限页的[链接器](permissions.md#layer-1-the-linker)一节。

脚本环境还定义了 `CVR_SCRIPTING_ENVIRONMENT`（`WasmScripting.WasmBehaviour` 在文件开头使用了这一编译常量）。借助它可以区分 Unity 编辑器工具与需要编译为 WASM 的代码，例如用 `#if !CVR_SCRIPTING_ENVIRONMENT` 将仅供编辑器使用的类型排除在 WASM 编译之外。

## 脚本方法调用 [#invoke-and-call]

脚本内部采用常规的 C# 方法调用。对于 Unity 的 `UnityEvent` 系统向脚本行为发起的调用（例如 `Button.onClick`），构建处理器会自动改写持久化调用，使其经由 `TriggerScriptEvent(...)` 转发。具体流程见[Unity 事件重新绑定](unity-events-rewiring.md)。

## 当前限制 [#current-limitations]

序列化代码生成器要求所有 `WasmBehaviour` 子类和带 `[WasmSerialized]` 的自定义类均声明为 `partial`。

受 CCK 限制，主场景外的预制件所挂载的脚本不会编译进 WASM 模块。将运行时需要的对象放在主场景中，先保持停用，待需要时再从场景中的对象创建实例。遍历场景外的预制件也会触发权限错误，因为作用域解析器会将预制件内的对象标记为 `CVRScriptScopeContext.None`，所有访问检查都会拒绝这一作用域。

当前客户端会将 avatar 根对象的所有者上下文解析为 `None`，所以 avatar 脚本无法通过访问检查，凡是调用 `CheckAccess` 的绑定都会抛出异常。具体原因见权限页的[脚本上下文](permissions.md#layer-2-the-script-context)一节。

当前版本不支持 `ScriptableObject` 字段，可将共享数据保存在 `WasmBehaviour` 组件的序列化字段中。

`[DefaultExecutionOrder]` 无法调整脚本与 Unity 或 CVR 内置系统之间的执行先后，同一虚拟机中各脚本行为的执行顺序也不宜作为依赖。需要等其他逻辑全部执行完毕时，使用 `PostUpdate`、`PostLateUpdate` 或 `PostFixedUpdate`（见事件页的[执行顺序](events.md#execution-order)）。

`Animator` 无法通过动画改变 `WasmBehaviour` 的字段值。需要更新这些状态时，由脚本调用相应方法。

`StartCoroutine` 和异步代码都在 WASM 的同一个线程上运行，两次等待之间也不会将执行权交还给 Unity。将周期性任务放在 `Update` 或 `FixedUpdate` 中。

## 构建前检查 [#before-you-build]

确认根对象带有 `CCKWasmProjectDescriptor`，并且每个引用的 `MonoScript` 所对应的类型都继承自 `WasmBehaviour`，且声明为 `partial`。检查脚本是否使用了 `Application`、`System.IO` 和 `System.Net` 等不可用的 API，或在道具和 avatar 脚本中调用了仅限世界的 API（见[未开放的 API](api/not-exposed.md)），并确认脚本不依赖前文列出的不可用 Unity 事件。

要将状态保留到游戏运行时，必须将其存入符合默认序列化规则或以 `[WasmSerialized]` 标记的字段。运行时需要实例化的 GameObject 必须预先放在主场景中，可以保持停用。`WasmBehaviour` 中不得包含 `ScriptableObject` 字段。

## 源码参考 [#source]

| 来源 | 内容 |
| --- | --- |
| `WasmScripting.WasmBehaviour` | WASM 脚本继承的 `MonoBehaviour` 基类，其中定义了 `OnGUI`、`OnApplicationQuit`、`OnApplicationFocus`、`OnApplicationPause`、`OnServerInitialized` 和 `OnConnectedToServer` 的空存根。 |
| `WasmScripting` 命名空间（Assembly-CSharp.dll） | `ExternallyVisibleAttribute`、`SerializationAttributes`（`WasmSerialized`、`NonWasmSerialized`）、`WasmRuntimeInitializeOnLoadMethod`。 |
| `WasmScripting.CCKWasmProjectDescriptor` | 项目描述符的字段（`enableDebugging`、`enableReflection`、`includedScripts`、`projectDefines`、`externalProjectPath`）。 |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | 通过 `Assets > Create > CVR Wasm Behavior (C#)` 创建脚本时使用的模板。 |

## 相关页面 [#related]

完整的事件及其签名见[事件](events.md)，调用可能抛出 `WasmAccessDeniedException` 的原因见[权限](permissions.md)，点击 CCK 构建按钮后触发的各项操作见[构建流程](build-pipeline.md)。
