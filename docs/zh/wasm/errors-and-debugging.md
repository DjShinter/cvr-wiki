---
title: 编译错误排查与运行时调试
description: 结合验证器的诊断 ID、Unity 的构建错误和游戏日志，定位 ChilloutVR WASM 脚本在各阶段的问题。
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "6f0f56cc9bef"
---

WASM 脚本可能在验证、构建或运行时出错。cvr.wiki 验证器用 `CS` 和 `WASM` 标记 C# 编译诊断，用 `CVR` 标记 ChilloutVR 诊断。Unity 的 Console 会显示 CCK 构建模块时遇到的问题，游戏则把运行时的消息写入 `Player.log`。排查时先修复验证器报告的所有错误，再到 Console 查看构建失败的原因。如果脚本能编译却无法正常运行，应在重启游戏前保存 `Player.log`。

## 错误排查阶段 [#where-errors-come-from]

从验证脚本到在游戏中运行脚本，共有三个排查阶段，各有对应的诊断入口。

| 阶段 | 查看位置 | ID 或标记 | 排查范围 |
| --- | --- | --- | --- |
| 1. 脚本验证 | [脚本验证器](validator.mdx)、`POST https://cvr.wiki/api/validate` 或 MCP 工具 `validate_script` | `CS####`、`WASM####`（来源为 `roslyn`）和 `CVR####`（来源为 `cvr`） | 验证器使用 0.0.86 版 CCK WASM 模块及其源代码生成器实际编译脚本，以发现 C# 编译错误，同时按 ChilloutVR 的规则检查脚本，例如是否调用了未绑定的 API，是否在道具或 avatar 脚本中调用了仅限世界的 API，是否使用了会被移除的组件，以及是否缺少 `partial` 或 `[ExternallyVisible]`。 |
| 2. Unity 中的 CCK 构建 | Unity 的 Console 先显示错误，随后弹出「Script Compilation Failed」对话框 | `error CS`、`error NETSDK`、`error WASM`、`WasmCompilationException` | 检查本次构建收集的所有脚本是否存在同类编译错误，也会报告下载或安装工具链时遇到的问题。 |
| 3. 游戏运行时 | 游戏数据文件夹中的 `Player.log` | `WasmAccessDeniedException`、`TrapException`、`No WasmModuleAsset found` 等 | 访问检查、计算预算超限、保护机制拦截、模块缺失、世界权限和网络故障，以及脚本自身的 `Debug.Log` 输出。 |

按表中的顺序排查。验证器报错的脚本也无法通过 CCK 构建，即使构建成功，脚本在游戏中仍可能不起作用。验证和构建都通过后，只能从游戏日志中定位运行时问题。

## ChilloutVR 诊断（CVR ID） [#chilloutvr-checks-cvr-ids]

验证器以 `source: "cvr"` 标记这组诊断，各 ID 的含义始终一致。自动模式采用表中列在首位的严重级别，明确选定内容类型（`world`、`prop` 或 `avatar`）后，与内容类型相关的诊断（`CVR0101` 至 `CVR0104`）则提升到表中列出的第二个级别。

| ID | 严重级别 | 含义 | 修复方法 |
| --- | --- | --- | --- |
| `CVR0001` | 错误 | `{`、`(` 或 `[` 缺少配对符号，或字符串、插值字符串、字符字面量或块注释缺少结束符。 | 按诊断指出的位置补齐配对符号或结束符，后续错误通常也会随之消失。 |
| `CVR0002` | 错误 | `using` 引入的命名空间在沙箱中不可用，例如 `System.IO`、`System.Net` 或 `System.Runtime.InteropServices`。 | 移除这条 `using` 及依赖该命名空间的代码，替代方案见[未开放的 API](api/not-exposed.md)。 |
| `CVR0003` | 错误 | 脚本使用了沙箱中不可用的类型，例如 `UnityEngine.Application` 或 `System.IO.File`。 | 改用已绑定的替代类型，例如世界脚本可用 `FileStorage` 替代 `File`。 |
| `CVR0004` | 错误 | 脚本使用了 `[DllImport]`，而 WASM 模块无法加载原生库。 | 移除此特性，因为模块不支持原生互操作。 |
| `CVR0005` | 警告 | 脚本使用了反射，例如 `Activator.CreateInstance`、`Type.GetType`、`.GetMethod(`、`Reflection.Emit` 或 `dynamic`，而构建默认会设置 `IlcDisableReflection`。 | 改用 `switch` 或委托表。也可在 `CCKWasmProjectDescriptor` 中启用 `enableReflection`，但模块体积会增大。 |
| `CVR0006` | 错误 | 脚本类以 `MonoBehaviour` 为基类。 | 将基类改为 `WasmScripting.WasmBehaviour`。 |
| `CVR0007` | 警告 | 文件中没有继承 `WasmBehaviour` 的类，构建时扫描该文件也就找不到可运行的脚本类。 | 如果文件只提供辅助代码，可忽略此警告。否则，应让脚本类继承 `WasmBehaviour`。 |
| `CVR0008` | 警告 | `WasmBehaviour` 类或带有 `[WasmSerialized]` 特性的类型缺少 `partial` 修饰符。 | 使用 `public partial class` 声明该类。若缺少修饰符的是 `WasmBehaviour` 类，编译还会因 `CS0260` 失败。 |
| `CVR0009` | 警告 | 脚本使用了 WASM 不会分发的 Unity 事件，例如 `OnGUI` 或 `OnApplicationQuit`。在 `WasmBehaviour` 中，这类事件只有空存根。 | 将逻辑移到 WASM 会分发的事件中，详见[事件](events.md)。 |
| `CVR0010` | 提示 | 显示脚本实现了哪些 Unity 事件。 | 无需修复，但可核对预期实现的事件是否都在列表中。名称拼错的事件不会列出。 |
| `CVR0011` | 提示 | 显示脚本实现了哪些游戏事件。 | 处理方式同 `CVR0010`。 |
| `CVR0012` | 错误 | 脚本调用的 CVR API 类型成员在 CCK 存根中不存在。诊断会列出实际可用的方法，并指出其中最接近的一项。 | 选用列表中的方法，避免自行假定存在辅助方法。 |
| `CVR0013` | 警告 | Unity 类型已有绑定，但游戏的绑定层未开放脚本使用的成员，诊断会指出最接近的成员。 | 修正成员名的拼写，或从[绑定列表](api/bindings-surface.mdx)中选用已绑定的成员。 |
| `CVR0014` | 警告 | 局部变量使用的类型既没有绑定，也未在 CCK 或当前脚本中声明。 | 补齐缺少的 `using`，或将所有脚本一并提交验证，以便检查该类型（参见下文的 `CS0246`）。 |
| `CVR0015` | 警告 | 字段类型存在与上一项相同的问题。 | 处理方式同 `CVR0014`。 |
| `CVR0016` | 提示 | 私有字段缺少 `[WasmSerialized]`，因此序列化时不会保存其值。 | 如果需要跨序列化保留字段值，添加 `[WasmSerialized]`，否则可忽略此提示。详见[序列化](serialization.md)。 |
| `CVR0017` | 警告 | 脚本使用的 UI 类型没有对应的绑定类，例如 `UnityEngine.UI.Button` 或 `TMP_InputField`。 | 在 Inspector 中配置 UnityEvent 的持久化监听器，由 UI 触发脚本方法，并避免在脚本中调用该 UI 类型的方法。 |
| `CVR0018` | 提示 | 脚本声明了一个公开的非静态 `void` 方法，最多接收一个参数，且不属于事件方法。如果 UnityEvent 要调用该方法，就必须添加 `[ExternallyVisible]`。 | 给按钮、开关或 `CVRInteractable` 调用的所有方法加上 `[ExternallyVisible]`。 |
| `CVR0019` | 警告 | 带 `[ExternallyVisible]` 的方法不是公开方法。 | 将该方法声明为 `public`。 |
| `CVR0020` | 警告 | 带 `[ExternallyVisible]` 的方法声明了多个参数，而持久化调用只能传零个或一个实参。 | 将方法改为接收一个参数，参数类型为 `int`、`float`、`string`、`bool` 或 `Object`。 |
| `CVR0021` | 警告 | `TriggerScriptEvent("Name")` 或 `SendCustomEvent("Name")` 指定的方法缺少 `[ExternallyVisible]`，导致按名称分发事件时无法找到该方法。 | 为目标方法添加 `[ExternallyVisible]`。 |
| `CVR0101` | 警告、错误 | 道具或 avatar 脚本调用了仅限世界的 API。模块仍可加载，但调用不起作用，只返回默认值。 | 将调用放在 `#if CVR_SCRIPTING_CONTEXT_WORLD` 条件编译块中，或将相关逻辑移到世界脚本中。 |
| `CVR0102` | 警告、错误 | 游戏会从此类内容中移除这类组件，因此 `GetComponent` 始终无法找到它。 | 改用该内容类型白名单中的组件。 |
| `CVR0103` | 提示、错误 | 该 API 会在此类内容中抛出异常。当前游戏版本中，avatar 脚本调用带有访问检查的任何成员都会抛出异常。 | 避免在此类内容的脚本中发起该调用，详见[权限](permissions.md)。 |
| `CVR0104` | 提示、警告 | 游戏只在本地玩家使用的 avatar 上保留此组件。 | 编写脚本时应考虑到，其他玩家客户端上的该 avatar 副本不含此组件。 |
| `CVR0105` | 提示、警告 | 该成员只有部分重载对道具和 avatar 提供绑定。当前游戏版本没有这类成员，因此目前不会遇到此诊断。 | 选用类型参考页列出的重载，或将调用移到世界脚本中。 |

只要任一来源报告了严重级别为错误的诊断，响应中的 `success` 就会是 false。CVR 检查逐个读取文件，因此，如果引用的类型声明在另一个脚本中，就要通过 `files` 一并提交所有文件，否则验证器会报告 `CVR0014` 或 `CVR0015`。

## C# 编译错误 [#c-compiler-errors]

验证器使用 CCK WASM 模块编译脚本，因此 `roslyn` 诊断与 CCK 构建时 Unity 显示的编译错误相同。下表列出创作者最常遇到的错误，并附上验证器返回的原始消息和在 ChilloutVR 中出现这些错误的原因。

| ID | 消息（节选） | 在 ChilloutVR 中的原因 | 修复方法 |
| --- | --- | --- | --- |
| `CS0260` | Hello 类型的声明缺少 partial 修饰符，该类型已有另一处分部声明（Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists） | 为了支持序列化和事件分发，CCK 源代码生成器会为每个 `WasmBehaviour` 生成另一份 `partial` 声明。 | 将类声明写为 `public partial class Hello : WasmBehaviour`。 |
| `CS1061` | Transform 没有名为 positon 的成员（'Transform' does not contain a definition for 'positon'） | 成员名拼写有误，或适配程序集中没有该成员。验证器还会报告 `CVR0013` 并给出建议。 | 改用建议的成员，或到[绑定列表](api/bindings-surface.mdx)查找合适的成员。 |
| `CS0117` | Networking 没有名为 SendMesage 的成员（'Networking' does not contain a definition for 'SendMesage'） | CVR API 类型未定义该静态成员，验证器同时报告的 `CVR0012` 会列出实际可用的方法。 | 选用列表中的方法。 |
| `CS0246` | 找不到类型或命名空间名称 DoorController（The type or namespace name 'DoorController' could not be found） | 脚本缺少 `using`，或声明该类型的另一个脚本未参与本次编译。 | 补齐缺少的 `using`。使用验证器时，通过 `files` 一并提交所有脚本。在 Unity 中，确认场景层级中有使用该脚本的 `WasmBehaviour`，或已将脚本加入 `CCKWasmProjectDescriptor` 的 `includedScripts`。不属于脚本行为的辅助类必须列在该字段中。 |
| `CS0103` | 当前上下文中不存在名称 Application（The name 'Application' does not exist in the current context） | 脚本使用了未声明的变量，或使用了适配层未提供的 Unity 类型。后者即使能通过 Unity 编辑器自身的编译，也无法通过 WASM 编译。若该类型在沙箱中不可用，验证器还会报告 `CVR0003`。 | 声明缺少的变量，或将该类型替换为已绑定的类型。 |
| `CS0029` | 无法将 string 隐式转换为 int（Cannot implicitly convert type 'string' to 'int'） | 类型不匹配，常见原因是将 CVR 方法的返回值当作了其他类型。 | 在 [CVR 宿主函数](api/cvr-bindings.md)中核对方法签名，再显式转换类型。 |
| `CS0115` | Hello.Update() 找不到可重写的基类方法（'Hello.Update()': no suitable method found to override） | `WasmBehaviour` 按名称查找 Unity 事件方法，无需重写基类方法。 | 移除 `override`，将方法声明写为 `void Update()`。 |
| `CS7036` | 调用 MonoBehaviour.MonoBehaviour(long) 时未提供必需参数 id 对应的实参（There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)'） | 脚本类继承了 `MonoBehaviour`，而适配层中的该类型没有无参构造函数，因此验证器还会报告 `CVR0006`。如果带有 `[WasmSerialized]` 特性的类型只有有参构造函数，也会出现此错误，因为生成的代码会调用 `new T()`。 | 将脚本类改为继承 `WasmBehaviour`，或为待序列化的类型添加公开的无参构造函数。 |
| `CS0122` | 由于访问级别限制，无法访问 Data.Data()（'Data.Data()' is inaccessible due to its protection level） | 带有 `[WasmSerialized]` 特性的类型将无参构造函数声明为私有，验证器还会报告 `WASM0001`。 | 将无参构造函数改为公开。 |
| `WASM0001` | Hello 类必须具有可访问的无参构造函数（Class 'Hello' must have an accessible parameterless constructor） | `WasmBehaviour` 或带有 `[WasmSerialized]` 特性的类型没有可访问的无参构造函数时，CCK 源代码生成器会报告此错误。游戏通过 `new T()` 创建脚本行为的实例。 | 删除原有的构造函数，或将其改为公开，并将原先写在构造函数中的初始化代码移至 `Awake` 或 `Start`。 |

收到 `CS0169`（字段从未使用）等警告时，构建仍会继续。0.0.86 版 CCK WASM 模块仅定义了一个源代码生成器诊断 ID，即 `WASM0001`。

## Unity 构建错误 [#build-errors-in-unity]

构建或上传内容时，CCK 会先收集脚本，必要时安装工具链，再运行 `dotnet publish`。[构建流程](build-pipeline.md)介绍各个步骤及生成的项目，本节说明如何根据构建过程中的提示定位错误。

进度条显示当前步骤。出现「Installing .NET SDK」「Installing WASI SDK」或「Installing CCK Wasm Module」时，CCK 正将相应工具下载到本地应用数据文件夹下的 `ChilloutVR/CVRBuildTools/`，各项只需下载一次。「Compiling Wasm」和「Compiling Scripts」表示正在编译，进度进入「Importing Compiled Wasm Module」时，编译已经结束。

`Assembly-CSharp-Editor.dll` 中的 `WasmBuildUtility` 会逐行读取编译器的标准输出和标准错误。包含 `: warning ` 的输出行记为警告，包含 `: error ` 的输出行一律记为错误，不论诊断 ID 为何，因此 `error CS`、`error NETSDK` 和源代码生成器报告的 `error WASM0001` 都会被记为错误。只要有一行被记为错误，或 `dotnet publish` 返回非零退出码，构建就会失败。此时，CCK 会抛出 `WasmCompilationException`，附上退出码及除警告外的所有输出行，随后显示标题为「Script Compilation Failed」的对话框，其中只有提示「Check logs for more info.」。具体原因见 Console 中的红色日志行和异常消息。

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

可按错误 ID 查阅上表，也可将脚本粘贴到验证器中查看同一错误及其所在的行号和列号。

对于既非警告也非错误的输出行，只有在 CCK 控制面板的 Settings 选项卡中启用「Verbose Wasm Build」，才会在 Console 中显示。不过，构建失败时，异常消息也会附上这些输出行。即使编译成功，只要 `Assets/WasmModule.wasm` 仍不存在或无法导入，构建就会中止，并抛出指明该文件的 `FileNotFoundException`。

早于 4.0.3-Preview.2-WASM 的 CCK 只把包含 `error CS` 或 `error NETSDK` 的输出行记为错误，也不检查退出码。因此，即使遇到 `WASM0001`，构建仍会继续，并沿用已有的 `Assets/WasmModule.wasm`（如果存在）。使用旧版 CCK 构建的内容可能携带过时的模块，也可能没有模块。如果脚本改动在游戏中未生效，或游戏日志出现 `No WasmModuleAsset found`，应使用当前版本的 CCK 重新构建。

下载出错时，日志会显示 `Failed to install .NET SDK 10.0.100-preview.5.25277.114`、`Failed to install WASI SDK 25.0` 或 `Failed to install latest CCK Wasm Module`，随后记录异常（通常是下载过程中发生的网络错误），并弹出同一个对话框。确认编辑器可以访问 `dot.net`、`github.com` 和 `files.chilloutvr.net` 后，再重新构建。CCK 会检查 .NET 安装脚本和用于解包 WASI SDK 的 `tar` 命令的退出码。任一命令执行失败时，CCK 都会抛出异常，并在其中列出该命令、退出码和输出。若安装失败后留下了损坏的文件夹，可删除 `CVRBuildTools` 下的 `local-dotnet` 后重新构建。若损坏的是 `wasi-sdk` 或 `CCKWasmModule`，则删除相应的子文件夹后重新构建。CCK 只会在 Windows 和 Linux 版 Unity 编辑器中安装工具链。如果首次构建的进度停滞，或出现 `NETSDK1005`，参见[构建阶段的故障排查](troubleshooting.md#build-time)。

构建期间，每个以脚本为目标的 UnityEvent 持久化调用都会对应一条 `[RewireUnityEvents]` 日志，例如 `Door.Open() -> TriggerScriptEvent`。如果点击按钮后没有响应，可在这些日志中查找按钮调用的目标方法。该行末尾的 `-> no-op (disabled)` 或相应的 `Unhandled argument mode` 警告会说明调用未触发的原因。重新绑定的过程详见[Unity 事件重新绑定](unity-events-rewiring.md)。

使用 CCK 测试模式时，模块在编辑器内运行，`Debug.Log` 的输出会显示在 Unity 的 Console 中，便于快速检查脚本。随后仍需在游戏中确认运行结果，因为游戏中的所有权规则和访问检查方式与编辑器不同，avatar 脚本尤其容易受到影响。具体差异见[权限](permissions.md)。

## 游戏内运行时调试 [#runtime-debugging-in-the-game]

内容进入游戏后，WASM 宿主和脚本报告的消息都会写入 Unity 的游戏日志。日志的通用说明见[游戏日志](/logs/)，本节聚焦于如何利用其中的 WASM 脚本记录排查问题。

### 日志位置 [#where-the-log-is]

当前游戏版本将 `Player.log` 写入 Unity 的持久化数据路径，即 `AppData\LocalLow` 下的 `ChilloutVR\ChilloutVR` 文件夹。ChilloutVR 的错误消息将该路径写作 `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`。

| 系统 | 文件夹 |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux（使用 Proton） | 游戏所在 Steam 库下的 `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` |

每次启动游戏时，Unity 都会创建新的 `Player.log`，并将上一次运行的日志重命名为 `Player-prev.log`，因此应在重启前保存日志。如果已经重启过一次，发生问题时的日志还在 `Player-prev.log` 中，再启动一次游戏就会覆盖这份日志。

### 日志文件夹入口 [#opening-the-logs-folder]

在游戏主菜单中打开 Settings，选择 Support 分类，再按「Open Logs Folder」。在 Windows 上，系统会打开文件资源管理器并选中 `Player.log`。通过 Proton 运行时，按钮会启动 Wine 自带的文件资源管理器，可能无法打开桌面环境的文件管理器，因此直接打开上表所示的文件夹更方便。

### 日志格式 [#what-the-log-looks-like]

游戏自身记录的日志行带有时间戳和输出消息的方法名（示例为 `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.`）。Unity 的 `Debug` 类输出的日志行没有时间戳，通常会附带几行堆栈跟踪。

所有内容类型均可调用已绑定的 `Debug.Log`、`Debug.LogWarning` 和 `Debug.LogError`，这三个方法会将脚本消息原样传给 Unity 的 `Debug.Log`、`LogWarning` 和 `LogError`。日志行不会注明消息来自哪个脚本，因此应在每条消息开头加上便于检索的标签，例如 `[Door]`。除了标记代码执行到了哪里，还可记录脚本依赖的值，例如所有者上下文、玩家 ID 和 `WorldPermissions.CurrentPermissions` 的返回值。

绑定抛出异常时，宿主会记录 `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` 及完整的异常信息，再将异常传回脚本，供脚本捕获和处理。通过导入项的名称（例如 `FileStorage_fn_FileExists_1`）可确定哪个 API 调用失败。如果脚本未捕获该异常，随后通常会再输出一次同样的消息，并在开头加上十六进制地址。

### 日志检索参考 [#log-lines-to-search-for]

| 检索内容 | 含义 | 处理方法 |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | 游戏正在初始化世界的 WASM 模块。 | 如果世界包含脚本却没有这条日志，说明缺少 `WasmVMAnchor`，应重新构建世界。 |
| `Registering wasm for` | 游戏正在初始化附带模块的道具或 avatar。 | 若未出现这条日志，说明上传的道具或 avatar 没有附带模块。 |
| `No WasmModuleAsset found on` | 内容带有 `WasmVMAnchor`，却没有模块，因此其中的脚本都无法运行。 | 使用当前版本的 CCK 重新构建，并按上文所述修复它报告的所有错误。 |
| `World processing was done late, WASM will not be available for this world.` | 宿主跳过了整个世界的 WASM 初始化。 | 重新加入世界即可重试。此问题并非脚本引起。 |
| `requires Self scope, the target object is ExternalContent` | 脚本试图写入其所在内容根对象之外的对象，因而触发 `WasmAccessDeniedException`。 | 将修改范围限定在脚本所在内容的根对象之下，详见[权限](permissions.md)。 |
| `requires Self owner context, this script runs as Other` | 只有内容所有者的客户端才能执行该调用，例如道具生成者的客户端。 | 先通过 `WasmUtils.GetOwnerContext()` 检查所有者上下文，或向所有者发送网络消息。 |
| `this script runs as None` | avatar 脚本触发了访问检查。在当前游戏版本中，avatar 脚本无法通过任何此类检查。 | 在 avatar 脚本中只调用无需访问检查的 API，或将相关逻辑移到道具或世界脚本中。 |
| `File Storage API is currently not permitted.` | 世界脚本在玩家授权前调用了 `FileStorage`。 | 通过 `WorldPermissions.Request` 请求权限，并等待 `OnWorldPermissionsChanged`，详见[世界权限](world-permissions.md)。 |
| `only https protocol is allowed in http api` | 世界的权限请求中包含不使用 HTTPS 的地址。 | 将请求中的地址限于 `https://` 地址。 |
| `WasmVM threw a trap exception:` | 创建或加载脚本行为实例时触发了 WASM 陷阱，虚拟机随即被标记为已崩溃，不再接收事件。 | 查看消息中的具体原因。尽量缩短 `Awake`、`Start` 和字段初始化器的执行时间，并在其中捕获异常。 |
| `TrapException` | 处理事件时触发了 WASM 陷阱，原因可能是调用超出[计算预算](limits.md#compute-budget)，也可能是模块遇到了未处理的异常或无效的内存访问。虚拟机仍会继续运行，因此同一错误可能反复出现。 | 将耗时操作分散到多帧执行，并捕获预期会出现的异常。 |
| `WasmInvalidHandleException`，且消息包含 `is stale` | 脚本使用的对象已被销毁。 | 使用保存的引用前，先调用 `obj.IsDestroyed()` 确认对象是否已销毁。 |
| `InvalidOperationException`，且消息包含 `capped at 1000`、`must be a finite number`、`Uninitialized texture creation is not allowed`、`Texture dimensions are out of range` 或 `Global shader properties must use an id` | 调用传入的实参未通过保护机制的检查。 | 调整实参，使其符合[保护机制](limits.md#guards)的限制。 |
| `NotImplementedException` | 此构建版本提供了绑定，但尚未实现对应功能。 | 改用其他实现方式，参见 [CVR 宿主函数](api/cvr-bindings.md)。 |
| `Purposely crashing the WasmVM.` | 脚本执行了 `WasmUtils.CrashVM()`。 | 若脚本有意调用该方法，这条消息符合预期。 |
| `No WasmBehaviour Exists With Id:` | 内容请求运行的脚本行为不在模块中，通常是因为模块早于当前场景版本。 | 重新构建，使生成的模块与内容一致。 |
| `Destroying the wrapper.` | 带有脚本的对象实例化失败，宿主已将其移除。 | 查阅紧接在此消息之后的异常。 |
| `Failed to stub unresolved import` | 模块导入的函数未能解析，宿主也无法为其补上存根。 | 使用当前版本的 CCK 重新构建。 |
| `Failed to load cached Wasm module` 或 `Failed to cache Wasm module for asset` | 只有模块缓存操作失败，游戏会改从资源包编译模块。 | 若仅出现此消息，运行不受影响。 |
| `[Outbound] Dropped` | 游戏发送一批网络消息时抛出了异常，导致这批消息丢失。 | 减少发送量，具体说明见[网络通信](networking.md)。 |

有些故障不会写入日志。道具或 avatar 脚本调用仅限世界的 API 时，调用不起作用。网络消息超过 8113 字节，或入队后会使队列超出 256 KB 的容量上限时，会直接被丢弃。若 UnityEvent 的目标方法缺少 `[ExternallyVisible]`，事件也不会调用该方法。遇到这些情况，只能借助验证器和脚本中自行添加标签的 `Debug.Log` 消息排查。

## AI 助手操作指引 [#for-ai-assistants]

AI 助手每次协助编写 ChilloutVR 脚本时，都应按以下步骤检查。

1. 通过询问或结合上下文，确认脚本用于世界、道具还是 avatar，因为可用的 API 取决于内容类型。
2. 仅使用文档列出的接口，并在[绑定列表](api/bindings-surface.mdx)的绑定浏览器、[CVR 宿主函数](api/cvr-bindings.md)或验证器中核对用到的每个 CVR 和 Unity 成员。避免自行假定某个 API、重载或辅助方法存在。
3. 能访问 cvr.wiki 时，调用 `https://cvr.wiki/api/mcp` 上 MCP 服务器的 `validate_script` 工具验证脚本，或发送 `POST https://cvr.wiki/api/validate` 请求，通过 `User-Agent` 标明客户端名称，并将 `target` 设为对应的内容类型。通过 `files` 一并提交彼此引用的脚本。修复所有严重级别为错误的诊断所指出的问题，并重新验证，直到 `success` 为 true。如果 `compiler` 为 `unavailable`，应明确告知对方本次未能检查 C# 编译。
4. 无法访问 cvr.wiki 时，避免反复重试。许多 AI 沙箱只允许访问名单内的站点，请求可能尚未发出就已失败。将脚本交给对方，请对方粘贴到[脚本验证器](validator.mdx)中，并发回验证器列出的错误。使用 claude.ai 时，对方也可在设置中将 `cvr.wiki` 加入允许访问的域名列表，或将 `https://cvr.wiki/api/mcp` 添加为自定义连接器。
5. 同时查看警告。`CVR0101`、`CVR0102` 和 `CVR0103` 表示脚本虽然能通过编译，但在某些内容类型中可能不起作用或抛出异常。`CVR0018` 和 `CVR0021` 会指出哪些方法缺少 `[ExternallyVisible]`。
6. 根据 `summary` 向对方说明脚本适用的内容类型，以及需要在 Inspector 中完成的配置，例如绑定 UnityEvent、填写 `includedScripts` 或设置世界权限。

如果对方反馈脚本能通过编译，却无法在游戏中正常运行，应先索取日志，再判断原因。

1. 询问脚本所在的内容类型（世界、道具或 avatar），确认对方是否是内容所有者（是否由对方生成道具或上传世界），并了解预期结果和实际现象。
2. 使用以下消息向对方说明日志的收集步骤。
3. 在日志中查找[上表](#log-lines-to-search-for)所列的消息、`Debug.Log` 消息中添加的标签，以及所编写脚本的类名和方法名。
4. 若日志未提供线索，先在出问题的代码前后添加带标签的 `Debug.Log` 调用，重新验证脚本，再请对方提供新的日志。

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

验证器无法检查场景、Inspector 中的事件绑定或其他玩家的情况，因此通过编译只能证明编译成功，不能据此断定脚本能在游戏中正常运行。只推荐已在绑定浏览器或验证器中查到的 API，回复时仅引用与问题相关的日志行。

## 相关页面 [#related]

[脚本验证器](validator.mdx)提供脚本编辑器和 API 参考，[故障排查](troubleshooting.md)按症状归纳常见问题，[构建流程](build-pipeline.md)说明模块的构建过程。要了解游戏日志涉及的运行时规则，可查阅[限制](limits.md)、[权限](permissions.md)、[运行时生命周期](runtime-lifecycle.md)和[网络通信](networking.md)。供 AI 工具使用的脚本编写说明见[AI 辅助编写脚本](ai-assisted-authoring.md)。
