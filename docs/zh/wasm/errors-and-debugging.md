---
title: 编译错误与调试
description: 按阶段排查 ChilloutVR WASM 脚本的问题，从验证器报告的错误 ID、Unity 构建失败，到游戏运行时的日志。
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

WASM 脚本可能在三个阶段出问题。cvr.wiki 验证器报告 C# 编译器的诊断 ID（`CS` 和 `WASM`）以及 ChilloutVR 自身的诊断 ID（`CVR`）。CCK 构建模块时，Unity Console 会显示构建错误，游戏则把脚本运行时的情况写进 `Player.log`。先修复验证器报告的所有错误，再到 Unity Console 查看构建失败的原因。如果脚本能编译却运行不正常，请在重启游戏前保存 `Player.log`。

## 错误来自哪里

脚本从编写到在游戏中运行，会经过三道检查。每个阶段报告问题的位置都不同。

| 阶段 | 在哪里看 | ID 或标记 | 能发现的问题 |
| --- | --- | --- | --- |
| 1. 验证器 | [脚本验证器](validator.mdx)、`POST https://cvr.wiki/api/validate`，或 MCP 工具 `validate_script` | `CS####`、`WASM####`（来源为 `roslyn`）和 `CVR####`（来源为 `cvr`） | 验证器使用 0.0.86 版 CCK WASM 模块及其源代码生成器实际编译脚本，找出 C# 编译错误。它还检查 ChilloutVR 自己的规则，例如使用未绑定的 API、在道具或角色中调用仅限世界的 API、使用会被移除的组件，以及缺少 `partial` 或 `[ExternallyVisible]`。 |
| 2. Unity 中的 CCK 构建 | 先在 Unity Console 中显示，随后弹出「Script Compilation Failed」对话框 | `error CS`、`error NETSDK`、`error WASM`、`WasmCompilationException` | 对构建收集到的所有脚本执行同样的编译检查，也会报告工具链下载和安装的问题。 |
| 3. 游戏运行时 | 游戏数据文件夹中的 `Player.log` | `WasmAccessDeniedException`、`TrapException`、`No WasmModuleAsset found` 等 | 访问检查、超出计算预算、保护机制拦截、模块缺失、世界权限、网络故障，以及你自己的 `Debug.Log` 输出。 |

按顺序排查。验证器报错的脚本在 CCK 构建时也会失败。即使构建通过，脚本进了游戏也可能毫无反应。前两步都通过后，就到游戏日志里找线索。

## ChilloutVR 检查（CVR ID）

验证器用 `source: "cvr"` 标记这组诊断，每个 ID 的含义固定。自动模式下，每项检查采用表中列出的第一个严重级别。选定内容类型（`world`、`prop` 或 `avatar`）后，内容类型相关检查（`CVR0101` 到 `CVR0104`）会升为第二个级别。

| ID | 严重级别 | 含义 | 修复方法 |
| --- | --- | --- | --- |
| `CVR0001` | 错误 | `{`、`(` 或 `[` 未配对，或者字符串、插值字符串、字符字面量或块注释未闭合。 | 补上消息指出的括号或结束符。后续报错往往也会随之消失。 |
| `CVR0002` | 错误 | `using` 引用了沙箱中没有的命名空间，例如 `System.IO`、`System.Net` 或 `System.Runtime.InteropServices`。 | 删除这条 `using` 和依赖它的代码。可在[未开放的 API](api/not-exposed.md)中查找替代方案。 |
| `CVR0003` | 错误 | 使用了沙箱中没有的类型，例如 `UnityEngine.Application` 或 `System.IO.File`。 | 改用已绑定的类型，例如在世界中用 `FileStorage` 代替 `File`。 |
| `CVR0004` | 错误 | 使用了 `[DllImport]`。模块无法加载原生库。 | 删除这个特性。模块不支持原生互操作。 |
| `CVR0005` | 警告 | 使用了反射，例如 `Activator.CreateInstance`、`Type.GetType`、`.GetMethod(`、`Reflection.Emit` 或 `dynamic`。默认构建会设置 `IlcDisableReflection`。 | 改用 `switch` 或委托表。也可以在 `CCKWasmProjectDescriptor` 上开启 `enableReflection`，这样会增大模块体积。 |
| `CVR0006` | 错误 | 类继承了 `MonoBehaviour`。 | 改为继承 `WasmScripting.WasmBehaviour`。 |
| `CVR0007` | 警告 | 文件中没有类继承 `WasmBehaviour`，构建时找不到可运行的脚本类。 | 工具类文件可以忽略这条警告。否则，让你的脚本类继承 `WasmBehaviour`。 |
| `CVR0008` | 警告 | `WasmBehaviour` 类或带 `[WasmSerialized]` 的类型没有声明为 `partial`。 | 用 `public partial class` 声明。对于 `WasmBehaviour`，编译时还会报 `CS0260`。 |
| `CVR0009` | 警告 | 使用了 WASM 不会分发的 Unity 事件，例如 `OnGUI` 或 `OnApplicationQuit`。这类事件在 `WasmBehaviour` 上只是空存根。 | 把逻辑移到会分发的事件中。见[事件](events.md)。 |
| `CVR0010` | 提示 | 列出脚本实现的 Unity 事件。 | 无需修复。核对你要用的事件是否都在列表中，拼错的名称不会出现在这里。 |
| `CVR0011` | 提示 | 列出脚本实现的游戏事件。 | 同 `CVR0010`。 |
| `CVR0012` | 错误 | 调用了 CCK 存根中不存在的 CVR API 类型成员。诊断会列出可用方法和最接近的一项。 | 从列表中选一个可用的方法。 |
| `CVR0013` | 警告 | 已绑定的 Unity 类型上有个成员未通过游戏的绑定层开放。诊断会给出最接近的成员。 | 改正拼写，或在[绑定列表](api/bindings-surface.mdx)中选择已绑定成员。 |
| `CVR0014` | 警告 | 局部变量的类型没有绑定，CCK 和当前脚本中也没有该类型的声明。 | 补上缺少的 `using`，或者把所有脚本放在一起检查这个类型（见下方的 `CS0246`）。 |
| `CVR0015` | 警告 | 字段的类型有同样的问题。 | 同 `CVR0014`。 |
| `CVR0016` | 提示 | 私有字段没有 `[WasmSerialized]`，序列化时不会保存该字段。 | 需要保留字段值时加上 `[WasmSerialized]`，否则可以忽略。见[序列化](serialization.md)。 |
| `CVR0017` | 警告 | UI 类型没有专用的绑定类，例如 `UnityEngine.UI.Button` 或 `TMP_InputField`。 | 在 Inspector 中用 UnityEvent 的持久化监听器把 UI 接到脚本上。脚本里不要直接调用该 UI 类型的方法。 |
| `CVR0018` | 提示 | 有一个公开、非静态、最多接收一个参数的 `void` 方法，且它不是事件。要让 UnityEvent 调用它，必须加上 `[ExternallyVisible]`。 | 给按钮、开关或 `CVRInteractable` 调用的每个方法加上 `[ExternallyVisible]`。 |
| `CVR0019` | 警告 | 非公开方法使用了 `[ExternallyVisible]`。 | 把方法声明为 `public`。 |
| `CVR0020` | 警告 | 带 `[ExternallyVisible]` 的方法有多个参数。持久化调用最多只能传一个实参。 | 只接收一个 `int`、`float`、`string`、`bool` 或 `Object` 参数。 |
| `CVR0021` | 警告 | `TriggerScriptEvent("Name")` 或 `SendCustomEvent("Name")` 指定的方法缺少 `[ExternallyVisible]`，按名称分发时找不到它。 | 加上 `[ExternallyVisible]`。 |
| `CVR0101` | 警告、错误 | 在道具或角色中使用了仅限世界的 API。模块可以加载，但调用不会执行任何操作，只会返回默认值。 | 用 `#if CVR_SCRIPTING_CONTEXT_WORLD` 包住调用，或把逻辑移到世界脚本中。 |
| `CVR0102` | 警告、错误 | 此内容类型会移除这种组件，所以 `GetComponent` 始终找不到它。 | 改用列在该内容类型白名单中的组件。 |
| `CVR0103` | 提示、错误 | API 在此内容类型中会抛出异常。当前游戏版本中，角色脚本调用任何带访问检查的成员都会遇到这个问题。 | 在该内容类型中避开这个调用。见[权限](permissions.md)。 |
| `CVR0104` | 提示、警告 | 组件只会保留在你自己的角色上。 | 编写脚本时，要考虑其他玩家看到的角色副本上没有这个组件。 |
| `CVR0105` | 提示、警告 | 某成员只有部分重载在道具和角色中有绑定。当前游戏版本没有这样的成员，所以一般不会看到这条诊断。 | 使用类型参考页列出的重载，或把调用移到世界脚本里。 |

任一来源只要有一条诊断的严重级别为错误，响应里的 `success` 就是 false。CVR 检查逐个文件读取。如果一个类型声明在你的另一个脚本里，请把所有文件一起放进 `files` 提交，否则会看到 `CVR0014` 或 `CVR0015`。

## C# 编译错误

`roslyn` 诊断来自使用 CCK WASM 模块编译脚本的过程，和 CCK 构建时 Unity 报出的编译错误相同。下表列出创作者最常遇到的几种错误、验证器返回的原始消息，以及它们在 ChilloutVR 中出现的原因。

| ID | 消息（节选） | 在 ChilloutVR 中的原因 | 修复方法 |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCK 源代码生成器会给每个 `WasmBehaviour` 生成另一份 `partial` 声明，用于序列化和分发事件。 | 写成 `public partial class Hello : WasmBehaviour`。 |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | 成员名拼错了，或适配程序集中没有这个成员。通常会同时报 `CVR0013`，并给出建议。 | 使用建议的成员，或查阅[绑定列表](api/bindings-surface.mdx)。 |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | CVR API 类型中没有这个静态成员。同时报告的 `CVR0012` 会列出可用的方法。 | 从列表中选一个方法。 |
| `CS0246` | The type or namespace name 'DoorController' could not be found | 缺少 `using`，或声明该类型的另一个脚本没有参与编译。 | 加上 `using`。用验证器时，把所有脚本放到 `files` 一起提交。在 Unity 中，确认另一个脚本已挂在层级中的 `WasmBehaviour` 上，或列在 `CCKWasmProjectDescriptor` 的 `includedScripts` 中。不属于行为脚本的工具类必须列在这里。 |
| `CS0103` | The name 'Application' does not exist in the current context | 变量没有声明，或适配层缺少这个 Unity 类型。Unity 编辑器自己的编译可能通过，WASM 编译仍会失败。如果这个类型不在沙箱中，还会同时报 `CVR0003`。 | 声明变量，或改用已绑定的类型。 |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | 类型不匹配，常见原因是猜错了 CVR 方法的返回类型。 | 到 [CVR 宿主函数](api/cvr-bindings.md)查方法签名，再显式转换类型。 |
| `CS0115` | 'Hello.Update()': no suitable method found to override | `WasmBehaviour` 按名称查找 Unity 事件方法，无需重写基类方法。 | 去掉 `override`，写成 `void Update()`。 |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | 类继承了 `MonoBehaviour`，但适配层中的这个类型没有无参构造函数，此时还会报 `CVR0006`。如果带 `[WasmSerialized]` 的类型只有带参数的构造函数，也会报这个错误，因为生成的代码会调用 `new T()`。 | 改为继承 `WasmBehaviour`，或为要序列化的类型添加公开的无参构造函数。 |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | 带 `[WasmSerialized]` 的类型把无参构造函数声明为私有。还会同时报 `WASM0001`。 | 把构造函数改为公开。 |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | `WasmBehaviour` 或带 `[WasmSerialized]` 的类型没有可访问的无参构造函数时，CCK 源代码生成器会报告这条诊断。游戏用 `new T()` 创建行为实例。 | 删掉构造函数，或把它改为公开。初始化代码放到 `Awake` 或 `Start` 中。 |

`CS0169`（字段从未使用）这类警告不会中止构建。`WASM0001` 是 0.0.86 版 CCK WASM 模块唯一的源代码生成器诊断 ID。

## Unity 中的构建错误

构建或上传内容时，CCK 会收集脚本，按需安装工具链，再运行 `dotnet publish`。[构建流程](build-pipeline.md)介绍了各个步骤和生成的项目。这里介绍出错时你会看到什么。

进度条会显示当前步骤。「Installing .NET SDK」「Installing WASI SDK」和「Installing CCK Wasm Module」会把工具链下载到本地应用数据文件夹下的 `ChilloutVR/CVRBuildTools/`，各项只需安装一次。「Compiling Wasm」和「Compiling Scripts」表示正在编译，出现「Importing Compiled Wasm Module」时，编译已完成。

`Assembly-CSharp-Editor.dll` 中的 `WasmBuildUtility` 会逐行读取编译器的标准输出和标准错误。包含 `: warning ` 的行记为警告，包含 `: error ` 的行无论 ID 是什么都记为错误，包括 `error CS`、`error NETSDK` 和源代码生成器的 `error WASM0001`。只要读到错误行，或 `dotnet publish` 的退出码非零，构建就会失败。CCK 会抛出 `WasmCompilationException`，其中包含退出码和警告以外的所有输出行，随后弹出标题为「Script Compilation Failed」的对话框，提示「Check logs for more info.」。到 Console 的红色日志行和异常消息里查看具体原因。

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

在上面的表里查错误 ID，也可以把脚本贴到验证器里。验证器会报告同样的错误，并给出行号和列号。

普通输出默认不显示在 Console 里。要查看这些行，请在 CCK 控制面板的 Settings 选项卡中启用「Verbose Wasm Build」。构建失败时，这些行也会出现在异常消息里。如果编译成功，但 `Assets/WasmModule.wasm` 仍然不存在或导入失败，构建会因 `FileNotFoundException` 中止，异常会指出这个文件。

在 CCK 4.0.3-Preview.2-WASM 之前，CCK 只把包含 `error CS` 或 `error NETSDK` 的行当成错误，也不会检查退出码。即使出现 `WASM0001`，构建也会继续使用已有的 `Assets/WasmModule.wasm`。因此，旧版 CCK 构建的内容可能带着旧模块，也可能根本没有模块。如果改了脚本却在游戏里看不到变化，或日志里出现 `No WasmModuleAsset found`，请用当前版本的 CCK 重新构建。

下载失败时会看到 `Failed to install .NET SDK 10.0.100-preview.5.25277.114`、`Failed to install WASI SDK 25.0` 或 `Failed to install latest CCK Wasm Module`。随后会记录异常，通常是下载时的网络错误，并弹出同一个对话框。确认编辑器能访问 `dot.net`、`github.com` 和 `files.chilloutvr.net`，再重新构建。CCK 会检查 .NET 安装脚本的退出码，也会检查解包 WASI SDK 的 `tar` 命令的退出码。任一命令失败时，异常会列出命令、退出码和输出。如果安装失败后留下了损坏的文件夹，删除 `CVRBuildTools` 下的 `local-dotnet` 后重新构建。如果损坏的是 `wasi-sdk` 或 `CCKWasmModule`，就删除对应的文件夹再试。CCK 只在 Windows 和 Linux 版编辑器中安装工具链。首次构建卡住或报 `NETSDK1005` 时，见[故障排查中的构建部分](troubleshooting.md#build-time)。

构建时，CCK 会为每个以脚本为目标的 UnityEvent 持久化调用记录一行 `[RewireUnityEvents]` 日志，例如 `Door.Open() -> TriggerScriptEvent`。如果按钮点了没反应，在这里查找它的目标方法。如果对应的行以 `-> no-op (disabled)` 结尾，或有 `Unhandled argument mode` 警告，就能知道为什么没触发。[Unity 事件重新绑定](unity-events-rewiring.md)介绍了重新绑定的过程。

在 CCK 测试模式下，模块在编辑器中运行，`Debug.Log` 的输出会出现在 Unity Console 中。你可以用它快速检查脚本，之后还要进游戏确认。游戏对所有者和访问权限的处理与编辑器不同，角色脚本尤其容易受影响（见[权限](permissions.md)）。

## 在游戏中调试运行时问题

内容进了游戏后，宿主和你的脚本都会把消息写到 Unity 的游戏日志里。[游戏日志](/logs/)介绍日志的基本用法，这里介绍怎么从中找出 WASM 脚本的问题。

### 日志在哪里

当前游戏版本会把 `Player.log` 写入 Unity 的持久化数据路径。对 ChilloutVR 来说，就是 `AppData\LocalLow` 下的 `ChilloutVR\ChilloutVR` 文件夹。游戏自己的错误消息中把它写作 `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`。

| 系统 | 文件夹 |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| 使用 Proton 的 Linux | 游戏所在 Steam 库中的 `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` |

每次启动游戏，Unity 都会新建一个 `Player.log`，并把上一次的日志改名为 `Player-prev.log`。请在重启前保存日志。如果已经重启过一次，出问题的那次日志就在 `Player-prev.log` 里。再重启一次，这份日志就会被覆盖。

### 打开日志文件夹

打开游戏主菜单，进入 Settings，选中 Support 分类，再按「Open Logs Folder」。在 Windows 上，文件资源管理器会打开并选中 `Player.log`。在 Proton 下，这个按钮会启动 Wine 自带的文件资源管理器，可能打不开你的桌面文件管理器。直接前往上表中的文件夹更方便。

### 日志长什么样

游戏自己的日志会带上时间戳和输出消息的方法名。例如 `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Unity 的 `Debug` 类输出的日志没有时间戳，后面通常还会跟几行堆栈跟踪。

所有内容类型都绑定了 `Debug.Log`、`Debug.LogWarning` 和 `Debug.LogError`，会把你的消息原样交给 Unity 的 `Debug.Log`、`LogWarning` 和 `LogError`。日志行上看不出是哪段脚本写的，给每条消息加一个方便搜索的标签，例如 `[Door]`。也可以一起记录脚本用到的值，例如所有者上下文、玩家 ID 和 `WorldPermissions.CurrentPermissions` 的返回值。这样就能知道脚本走到这里时读到了什么。

绑定抛出异常时，宿主会记录 `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` 和完整的异常，再把异常传回脚本，你可以在那里捕获。导入项名称（例如 `FileStorage_fn_FileExists_1`）能让你查到具体是哪个 API 出了问题。如果脚本没有捕获异常，通常紧接着会再打印一遍消息，第二遍会以十六进制地址开头。

### 要搜索的日志行

| 搜索内容 | 含义 | 怎么处理 |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | 正在初始化世界的模块。 | 世界有脚本却没出现这行，说明世界缺少 `WasmVMAnchor`。重新构建世界。 |
| `Registering wasm for` | 正在初始化带模块的道具或角色。 | 没有这行，说明道具或角色上传时没有带上模块。 |
| `No WasmModuleAsset found on` | 内容有 `WasmVMAnchor`，但没有模块，上面的脚本都不会运行。 | 用当前版本的 CCK 重新构建，修复它报告的所有错误。 |
| `World processing was done late, WASM will not be available for this world.` | 宿主跳过了整个世界的 WASM 初始化。 | 宿主跳过了初始化，重新加入世界再试。无需修改脚本。 |
| `requires Self scope, the target object is ExternalContent` | 出现 `WasmAccessDeniedException`，因为脚本尝试写入自身内容根对象之外的对象。 | 只修改自身内容根对象下的对象。见[权限](permissions.md)。 |
| `requires Self owner context, this script runs as Other` | 调用只能在所有者的客户端执行，例如生成道具的玩家所用的客户端。 | 先检查 `WasmUtils.GetOwnerContext()`，或向所有者发一条网络消息。 |
| `this script runs as None` | 角色脚本触发了访问检查。在当前游戏版本中，这类检查都会失败。 | 角色脚本只调用无需访问检查的 API，或把逻辑移到道具或世界脚本中。 |
| `File Storage API is currently not permitted.` | 世界在用户授权前调用了 `FileStorage`。 | 用 `WorldPermissions.Request` 请求权限，等待 `OnWorldPermissionsChanged`。见[世界权限](world-permissions.md)。 |
| `only https protocol is allowed in http api` | 世界权限请求列出了非 HTTPS 地址。 | 只使用 `https://` 地址。 |
| `WasmVM threw a trap exception:` | 创建或加载行为实例时触发了 WASM 陷阱。虚拟机被标记为已崩溃，不再接收事件。 | 查看消息。`Awake`、`Start` 和字段初始化器应尽快执行完，并在这些地方捕获异常。 |
| `TrapException` | 事件执行期间触发了 WASM 陷阱。调用可能超过了[计算预算](limits.md#compute-budget)，或者模块遇到了未处理的异常或无效的内存访问。虚拟机会继续运行，所以同样的错误可能反复出现。 | 把耗时操作分到多帧执行，并捕获预期可能出现的异常。 |
| `WasmInvalidHandleException`，同时有 `is stale` | 脚本使用了已销毁的对象。 | 使用保存的引用前，先检查 `obj.IsDestroyed()`。 |
| `InvalidOperationException`，同时有 `capped at 1000`、`must be a finite number`、`Uninitialized texture creation is not allowed`、`Texture dimensions are out of range` 或 `Global shader properties must use an id` | 保护机制拒绝了传入的参数。 | 让参数符合[保护机制](limits.md#guards)规定的限制。 |
| `NotImplementedException` | 绑定存在，但当前构建版本还没有实现它。 | 换一种实现方式。见 [CVR 宿主函数](api/cvr-bindings.md)。 |
| `Purposely crashing the WasmVM.` | 脚本调用了 `WasmUtils.CrashVM()`。 | 如果是你有意调用的，这条消息就是预期结果。 |
| `No WasmBehaviour Exists With Id:` | 内容要运行一个模块中没有的行为脚本，通常是因为模块比场景旧。 | 重新构建，让模块与内容匹配。 |
| `Destroying the wrapper.` | 带脚本的对象未能实例化，宿主已将其移除。 | 查看紧随其后的异常。 |
| `Failed to stub unresolved import` | 模块导入了一个宿主无法补上存根的函数。 | 用当前版本的 CCK 重新构建。 |
| `Failed to load cached Wasm module` 或 `Failed to cache Wasm module for asset` | 模块缓存出了问题，游戏会直接从资源包编译模块。 | 单独出现这条消息不影响运行。 |
| `[Outbound] Dropped` | 发送一批网络消息时抛出了异常，这些消息已经丢失。 | 减少发送量，并查阅[网络通信](networking.md)。 |

有些问题不会留下日志。道具或角色调用仅限世界的 API 时，调用不会有任何效果。网络消息一旦超过 8113 字节，或超出 256 KB 的队列容量，就会直接丢弃。UnityEvent 的目标方法缺少 `[ExternallyVisible]` 时也不会被调用。遇到这些情况，可以用验证器和你自己加了标签的 `Debug.Log` 日志来排查。

## 面向 AI 助手

如果你是帮别人写 ChilloutVR 脚本的 AI 助手，每次都按以下步骤检查。

1. 先问清楚或根据上下文确定脚本用在哪种内容里，例如世界、道具或角色。内容类型决定了哪些 API 能用。
2. 只用文档中列出的接口。在[绑定列表](api/bindings-surface.mdx)的绑定浏览器、[CVR 宿主函数](api/cvr-bindings.md)或验证器里核对每个 CVR 和 Unity 成员。别自行猜测 API、重载或辅助方法。
3. 如果能访问 cvr.wiki，就验证脚本。调用 `https://cvr.wiki/api/mcp` 上 MCP 服务器的 `validate_script` 工具，或发起 `POST https://cvr.wiki/api/validate` 请求，通过 `User-Agent` 标明客户端名称，并把 `target` 设为对应的内容类型。互相引用的脚本要一起放进 `files` 提交。修复严重级别为错误的所有诊断，重新检查，直到 `success` 为 true。如果 `compiler` 为 `unavailable`，说明这次未能检查 C# 编译。
4. 如果无法访问 cvr.wiki，就别反复重试。很多 AI 沙箱只允许访问固定名单里的站点，请求可能还没离开你的环境就失败了。把脚本交给对方，请对方贴到[脚本验证器](validator.mdx)中，再发回验证器列出的错误。如果对方用的是 claude.ai，也可以在设置中把 `cvr.wiki` 加入允许访问的域名，或者把 `https://cvr.wiki/api/mcp` 添加为自定义连接器。
5. 警告也要读。`CVR0101`、`CVR0102` 和 `CVR0103` 表示脚本虽然能编译，但在某些内容类型中会失效或报错。`CVR0018` 和 `CVR0021` 会指出哪里缺少 `[ExternallyVisible]`。
6. 根据 `summary` 告诉对方脚本适用于哪些内容类型，以及需要在 Inspector 中配置什么，例如 UnityEvent 的连接、`includedScripts` 或世界权限。

如果对方说脚本能编译，但在游戏里运行不正常，先找对方要日志，再判断原因。

1. 问清脚本用在哪种内容里（世界、道具或角色），对方是否为内容的所有者（例如是否由对方生成道具或上传世界），以及预期结果和实际现象。
2. 用下面这段消息告诉对方怎么收集日志。
3. 在日志里搜索[上表](#log-lines-to-search-for)中的日志行、你加在 `Debug.Log` 消息上的标签，以及脚本里的类名和方法名。
4. 如果日志里没有线索，在出问题的代码前后加上带标签的 `Debug.Log`，重新验证脚本，再请对方发一份新日志。

```text
Could you send me the game log so I can see what the script is doing?

1. In ChilloutVR, open the main menu, go to Settings, choose Support, and press "Open Logs Folder".
   On Linux with Proton, open this folder in your Steam library instead:
   steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/
   (On Windows it is %USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\)
2. Send me Player.log. If you restarted the game after the problem happened, send Player-prev.log instead.
   Please do this before restarting the game again, because each launch replaces the old log.

Also tell me:
- Is the script on a world, a prop or an avatar, and did you upload or spawn it yourself?
- What did you expect to happen, and what happened instead?
```

验证器看不到场景、Inspector 里的事件连接或其他玩家，所以仅凭编译结果只能确认脚本通过了编译。推荐 API 前，先在绑定浏览器或验证器中核对。回复对方时，引用相关的几行日志就够了。

## 相关页面

[脚本验证器](validator.mdx)页面提供脚本编辑器和 API 参考，[故障排查](troubleshooting.md)按现象归纳了常见问题。[构建流程](build-pipeline.md)介绍如何构建模块。日志涉及的运行时规则见[限制](limits.md)、[权限](permissions.md)、[运行时生命周期](runtime-lifecycle.md)和[网络通信](networking.md)。[AI 辅助编写脚本](ai-assisted-authoring.md)提供了可交给 AI 工具的编写说明。
