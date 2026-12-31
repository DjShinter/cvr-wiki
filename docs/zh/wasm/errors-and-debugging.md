---
title: 编译错误排查与运行时调试
description: 结合验证器的诊断 ID、Unity 的构建错误和游戏日志，定位 ChilloutVR WASM 脚本在各阶段的问题。
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a4d470851bbd"
---

WASM 脚本可能在三个阶段出错。cvr.wiki 验证器报告 C# 编译诊断（`CS` 和 `WASM`）以及 ChilloutVR 诊断（`CVR`），Unity 的 Console 显示 CCK 构建模块时发生的错误，游戏的 `Player.log` 则记录运行时的情况。排查时先修复验证器报告的所有错误，再到 Unity 的 Console 查看构建失败的原因。如果脚本能通过编译却无法正常运行，应在重启游戏前保存 `Player.log`。

## 错误排查阶段 [#where-errors-come-from]

脚本从编写到在游戏中运行要经过三个检查阶段，各阶段的诊断信息有不同的查看位置。

| 阶段 | 查看位置 | ID 或标记 | 排查范围 |
| --- | --- | --- | --- |
| 1. 脚本验证 | [脚本验证器](validator.mdx)、`POST https://cvr.wiki/api/validate` 或 MCP 工具 `validate_script` | `CS####`、`WASM####`（来源为 `roslyn`）和 `CVR####`（来源为 `cvr`） | 使用 0.0.86 版 CCK WASM 模块及其源代码生成器实际编译脚本，检查 C# 编译错误。同时按 ChilloutVR 的规则检查未绑定的 API、道具或 avatar 中仅限世界的调用、会被移除的组件，以及缺少的 `partial` 或 `[ExternallyVisible]`。 |
| 2. Unity 中的 CCK 构建 | Unity 的 Console，随后弹出「Script Compilation Failed」对话框 | `error CS`、`error NETSDK`、`error WASM`、`WasmCompilationException` | 检查本次构建收集的所有脚本是否存在同类编译错误，以及工具链下载和安装时遇到的问题。 |
| 3. 游戏运行时 | 游戏数据文件夹中的 `Player.log` | `WasmAccessDeniedException`、`TrapException`、`No WasmModuleAsset found` 等 | 游戏拒绝的调用、计算预算超限、保护机制拦截、模块缺失、世界权限、网络故障及脚本自身的 `Debug.Log` 输出。 |

按上述顺序排查。验证器和 CCK 使用相同的编译方式，因此验证器报告的 `CS` 或 `WASM` 错误也会导致 CCK 构建失败（除非验证时遗漏了其他脚本所依赖的脚本，参见下文的 `CS0246`）。`CVR` 检查比构建更严格。例如，按道具类型验证仅限世界的调用时，即使该调用可以通过构建，运行时也不会产生效果。使用 `System.IO.Path` 同样能通过构建，却会触发 `CVR0003`。构建成功的脚本在运行时仍可能不起作用。前两个阶段都没有问题后，便只能通过游戏日志排查。

## ChilloutVR 诊断（CVR ID） [#chilloutvr-checks-cvr-ids]

验证器以 `source: "cvr"` 标记这组诊断，每个 ID 的含义固定。自动模式采用表中首位的严重级别。选定内容类型（`world`、`prop` 或 `avatar`）后，与内容类型相关的检查（`CVR0101` 至 `CVR0104`）会提升到所列的第二个级别。

| ID | 严重级别 | 含义 | 修复方法 |
| --- | --- | --- | --- |
| `CVR0001` | 错误 | `{`、`(`、`[` 未正确配对，或字符串、插值字符串、字符字面量或块注释缺少结束符。 | 在消息指出的位置补齐括号或字面量的结束符，后面的错误往往也会随之消失。 |
| `CVR0002` | 错误 | `using` 引用了沙箱中不存在的命名空间，例如 `System.IO`、`System.Net` 或 `System.Runtime.InteropServices`。 | 删除该 `using` 及依赖它的代码。替代方案见[未开放的 API](api/not-exposed.md)。 |
| `CVR0003` | 错误 | 使用了沙箱中不存在的类型，如 `UnityEngine.Application` 或 `System.IO.File`。 | 改用已绑定的替代类型，例如在世界中用 `FileStorage` 代替 `File`。 |
| `CVR0004` | 错误 | 使用了 `[DllImport]`，模块无法加载原生库。 | 移除该特性。模块不支持原生互操作。 |
| `CVR0005` | 警告 | 使用了反射，例如 `Activator.CreateInstance`、`Type.GetType`、`.GetMethod(`、`Reflection.Emit` 或 `dynamic`。构建默认设置 `IlcDisableReflection`。 | 改用 `switch` 或委托表，也可在 `CCKWasmProjectDescriptor` 中启用 `enableReflection`，但模块体积会增大。 |
| `CVR0006` | 错误 | 类继承了 `MonoBehaviour`。 | 改为继承 `WasmScripting.WasmBehaviour`。 |
| `CVR0007` | 警告 | 文件中没有任何类继承 `WasmBehaviour`，因此构建时扫描不到可运行的脚本。 | 如果文件仅用于提供辅助代码，可忽略此警告。否则应让脚本类继承 `WasmBehaviour`。 |
| `CVR0008` | 警告 | `WasmBehaviour` 类或带有 `[WasmSerialized]` 特性的类型缺少 `partial` 修饰符。 | 用 `public partial class` 声明类。如果是 `WasmBehaviour` 类，编译也会报 `CS0260` 错误。 |
| `CVR0009` | 警告 | 使用了 WASM 不会分发的 Unity 事件，比如 `OnGUI` 或 `OnApplicationQuit`。此类事件在 `WasmBehaviour` 中只有空存根。 | 将代码移到能够分发的事件中，参见[事件](events.md)。 |
| `CVR0010` | 提示 | 列出脚本实现的 Unity 事件。 | 无需修复。核对列表中是否包含所有预期的事件，名称拼错的事件不会出现在这里。 |
| `CVR0011` | 提示 | 列出脚本实现的游戏事件。 | 处理方式同 `CVR0010`。 |
| `CVR0012` | 错误 | 调用了 CCK 存根中不存在的 CVR API 类型成员，并列出实际存在的方法和最接近的匹配项。 | 选用列表中的方法，避免自行假定存在辅助方法。 |
| `CVR0013` | 警告 | 脚本可使用某个 Unity 类型，但游戏未开放该类型的某个成员。诊断会给出最接近的匹配项。 | 修正拼写错误，或从[绑定列表](api/bindings-surface.mdx)中选用已绑定的成员。 |
| `CVR0014` | 警告 | 局部变量的类型未绑定，且在 CCK 和当前脚本中均无声明。 | 补上缺少的 `using`，或将全部脚本一并提交以检查类型（参见下文的 `CS0246`）。 |
| `CVR0015` | 警告 | 字段的类型存在相同的问题。 | 处理方式同 `CVR0014`。 |
| `CVR0016` | 提示 | 私有字段没有 `[SerializeField]` 或 `[WasmSerialized]`，因此无法接收在编辑器中设置的值。进入游戏时，该字段使用初始化器赋值。 | 如需在 Inspector 中设置该字段，添加 `[SerializeField]`。仅用于保存运行时状态的字段无需处理。参见[序列化](serialization.md)。 |
| `CVR0017` | 警告 | 脚本引用了 `UnityEngine.UI.Button`。CCK WASM 模块没有 `Button` 类型，因此声明 `Button` 字段或变量也会导致 CCK 构建报 `CS0246` 错误。 | 在 Inspector 中将按钮的 On Click 绑定到带有 `[ExternallyVisible]` 的方法。如需通过脚本修改 `interactable`，将字段类型声明为 `Selectable`，再将按钮拖到该字段上。 |
| `CVR0018` | 提示 | 脚本声明了公开的非静态 `void` 方法，其参数最多一个，且不属于事件方法。如果 UnityEvent 调用该方法，就需要添加 `[ExternallyVisible]`。 | 给按钮、开关或 `CVRInteractable` 调用的每个方法添加 `[ExternallyVisible]`。 |
| `CVR0019` | 警告 | 在非公开方法上使用了 `[ExternallyVisible]`。 | 将方法声明为 `public`。 |
| `CVR0020` | 警告 | 带有 `[ExternallyVisible]` 的方法有多个参数，而持久化调用只能传入零个或一个实参。 | 改为接收一个 `int`、`float`、`string`、`bool` 或 `Object` 类型的参数。 |
| `CVR0021` | 警告 | `TriggerScriptEvent("Name")` 或 `SendCustomEvent("Name")` 指定的方法缺少 `[ExternallyVisible]`，导致按名称分发事件时无法找到该方法。 | 添加 `[ExternallyVisible]`。 |
| `CVR0101` | 警告、错误 | 道具或 avatar 中使用了仅限世界的 API。模块可以加载，但调用无效果，只返回默认值。 | 将调用放入 `#if CVR_SCRIPTING_CONTEXT_WORLD` 条件编译块，或将代码移到世界脚本中。 |
| `CVR0102` | 警告、错误 | 该类型的组件会被从这类内容中移除，因此 `GetComponent` 始终找不到它。 | 改用该内容类型白名单中的组件。 |
| `CVR0103` | 提示、错误 | 此 API 会在该内容类型中抛出异常。当前游戏版本中，avatar 脚本调用带有访问检查的任何成员都会发生这种情况。 | 避免在该内容类型中调用此 API，参见[权限](permissions.md)。 |
| `CVR0104` | 提示、警告 | API 在该内容类型中部分可用。组件可能只保留在本地玩家的 avatar 上，也可能只有成员的部分重载可用于道具和 avatar（道具中只有接收八个实参的 `new Texture2D(...)` 构造函数可用）。 | 使用消息中指定的重载，或按其他玩家客户端上的副本不含该组件的情况编写脚本。 |

只要任一来源报告了严重级别为错误的诊断，响应中的 `success` 就为 false。CVR 检查每次读取一个文件。因此，如果引用的类型声明在其他脚本中，验证器就会报告 `CVR0014` 或 `CVR0015`，除非通过 `files` 一并提交所有文件。

## C# 编译错误 [#c-compiler-errors]

`roslyn` 诊断来自使用 CCK WASM 模块编译脚本时产生的消息，与 Unity 中 CCK 构建期间打印的错误一致。下表列出创作者最常遇到的错误、验证器的实际消息及其在 ChilloutVR 中的成因。

| ID | 消息（节选） | 在 ChilloutVR 中的原因 | 修复方法 |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCK 源代码生成器为每个 `WasmBehaviour` 生成另一份 `partial` 类声明，用于序列化和事件分发。 | 使用 `public partial class Hello : WasmBehaviour`。 |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | 成员名拼写有误，或 CCK WASM 模块未提供该成员。同时会出现 `CVR0013` 并给出建议。 | 使用建议的成员，或查阅[绑定列表](api/bindings-surface.mdx)。 |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | CVR API 类型没有该静态成员。同时出现的 `CVR0012` 会列出实际存在的方法。 | 从列表中选择方法。 |
| `CS0246` | The type or namespace name 'DoorController' could not be found | 缺少 `using`，或声明该类型的其他脚本没有参与本次编译。 | 添加缺少的 `using`。使用验证器时，通过 `files` 提交所有脚本。在 Unity 中，确认场景层级中的 `WasmBehaviour` 使用了另一个脚本，或者将该脚本列在 `includedScripts` 中，具体字段位于 `CCKWasmProjectDescriptor` 上。不是脚本行为的辅助类必须列在该字段中。 |
| `CS0103` | The name 'Application' does not exist in the current context | 使用了未声明的变量，或适配层没有提供的 Unity 类型。Unity 编辑器自身的编译可以接受这类类型，WASM 编译则无法通过。沙箱中不可用的类型还会触发 `CVR0003`。 | 声明变量，或改用已绑定的类型。 |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | 类型不匹配，往往是因为误判了 CVR 方法的返回类型。 | 查阅 [CVR API](api/cvr-bindings.md) 中的方法签名，并显式转换类型。 |
| `CS0115` | 'Hello.Update()': no suitable method found to override | `WasmBehaviour` 按名称查找 Unity 事件，无需重写基类方法。 | 移除 `override`，写成 `void Update()`。 |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | 类继承了 `MonoBehaviour`，而适配层中的该类型没有无参构造函数，因此也会出现 `CVR0006`。带有 `[WasmSerialized]` 的类型如果只有有参构造函数，同样会出现此错误，因为生成的代码会调用 `new T()`。 | 改为继承 `WasmBehaviour`，或为待序列化的类型添加公开的无参构造函数。 |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | 带有 `[WasmSerialized]` 的类型的无参构造函数为私有，同时会出现 `WASM0001`。 | 将构造函数改为公开。 |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | `WasmBehaviour` 或带有 `[WasmSerialized]` 的类型没有可访问的无参构造函数时，CCK 源代码生成器会报告此错误。游戏使用 `new T()` 创建脚本行为实例。 | 删除构造函数或将其改为公开。将初始化代码移到 `Awake` 或 `Start` 中。 |

`CS0169`（字段从未使用）等警告不会中止构建。0.0.86 版 CCK WASM 模块定义的源代码生成器诊断 ID 只有 `WASM0001`。

## Unity 构建错误 [#build-errors-in-unity]

构建或上传内容时，CCK 会收集脚本，按需安装工具链，再运行 `dotnet publish`。[构建流程](build-pipeline.md)介绍各个步骤及生成的项目，本节说明发生构建错误时可见的提示。

进度条会标出当前步骤。「Installing .NET SDK」「Installing WASI SDK」和「Installing CCK Wasm Module」表示正在将相应工具下载到本地应用数据文件夹下的 `ChilloutVR/CVRBuildTools/`，这些工具各需下载一次。「Compiling Wasm」和「Compiling Scripts」表示正在编译，出现「Importing Compiled Wasm Module」时，编译已结束。

CCK 逐行读取编译器的标准输出和标准错误。含有 `: warning ` 的行会记为警告，含有 `: error ` 的行无论诊断 ID 是什么都会记为错误，因此 `error CS`、`error NETSDK` 和源代码生成器报告的 `error WASM0001` 都属于错误。只要发现错误行，或 `dotnet publish` 的退出码不为 0，构建就会失败。此时 CCK 抛出 `WasmCompilationException`，附带退出码和除警告外的所有输出行，随后弹出标题为「Script Compilation Failed」的对话框，内容为「Check logs for more info.」。具体原因需要查看红色日志行和异常消息。

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

按诊断 ID 在上表中查找，也可以将脚本粘贴到验证器中，查看相同的错误及所在的行号和列号。

既非警告也非错误的输出行默认不会出现在 Console 中，可在 CCK 控制面板的 Settings 选项卡中启用「Verbose Wasm Build」来查看。构建失败时，这些输出行也会包含在异常消息中。如果编译成功后仍找不到 `Assets/WasmModule.wasm`，或无法导入该文件，构建会中止，并抛出注明该文件名的 `FileNotFoundException`。

早于 4.0.3-Preview.2-WASM 的 CCK 仅将包含 `error CS` 和 `error NETSDK` 的行记为错误，并忽略退出码。当时即使发生 `WASM0001` 错误，构建仍会继续，并沿用已有的 `Assets/WasmModule.wasm`。因此，旧版 CCK 构建的内容可能附带过时的模块，也可能没有模块。如果脚本的改动在游戏中没有生效，或游戏记录了 `No WasmModuleAsset found`，应使用当前版本的 CCK 重新构建。

下载失败时会出现 `Failed to install .NET SDK 10.0.100-preview.5.25277.114`、`Failed to install WASI SDK 25.0` 或 `Failed to install latest CCK Wasm Module`，接着记录异常（通常是下载时的网络错误），并弹出同一个对话框。确认编辑器可以访问 `dot.net`、`github.com` 和 `files.chilloutvr.net`，然后再次构建。CCK 会检查 .NET 安装脚本以及用于解包 WASI SDK 的 `tar` 命令的退出码。任一命令失败时都会抛出异常，并附上命令、退出码及输出。如果安装失败后留下了损坏的文件夹，删除 `CVRBuildTools` 下的 `local-dotnet` 文件夹后重新构建。如果损坏的是 `wasi-sdk` 或 `CCKWasmModule`，也按同样的方式处理。CCK 仅在 Windows 和 Linux 版 Unity 编辑器中安装工具链。如果首次构建时进度一直停滞，或遇到 `NETSDK1005`，参见[故障排查中的构建阶段](troubleshooting.md#build-time)。

构建期间，每个目标为脚本的 UnityEvent 持久化调用也会对应一条 `[RewireUnityEvents]` 日志，例如 `Door.Open() -> TriggerScriptEvent`。如果按钮没有响应，可在这些日志中查找目标方法。以 `-> no-op (disabled)` 结尾的日志行或 `Unhandled argument mode` 警告会说明原因。重新绑定的具体过程见 [Unity 事件重新绑定](unity-events-rewiring.md)。

在 CCK 测试模式下，模块在编辑器内运行，`Debug.Log` 的输出会出现在 Unity 的 Console 中。这种方式适合快速检查，随后仍需在游戏中确认结果，因为游戏中的所有权和访问检查规则与编辑器不同，avatar 脚本尤其如此（参见[权限](permissions.md)）。此外，编辑器中的文件存储使用的代码比游戏中的版本更新（参见[文件存储](file-storage.md#differences-in-the-current-game-build)）。

## 游戏内运行时调试 [#runtime-debugging-in-the-game]

内容进入游戏后，游戏和脚本报告的消息都会写入 Unity 的游戏日志。[游戏日志](/logs/)介绍日志的通用信息，本节专门说明 WASM 脚本留下的记录。

### 日志位置 [#where-the-log-is]

当前游戏版本会将 `Player.log` 写入 Unity 的持久化数据路径，即 `AppData\LocalLow` 下的 `ChilloutVR\ChilloutVR` 文件夹。游戏自身的错误消息将该文件称为 `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`。

| 系统 | 文件夹 |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux（使用 Proton） | 游戏所在 Steam 库中的 `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` |

Unity 每次启动游戏时都会创建新的 `Player.log`，并将上一次运行的日志重命名为 `Player-prev.log`，因此应在重启前保存日志。如果已经重启过一次，发生问题时的会话日志仍在 `Player-prev.log` 中，再次重启后就会丢失。

### 日志文件夹入口 [#opening-the-logs-folder]

主菜单提供了打开日志文件夹的按钮。打开 Settings，选择 Support 分类，再按下「Open Logs Folder」。Windows 会打开文件资源管理器并选中 `Player.log`。通过 Proton 运行时，该按钮会启动 Wine 自带的文件资源管理器，可能无法打开桌面环境的文件管理器，因此直接打开上表中的文件夹更方便。

### 日志格式 [#what-the-log-looks-like]

游戏自身的日志带有时间戳和报告消息的方法名，例如 `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.`。Unity 的 `Debug` 类输出的日志没有时间戳，通常会接着显示几行堆栈跟踪。

`Debug.Log`、`Debug.LogWarning` 和 `Debug.LogError` 在所有内容类型中均有绑定，分别将脚本中的消息原样传给 Unity 的 `Debug.Log`、`LogWarning` 和 `LogError`。日志行不会注明消息来自哪个脚本，因此应在每条消息开头加上可检索的标签，如 `[Door]`。除了标记执行位置，还应记录代码所依赖的值，例如所有者上下文、玩家 ID 和 `WorldPermissions.CurrentPermissions` 的返回值。

游戏拒绝调用或调用失败时，会记录包含 `threw ... dispatching to the wasm module to handle.` 的日志行，并将异常传给脚本。[脚本中的异常](#exceptions-in-your-script)介绍这些异常的表现及捕获方式。

### 脚本中的异常 [#exceptions-in-your-script]

游戏拒绝 Unity 或 CVR 调用，或执行调用失败时，日志会先记录调用名称和异常类型，再记录异常本身。日志中的名称是游戏内部使用的调用名称，例如 `FileStorage_fn_FileExists_1` 对应 `FileStorage.FileExists`，而 `Transform_set_position_1` 对应 `transform.position` 的写入方法。

```text
FileStorage_fn_FileExists_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
WasmScripting.WasmAccessDeniedException: File Storage API is currently not permitted.
You must request permissions from the user and the user must accept.
```

随后，调用会在脚本中抛出异常。`catch` 实际捕获的异常取决于 CCK 构建模块时使用的模式。

| 构建模式 | `catch` 捕获的异常 |
| --- | --- |
| Release：未启用 Enable Debugging 时的 Build & Test 和上传构建 | 游戏抛出的任何异常都会变为包含游戏消息的 `WasmScripting.WasmRemoteException`，与日志中显示的类型无关。脚本自身代码抛出的异常保留原有类型。 |
| Debug：Unity 中的 CCK 测试模式，或在 `CCKWasmProjectDescriptor` 上启用 Enable Debugging | 脚本代码内部抛出的每个异常都会经过包装，实际异常位于 `InnerException` 中。外层异常的 `Message` 没有可用信息，针对具体类型的 `catch` 始终无法匹配。 |

因此，捕获 `Exception` 并读取 `e.GetBaseException()`，即可在两种构建模式下获取实际异常。

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeMove : WasmBehaviour
{
    public Transform target;

    public void MoveTarget(Vector3 position)
    {
        try
        {
            target.position = position;
        }
        catch (Exception e)
        {
            // GetBaseException() is the real exception in Debug and Release builds.
            // For a call the game refused, its message is the game's own text.
            Debug.LogWarning("[SafeMove] " + e.GetBaseException().Message);
        }
    }
}
```

避免在 `catch` 中指定 `WasmRemoteException` 或 `WasmAccessDeniedException`。Unity 也会使用 CCK 自身提供的 API 编译脚本，其中没有 `WasmRemoteException`，因此 Unity 编译会失败。WASM 构建时，`WasmAccessDeniedException` 不在 `WasmScripting` 命名空间内，因此 CCK 构建会报 `CS0246` 错误。

Debug 构建也有助于排查未捕获的异常。错误日志会注明原始异常，并列出异常传播所经过的代码语句及各自的文件和行号。排查问题时启用 Enable Debugging，上传前再关闭该选项，因为 Debug 构建未经过优化，并且在每条语句执行时都有额外的开销。

如果脚本代码没有捕获异常，脚本运行时会在事件结束时捕获异常并记为错误，内容仍会继续运行。对于逐帧事件，影响可能不止一个脚本行为的调用。每个已启用的脚本行为都会在同一轮调用中按不可控制的顺序依次收到 `Update`（`LateUpdate`、`FixedUpdate` 及阶段后事件也是如此，参见[执行顺序](events.md#execution-order)）。因此，其中一个脚本行为抛出异常就会结束本轮调用，尚未收到事件的脚本行为会错过这一帧。应在调用游戏 API 的逐帧代码中捕获异常。有两种情况例外：运行时不会代为捕获 `OnWorldPermissionsChanged` 中的异常，因此事件会在抛出异常的脚本处中断，日志中会出现 `TrapException` 而非脚本自身的异常（参见[世界权限](world-permissions.md#when-your-script-learns-the-answer)）。如果异常发生在 `OnAfterDeserialize`、构造函数或字段初始化器中，则整个模块都会停止运行（参见[脚本的运行方式](architecture.md#when-your-script-throws)）。

### 日志检索参考 [#log-lines-to-search-for]

| 检索内容 | 含义 | 处理方法 |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | 每个世界加载时都会记录此消息，此时脚本尚未启动。 | 如果出现的是 `World processing was done late`，参见对应行。 |
| `Registering wasm for` | 正在初始化带有脚本的道具或 avatar。 | 若没有此消息，说明上传的道具或 avatar 未附带脚本。 |
| `No WasmModuleAsset found on` | 构建的内容带有脚本，但没有编译后的模块，因此其中的脚本都不会运行。 | 使用当前版本的 CCK 重新构建，并修复其报告的所有错误（见上文）。 |
| `World processing was done late, WASM will not be available for this world.` | 游戏跳过了整个世界的脚本初始化。 | 此问题并非由脚本引起，重新加入世界即可。 |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException`：脚本试图写入其所在世界、道具或 avatar 之外的对象。 | 仅修改脚本所在内容中的对象，参见[权限](permissions.md)。 |
| `requires Self owner context, this script runs as Other` | 调用只能在所有者的客户端生效，例如道具生成者的客户端。 | 先用 `WasmUtils.GetOwnerContext()` 检查所有者上下文，或向所有者发送网络消息。 |
| `this script runs as None` | avatar 脚本触发了访问检查。当前游戏版本中，这些检查均无法通过。 | avatar 脚本中仅使用无需访问检查的调用，或将相关逻辑移至道具或世界脚本中。 |
| `File Storage API is currently not permitted.` | 世界在玩家授权前调用了 `FileStorage`。 | 通过 `WorldPermissions.Request` 请求权限，并等待 `OnWorldPermissionsChanged`。参见[世界权限](world-permissions.md)。 |
| `only https protocol is allowed in http api` | 世界权限请求列出了非 HTTPS 地址。 | 仅使用 `https://` 地址。 |
| `WasmVM threw a trap exception:` | 创建内容中的脚本行为并恢复其字段值时，有调用被中断。该内容的脚本被标记为已崩溃，不再接收事件。 | 查看具体消息。尽量缩短构造函数和字段初始化器的执行时间。 |
| `TrapException` | 调用被中断，原因可能是超出[计算预算](limits.md#compute-budget)、脚本发生致命错误，或 `OnWorldPermissionsChanged` 中有异常未被捕获。如果代码执行到一半因超出预算而中断，就无法恢复。此后每次调用该内容的脚本都会再次记录此异常，直到重新加载内容。 | 将耗时操作分散到多帧执行，并捕获 `OnWorldPermissionsChanged` 中的异常。 |
| `threw NullReferenceException` | 脚本调用了已销毁对象的成员。 | 使用保存的引用前，先通过 `obj == null`（或 `obj.IsDestroyed()`）检查对象是否已销毁。 |
| `InvalidOperationException`，且消息包含 `capped at 1000`、`must be a finite number`、`Uninitialized texture creation is not allowed`、`Texture dimensions are out of range` 或 `Global shader properties must use an id` | 保护机制拒绝了传入的实参。 | 调整实参，使其符合[保护机制](limits.md#guards)的限制。 |
| `NotImplementedException` | 当前构建版本提供了该调用，但尚未实现，例如 `World.Name` 或 `Player.SetOriginPosition`。 | 采用其他方式，参见 [CVR API](api/cvr-bindings.md)。 |
| `Purposely crashing the WasmVM.` | 脚本调用了 `CVRUtils.CrashVM()`，导致该内容的脚本停止运行。 | 如果是有意调用，则符合预期。 |
| `No WasmBehaviour Exists With Id:` | 内容请求运行的脚本行为不在模块中，通常是因为模块早于当前场景版本。 | 重新构建，使模块与内容保持一致。 |
| `Destroying the wrapper.` | 带有脚本的对象实例化失败，游戏已将其移除。 | 查看紧随其后的异常。 |
| `Failed to stub unresolved import` | 游戏未能准备好模块所使用的某个调用。 | 使用当前版本的 CCK 重新构建。 |
| `Failed to load cached Wasm module` 或 `Failed to cache Wasm module for asset` | 只有模块缓存操作失败，游戏会改从资源包编译模块。 | 单独出现此消息时不影响运行。 |
| `[Outbound] Dropped` | 批量发送网络消息时抛出了异常，这批消息随之丢失。 | 减少发送量，参见[网络通信](networking.md)。 |

有些故障不会留下日志。道具或 avatar 中仅限世界的调用不会产生效果，超过 8113 字节的网络消息或会使队列超出 256 KB 上限的消息会被直接丢弃，缺少 `[ExternallyVisible]` 的 UnityEvent 目标方法始终不会被调用，玩家忽略权限提示也不会有任何报告。此类问题只能借助验证器和脚本自行添加标签的 `Debug.Log` 消息排查。

## AI 助手操作指引 [#for-ai-assistants]

AI 助手每次为他人编写 ChilloutVR 脚本时，都应遵循以下步骤。

1. 询问或根据上下文确认脚本用于哪类内容：世界、道具还是 avatar。不同内容类型可用的 API 不同。
2. 仅使用文档中列出的接口编写脚本，在[绑定列表](api/bindings-surface.mdx)的绑定浏览器、[CVR API](api/cvr-bindings.md)或验证器中核对每个 CVR 和 Unity 成员。避免自行假定存在某个 API、重载或辅助方法。
3. 能访问 cvr.wiki 时，调用 `https://cvr.wiki/api/mcp` 上 MCP 服务器的 `validate_script` 工具验证脚本，或发送 `POST https://cvr.wiki/api/validate` 请求，在 `User-Agent` 中注明客户端名称，并将 `target` 设为相应的内容类型。通过 `files` 一并提交相互引用的脚本。修复所有严重级别为错误的诊断所指的问题并重新验证，直到 `success` 为 true。如果 `compiler` 为 `unavailable`，说明无法检查 C# 编译结果。
4. 无法访问 cvr.wiki 时，停止反复重试。许多 AI 沙箱只允许访问固定名单中的网站，请求还未离开运行环境就会失败。将脚本交给对方，请对方粘贴到[脚本验证器](validator.mdx)，并发回列出的错误。如果使用 claude.ai，对方也可以在设置中将 `cvr.wiki` 加入允许访问的域名，或将 `https://cvr.wiki/api/mcp` 添加为自定义连接器。
5. 查看警告。`CVR0101`、`CVR0102` 和 `CVR0103` 表示脚本虽然能编译，但在某类内容中会不起作用或失败。`CVR0018` 和 `CVR0021` 会指出缺少 `[ExternallyVisible]` 的位置。
6. 根据 `summary` 向对方说明脚本适用的内容类型，以及需要在 Inspector 中完成的配置（UnityEvent 绑定、`includedScripts`、世界权限）。

如果对方反馈脚本能通过编译却无法在游戏中正常运行，应先索取日志再判断原因。

1. 询问脚本所在内容的类型（世界、道具或 avatar），确认对方是否为内容所有者（是否由对方生成道具或上传世界），以及预期结果和实际现象。
2. 使用下方的消息向对方提供日志收集步骤。
3. 在日志中查找[上表](#log-lines-to-search-for)中的消息、自行编写的 `Debug.Log` 消息标签，以及脚本的类名和方法名。
4. 如果日志没有提供线索，在出问题的代码前后添加带标签的 `Debug.Log`，重新验证脚本，并请对方提供新的日志。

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

验证器无法检查场景、Inspector 中的事件绑定或其他玩家的情况，因此仅凭编译通过无法判断脚本是否正常运行。只推荐在绑定浏览器或验证器中查到的 API，回复对方时仅引用与问题有关的日志行。

## 相关页面 [#related]

[脚本验证器](validator.mdx)提供编辑器和 API 参考，[故障排查](troubleshooting.md)按症状归纳常见问题，[构建流程](build-pipeline.md)介绍构建过程。游戏日志涉及的运行时规则见[限制](limits.md)、[权限](permissions.md)、[运行时生命周期](runtime-lifecycle.md)和[网络通信](networking.md)。供 AI 工具使用的脚本编写说明见 [AI 辅助脚本编写](ai-assisted-authoring.md)。
