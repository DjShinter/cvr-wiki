---
title: 故障排查
description: CVR WASM 脚本常见构建和运行时问题的识别与处理方法。
tags: [wasm, troubleshooting]
sourceHash: "46b629471d2f"
---

编写 CVR WASM 脚本时，可根据常见故障的表现定位原因，再按下文的方法处理。这里涵盖 Unity 和 CCK 发布阶段的构建问题、CVR 游戏内的运行时错误，以及权限、序列化、网络通信和存储方面的逻辑问题。

[编译错误排查与运行时调试](errors-and-debugging.md)列出了验证器的全部诊断 ID 和 ChilloutVR 中各类 C# 编译错误的成因，也说明了游戏日志的位置及应搜索的内容。

## 构建阶段 [#build-time]

### 为什么 CCK 首次构建时进度一直停在“Installing...”？ [#first-cck-build-hangs-at-installing]

首次构建时，进度条在“Installing .NET SDK”或“Installing WASI SDK”停留数分钟甚至更久也属正常，因为 CCK 要将 .NET SDK、WASI SDK 和 CCK WASM 模块下载到本地应用程序数据目录下的 `ChilloutVR/CVRBuildTools/`。等待首次下载完成，后续构建就会复用缓存。如果下载确实无法继续，删除尚未下载完整的 `local-dotnet/` 或 `wasi-sdk/` 文件夹后重试，`WasmBuildUtility.EnsureDotnetInstalled` 会重新下载所需文件。

### 为什么 WasmBehaviour 子类会出现 `error CS0103`？ [#error-cs0103-inside-a-wasmbehaviour-subclass]

即使已经导入类型，Unity 的 Console 仍可能显示 `The name 'Foo' does not exist in the current context`。WASM 发布阶段由 `Microsoft.NET.Sdk` 使用 CCK WASM 模块的适配程序集来编译，Unity 的完整 `UnityEngine` DLL 并不参与这一步，因此适配层未提供的类型（如 `UnityEngine.Application`）即使在编辑器内通过了编译，也会在 dotnet publish 阶段报错。移除对该类型的引用，或改用已绑定的 API。缺少哪些 API 可查阅[未开放的 API](api/not-exposed.md)。

### 为什么会报 `error NETSDK1005`，提示找不到匹配的目标框架？ [#error-netsdk1005-no-matching-frameworks]

如果 dotnet publish 报告目标框架不匹配，说明已安装的 dotnet 版本与 `WasmBuildUtility.DotnetVersion` 指定的版本不同（当前 CCK 指定的是 `10.0.100-preview.5.25277.114`）。删除 `local-dotnet` 文件夹（位于 `CVRBuildTools` 内），构建流程就会重新安装指定版本。

### 为什么会出现 `WasmCompilationException: Failed To Compile Wasm`？ [#wasmcompilationexception-failed-to-compile-wasm]

CCK 构建失败时，这条异常的正上方会有一行或多行 `error`，通常形如 `error CS*`。异常信息会给出 `dotnet publish` 的退出码，并列出除警告外的所有输出。这个异常表示脚本未能通过 WASM 编译，可在 Unity 的 Console 中向上查找具体报错并修正。常见原因包括调用未绑定的 API（见上文）、在 `IlcDisableReflection=true` 时无法解析需要反射的泛型方法，以及 `async void` 方法返回的 `Task` 超出了 `Update` 或事件处理程序的作用域。

### 为什么 ILC 会将反射相关警告当作错误？ [#ilc-complains-about-reflection]

如果 `IL2026`、`IL3050` 或 `IL3002` 等涉及“Using dynamic code”的警告被当作错误，说明代码依赖运行时反射，而默认的 csproj 通过 `<IlcDisableReflection>true</IlcDisableReflection>` 禁用了反射。Unity 绑定几乎用不到反射，因此应优先移除这类代码。也可以设置 `CCKWasmProjectDescriptor.enableReflection = true`，但模块体积会明显增大。

## 运行时错误与 CVR 日志 [#runtime-errors-visible-in-the-cvr-log]

每当绑定向脚本转发异常，宿主都会写入一条 `<import> threw <Type>, dispatching to the wasm module to handle.` 日志，因此可在 CVR 日志中查到引发异常的导入项名称，例如 `Transform_set_position_1`。

### 为什么会出现 `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`？ [#wasmaccessdeniedexception-x-requires-self-scope-the-target-object-is-externalcontent]

脚本尝试修改其他玩家的 avatar，或从道具脚本修改世界中的对象时，就会抛出此异常，因为写入目标不在脚本的内容根对象下。外部对象可以读取，写入则必须引用脚本所在内容根对象下的子对象。如果目标作用域为 `None`，说明目标是预制件资源的一部分，需改用场景中的实例。

### 为什么会出现 `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`？ [#wasmaccessdeniedexception-x-requires-self-owner-context-this-script-runs-as-other]

这类调用（例如 `Prop.Destroy`）只能在内容所有者的客户端执行。对道具而言，所有者就是生成该道具的玩家。调用前先检查 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`，也可以向所有者发送网络消息，由所有者的客户端执行调用。

### 为什么 avatar 脚本中的所有 Unity 调用都会抛出异常？ [#every-unity-call-throws-in-an-avatar-script]

同一脚本在 CCK 测试模式和道具上均可运行，用于 avatar 时却会抛出 `WasmAccessDeniedException`，提示“this script runs as None”，连读取 `transform.position` 也会失败。这是因为客户端将 avatar 根对象的对象上下文和所有者上下文都判定为 `None`，而访问掩码均不接受 `None`（见[权限与访问控制](permissions.md#layer-2-the-script-context)）。当前游戏版本无法在脚本内修复这一问题。应在 avatar 脚本中只使用无需访问检查的调用，或将相关逻辑移到道具或世界脚本中。

### 为什么脚本调用没有效果，日志中也没有错误？ [#the-script-silently-does-nothing]

如果调用未产生预期效果，日志中也没有对应记录，可按下表排查常见原因。

| 原因 | 排查方法 |
| --- | --- |
| 脚本在道具或 avatar 上运行，却调用了仅供世界脚本使用的函数。道具链接器未提供该函数，因此导入项由空存根补齐。 | 对照[绑定列表](api/bindings-surface.mdx)和[运行时架构](architecture.md#what-only-the-world-linker-has)确认函数的适用范围。 |
| 当前客户端完全没有为该函数提供绑定。 | 查找游戏中对应类型的绑定类（例如 `WasmScripting.Bindings.UnityEngine.TransformLinks`）、兼容绑定类 `WasmScripting.Bindings.Legacy2022.Legacy2022Links` 或 `PlayerBindings` 等 CVR 绑定类。 |
| 该成员只有部分重载向道具和 avatar 开放，脚本调用的是其中一个未开放的重载。在当前游戏版本中，`new Texture2D(...)` 和 `Graphics.DrawMeshInstanced` 都属于这种情况。道具脚本只能调用 Unity 2022 兼容性导入项补充的对应重载。 | 在该成员所属的[类型参考](api/types/)页中查看可用性标记，确认支持哪些重载。 |
| API 在 CCK 模块中有声明，游戏却未提供绑定（例如 `CVR.CVRClone`）。 | 查阅[未开放的 API](api/not-exposed.md#in-the-module-but-not-callable)。 |
| 调用本应返回对象，空存根却返回句柄 `0`。这个句柄并非空值，因此能通过非空检查，但后续调用可能失败，也可能作用于无关对象。 | 在发起调用前检查内容类型，不能靠事后检查返回值来判断。 |
| 事件方法名与 `UnityEvents` 或 `GameEvents` 中的名称未完全匹配。 | 方法名应为 `OnWorldPermissionsChanged`。如果用了 `OnPermissionsResult`，需更正。 |
| CCK 未能重新绑定 UnityEvent 的持久化调用。 | 确认调用目标是 `WasmBehaviour` 的子类，然后重新构建。 |
| 保护机制限制了传入的值。例如，`Light.cullingMask` 会排除第 13 至 15 层，阴影距离也会限制在允许范围内。 | 查阅[限制](limits.md#guards)中的保护规则。 |

排查时，可对照 `WasmScripting.Enums.UnityEvents` 和 `GameEvents` 枚举核实事件方法名，再按绑定列表核实各项调用。仅供世界脚本运行的代码应放在 `#if CVR_SCRIPTING_CONTEXT_WORLD` 条件编译块中。

### 为什么日志中会出现 `TrapException`？ [#trapexception-in-the-log]

调用可能超出了计算预算，也可能是模块触发了 WASM 陷阱，例如内存访问越界、执行到不可达指令或出现未处理的模块异常。后续行为取决于陷阱出现的时机。如果发生在加载模块或创建脚本行为时，虚拟机会标记为已崩溃，并停止执行后续事件。如果发生在之后的事件中，运行时会记录日志，虚拟机仍会继续运行，因此 `Update` 超时的问题会逐帧重现。

将耗时的工作分摊到多帧，避免在循环中长时间遍历玩家或场景对象，并在事件处理程序内捕获预期会发生的异常。道具和 avatar 的计算预算为每次调用最多 50 ms，每秒合计最多 50 ms。世界的上限分别为每次调用 200 ms 和每秒 200 ms（见[限制](limits.md#compute-budget)）。

### 为什么纹理、着色器或物理调用会抛出 `InvalidOperationException`？ [#invalidoperationexception-from-a-texture-shader-or-physics-call]

此异常说明参数未通过保护机制的检查。纹理超过 16384 像素或 1 GiB、尚未初始化，全局着色器属性缺少 `_CCK`、`_AudioTexture` 或 `_Udon` 前缀，重力值大于 1000，或传入的值为非有限值，都会导致调用被拒绝。将参数调整到[限制](limits.md#guards)所列的范围内。

### 为什么 `OnWorldPermissionsChanged` 一直未触发？ [#onworldpermissionschanged-never-fires]

如果用户在 CVR 界面中切换权限后脚本没有响应，检查方法名是否与枚举中的名称完全一致，以及方法是否为静态或带有参数。扫描使用 `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`，因此允许私有实例方法，但这个事件要求方法不带参数。确认签名与 `void OnWorldPermissionsChanged()` 完全一致。

## 重新构建后未报错的运行时变化 [#runtime-silent-behaviour-changes-after-rebuild]

### 为什么重新构建后公共字段会恢复默认值？ [#public-field-reset-after-rebuild]

在 Unity 的 Inspector 中设置的值如果在 CCK 构建后恢复为默认值，可能是因为字段虽声明为 `public`，类型却不受支持，也可能是字段所属的类没有标记 `[WasmSerialized]`。将字段改为受支持的类型（见[序列化](serialization.md)），如果使用自定义类型，则可在该类上添加 `[WasmSerialized]`。

### 为什么私有字段每次加载时都会重置？ [#private-field-resets-on-every-load]

私有字段默认不参与序列化，因此本应在脚本重新加载后保留的计数器或缓存可能会重新从 0 开始。要保留值，在字段上添加 `[WasmSerialized]`。

### 为什么公共字段在应当重置时仍保留原值？ [#public-field-unexpectedly-persists]

公共字段默认会序列化，因此界面状态或调试计数器也可能在应当重置时保留原值。要让这类字段重置，可添加 `[NonWasmSerialized]`。

## 网络通信 [#networking]

### 为什么 `Networking.SendMessage` 发送失败时没有报错？ [#networkingsendmessage-silently-fails]

调用 `Networking.SendMessage(...)` 后，如果所有远端客户端都没有收到消息，可能是载荷超过 8113 字节，或队列超过 256 KB，此时 `Networking.WillMessageBeDropped(size)` 都会返回 true。如果突发发送预算已经耗尽，可用 `Networking.NetworkCloggedPercentage()` 查看拥塞程度，数值较高时降低发送频率。还应检查 `playerIds` 中的 ID 是否全部属于已离开的玩家，或是否只包含发送方的 ID。若发送端也要收到自己发出的广播，必须设置 `loopback: true`。

根据原因拆分载荷、降低发送频率或刷新玩家列表。完整的消息丢弃规则见[网络通信](networking.md)。

### 为什么事件处理程序会在错误的客户端上运行？ [#handlers-fire-on-the-wrong-client]

所有客户端都运行同一份脚本，由脚本决定哪个客户端是权威端，因此原本只应在一端执行的逻辑可能在所有端执行，也可能在任何一端都不执行。如果以 `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` 作为执行条件，各端都不会运行相应逻辑，因为当前游戏版本的 `GetInstanceOwner()` 只是占位实现，不会返回实际的玩家，比较结果始终为 false。

改由脚本选出权威端。每个客户端都从 `Player.GetAllPlayers()` 中选出网络 ID 最小的玩家，这样各端的结果一致。只有选中的玩家是 `LocalPlayer.PlayerObject` 时才继续执行，否则直接返回。接收状态时，只接受来自该玩家的消息。选取权威端的辅助方法及玩家加入和离开时的处理方式见[网络通信](networking.md#authority-patterns)。道具脚本可用 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` 作为执行条件，让生成该道具的客户端担任权威端。

## 文件存储 [#file-storage]

### 为什么调用 `FileStorage` 时会抛出异常或没有效果？ [#filestorage-calls-throw-or-do-nothing]

道具和 avatar 上的脚本没有可用的文件存储函数，调用只会进入空存根，因此不会抛出异常。对于世界脚本，用户批准 `FileStorageApiAllowed` 之前的调用会抛出异常，提示“File Storage API is currently not permitted.”。

如果文件存储逻辑写在 avatar 或道具脚本中，将它移到世界脚本，由世界脚本决定在哪个客户端保存。世界脚本应在 `Start` 中调用一次 `WorldPermissions.Request(...)`，并仅在 `CurrentPermissions.FileStorageApiAllowed` 为 true 时调用 `FileStorage`。

### 为什么首次保存时会抛出 `ArgumentNullException`？ [#the-first-save-throws-argumentnullexception]

即使用户已授予文件存储权限，首次写入尚不存在的文件仍会抛出 `ArgumentNullException`。对不存在的文件名调用 `ReadFile`、`GetFileSize` 或 `DeleteFile` 时也会抛出同一异常。当前游戏版本在未同时获得 `FileStorageReadRawFiles` 权限时，按名称查找不存在的文件会返回空结果。因此，申请 `FileStorageApiAllowed` 时应一并申请 `FileStorageReadRawFiles = true`，并在读取前用 `FileExists` 确认文件存在。CCK 4.0.3-Preview.2-WASM 的存储代码比当前游戏版本更新，因此在编辑器的 CCK 测试模式下不会复现此问题。完整差异见[文件存储](file-storage.md#differences-in-the-current-game-build)。

### 为什么存储用量接近配额时会写入失败？ [#quota-exceeded]

如果写入会使世界的 `LocalStorage` 文件夹内的总字节数超过 `FileStorageStorageLimit`，或者该世界已有 1000 个文件，写入就会失败。可先删除部分文件再写入，也可再次调用 `WorldPermissions.Request`，传入更大的 `FileStorageStorageLimit` 来申请提高配额。

## Unity 事件重新绑定 [#unityevent-rewiring]

### 为什么持久化调用未传到脚本？ [#persistent-call-doesnt-reach-the-script]

如果点击 Unity 按钮会触发事件，对应方法却没有在 WASM 中执行，可按下表排查。

| 原因 | 解决方法 |
| --- | --- |
| 持久化调用仍指向 `WasmBehaviour` 类型，尚未切换到替换后的运行时类型。构建完成后，在 Inspector 中确认目标是否显示为 `WasmRuntimeBehaviour`。 | 通过 CCK 重新构建，再执行一次绑定。 |
| 脚本方法未声明为 `public`，而重新绑定逻辑只会按公共方法查找。 | 将方法声明为 public。 |
| 方法带有多个参数，而重新绑定只支持单参数或无参数方法。 | 将多个参数封装成结构体，通过一个字符串或字节数据参数传入。 |

## 求助时所需的信息 [#asking-for-help]

报告问题时，附上 CCK 和 Unity 的版本、`CCKWasmProjectDescriptor` 中使用的开关设置，以及完整的原始报错行。构建问题应附 Unity 的 Console 中的报错，运行时问题则应附 `Player.log` 中的报错（日志位置见[编译错误排查与运行时调试](errors-and-debugging.md#where-the-log-is)）。能复现问题的最小脚本也很有帮助，最好附上它与相应[示例](/wasm/examples/)的差异。

## 相关页面 [#related]

[权限与访问控制](permissions.md)说明链接器如何按内容类型划分，以及运行时如何执行访问检查。[世界权限](world-permissions.md)介绍权限的申请与批准流程，[Unity 事件重新绑定](unity-events-rewiring.md)则说明 CCK 如何重新绑定持久化调用。
