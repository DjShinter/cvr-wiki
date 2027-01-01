---
title: 故障排查
description: "CVR WASM 脚本无法正常运行时，如何根据故障现象识别并解决最常见的构建与运行时问题。"
tags: [wasm, troubleshooting]
sourceHash: "f00f3ab34b0b"
---

编写 CVR WASM 脚本时，可根据常见的故障现象定位原因，再针对问题修改脚本或设置。本页按故障出现的阶段和类型分类，包括 Unity 构建阶段的问题、运行时有报错日志或无日志的问题，以及权限、存储、网络通信和 UnityEvent 相关问题。

[编译错误排查与运行时调试](errors-and-debugging.md)列出了验证器的全部诊断 ID、C# 编译错误及其在 ChilloutVR 中的具体成因，也说明了游戏日志的位置及需要搜索的日志行。

## 构建阶段 [#build-time]

### 为什么 CCK 首次构建时进度一直停在“Installing...”？ [#first-cck-build-hangs-at-installing]

首次构建时，进度条可能在“Installing .NET SDK”或“Installing WASI SDK”停留数分钟以上。这是因为 CCK 首次构建需要将 .NET SDK、WASI SDK 和 CCK WASM 模块下载到本地应用程序数据文件夹下的 `ChilloutVR/CVRBuildTools/`，等待一段时间属于正常现象。首次下载完成后，后续构建会复用已下载的文件。如果下载确实无法继续，删除下载不完整的 `local-dotnet` 或 `wasi-sdk` 文件夹并重新构建，CCK 就会重新下载。

### 为什么已导入类型却仍出现 `error CS0103`？ [#error-cs0103-for-a-type-that-is-clearly-imported]

脚本通过了 Unity 自身的编译，Unity 的 Console 却显示 `The name 'Foo' does not exist in the current context`。CCK 会使用 CCK WASM 模块再次编译脚本，而这个模块只包含脚本可以使用的那部分 Unity API，因此模块之外的类型（例如 `UnityEngine.Application`）会导致编译失败。移除对该类型的引用，或改用其他可用的 API。缺少哪些 API 可查阅[未开放的 API](api/not-exposed.md)。

### 为什么会出现 `error CS0104`，提示 'Object' is an ambiguous reference？ [#error-cs0104-object-is-an-ambiguous-reference]

CCK 在编译时会为每个脚本添加 `using System;` 和其他几个命名空间，因此单独写 `Object` 既可能指 `System.Object`，也可能指 `UnityEngine.Object`。使用完整名称 `UnityEngine.Object`。

### 为什么会出现 `error NETSDK1005`，提示 No matching frameworks？ [#error-netsdk1005-no-matching-frameworks]

已安装的 .NET SDK 与 CCK 指定的版本不一致（当前 CCK 指定的是 `10.0.100-preview.5.25277.114`）。删除 `local-dotnet` 文件夹（位于 `CVRBuildTools` 内），让构建流程重新安装指定版本。

### 为什么会出现 `WasmCompilationException: Failed To Compile Wasm`？ [#wasmcompilationexception-failed-to-compile-wasm]

CCK 构建失败并抛出此异常时，正上方会有一行或多行 `error`，通常以 `error CS` 开头。异常信息还会给出 `dotnet publish` 的退出码，并再次列出除警告之外的所有输出行。在 Unity 的 Console 中向上查找这些报错并修正。常见原因包括使用了脚本无法调用的成员、在默认禁用反射的情况下使用了需要反射的代码，以及 缺少 `partial` 修饰符的 `WasmBehaviour`（`CS0260`）。

### 为什么会出现与反射相关的警告或错误？ [#reflection-warnings-or-errors]

出现 `IL2026`、`IL3050` 或 `IL3002` 等有关反射或“Using dynamic code”的诊断，说明部分代码依赖运行时反射，而默认构建禁用了反射。脚本几乎用不到反射，优先移除相关代码。也可以启用 `enableReflection`（位于 `CCKWasmProjectDescriptor` 中），但模块体积会明显增大。

## 运行时有报错日志 [#runtime-an-error-in-the-log]

游戏拒绝某项调用时，会在日志中记录调用名称和异常类型。脚本也会收到异常，异常消息与日志中的一致（见[脚本中的异常](errors-and-debugging.md#exceptions-in-your-script)）。

### 为什么针对特定异常类型的 `catch` 从不执行，或无法通过编译？ [#a-catch-for-a-specific-exception-type-never-runs-or-does-not-compile]

在 Release 构建中（Build & Test 和上传默认使用此模式），无论日志记录的是什么异常类型，游戏向脚本抛出的异常都会以 `WasmScripting.WasmRemoteException` 的形式传入。在 Debug 构建中（CCK 测试模式，或在 `CCKWasmProjectDescriptor` 中启用 Enable Debugging），所有异常都会在到达 `catch` 之前被包装。直接指定这些类型也行不通：Unity 用来编译脚本的 CCK 中没有 `WasmRemoteException`，而 `catch (WasmAccessDeniedException)` 会导致 CCK 构建报 `CS0246` 错误。捕获 `Exception`，再读取 `e.GetBaseException().Message`（见[脚本中的异常](errors-and-debugging.md#exceptions-in-your-script)）。

### 为什么会出现 `requires Self scope, the target object is ExternalContent.`？ [#requires-self-scope-the-target-object-is-externalcontent]

脚本尝试修改所在内容之外的对象，例如其他玩家的 avatar，或从道具脚本修改世界中的对象。可以读取其他内容中的对象，但只有位于脚本所在世界、道具或 avatar 内的对象才允许写入。如果目标显示为 `None`，说明该对象是预制件资源，需要改用场景中的实例。

### 为什么会出现 `requires Self owner context, this script runs as Other.`？ [#requires-self-owner-context-this-script-runs-as-other]

这类调用只能在内容所有者的客户端执行。对于道具，所有者就是道具的生成者，`Prop.Destroy` 就是这样一个例子。调用前检查 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`，或向生成者发送网络消息，由生成者的客户端执行调用。

### 为什么 avatar 脚本中的所有 Unity 调用都会抛出异常？ [#every-unity-call-throws-in-an-avatar-script]

同一个脚本在 CCK 测试模式和道具上都能正常运行，用于 avatar 时却会抛出异常并提示“this script runs as None”，连 `transform.position` 这样的读取操作也不例外。当前游戏版本没有为 avatar 脚本指定所有者，导致所有涉及脚本访问权限检查的调用都会被拒绝，无法在脚本中修复此问题（见[权限与访问控制](permissions.md#avatar-scripts)）。在 avatar 中只使用可用的调用（CVR 的读取方法、`Networking`、`Debug.Log`），或将相关逻辑移到道具或世界脚本中。

### 为什么日志中会出现 `TrapException`？ [#trapexception-in-the-log]

游戏中止了调用，原因可能是调用超出计算预算，也可能是脚本遇到了致命错误。如果在创建内容的脚本行为时中止，游戏会将这些脚本标记为已崩溃，此后不再执行任何脚本。之后的事件也可能因计算预算耗尽而在代码执行到一半时中止，结果同样无法恢复。游戏仍会继续发起调用，但对该内容的后续调用都会立即失败，因此日志中每帧都会出现 `TrapException`，其中的所有脚本都无法运行，直到再次加载该内容。如果 `OnWorldPermissionsChanged` 中有未捕获的异常，日志同样会记录 `TrapException`，但这种情况下脚本可以继续运行。

将耗时的工作分摊到多帧，避免长时间循环遍历玩家或场景对象。道具和 avatar 的计算预算为每次调用最多 50 ms，每秒约 50 ms；世界则为每次调用最多 200 ms，每秒约 200 ms（见[限制](limits.md#compute-budget)）。

### 为什么纹理、着色器或物理调用会抛出异常？ [#an-exception-from-a-texture-shader-or-physics-call]

传入的参数未通过保护机制的检查。纹理任意一边超过 16384 像素、体积超过 1 GiB 或尚未初始化，全局着色器属性缺少 `_CCK`、`_AudioTexture` 或 `_Udon` 前缀，重力值超过 1000，或传入的数值不是有限数，均会导致调用被拒绝。将参数控制在[限制](limits.md#guards)所列的范围内。

### 为什么一个脚本报错会导致其他脚本的 `Update` 停止运行？ [#one-scripts-error-stops-other-scripts-update]

同一内容中所有已启用的脚本行为会在一次遍历中依次收到 `Update`（以及其他逐帧事件），调用顺序无法控制（`[DefaultExecutionOrder]` 无效，见[执行顺序](events.md#execution-order)）。如果某个脚本行为的 `Update` 中有异常未被捕获，本帧的遍历就会提前结束，尚未轮到的脚本行为也会错过本帧的 `Update`，日志中则会每帧出现该异常。修正异常的成因，或在出错的 `Update` 内捕获异常。

## 运行时无报错日志 [#runtime-nothing-in-the-log]

### 为什么脚本调用没有效果，日志中也没有记录？ [#the-script-silently-does-nothing]

调用未产生效果，日志中也没有任何记录。常见原因如下。

| 原因 | 排查方法 |
| --- | --- |
| 调用仅限世界脚本使用，但脚本在道具或 avatar 上运行，虽然能通过编译，却不会产生效果。 | 查看该成员在[类型参考](api/types/)页上的可用性标记，或查阅[绑定列表](api/bindings-surface.mdx)。 |
| CCK 模块中提供了 API，但游戏尚未实现其功能（`CVR.CVRClone`）。 | 查阅[未开放的 API](api/not-exposed.md#in-the-module-but-not-callable)。 |
| 仅限世界使用的调用返回了一个对象。该对象并非 `null`，因此空值检查会通过，但对其发起的下一次调用可能失败，也可能作用于无关对象。 | 在调用前检查内容类型，不能依靠事后检查返回值来判断。 |
| 事件方法名拼写有误，导致游戏从未调用该方法。 | 与[事件](events.md)中的名称对照。权限事件名为 `OnWorldPermissionsChanged`，CCK 自带的注释仍提到旧名称 `OnPermissionsResult`，游戏不会调用后者。 |
| UnityEvent 的目标方法缺少 `[ExternallyVisible]`。 | 见[为什么 UnityEvent 调用未传到脚本？](#unityevent-calls-do-not-reach-the-script)。 |
| 保护机制将数值限制在允许范围内，例如 `Light.cullingMask` 会排除第 13 至 15 层，阴影距离也受限制。 | 查阅[限制](limits.md#guards)。 |
| 代码在某个内容副本上运行，所有者检查使代码提前返回。 | 在每个客户端记录 `WasmUtils.GetOwnerContext()` 的值。 |

将仅适用于世界的代码放入 `#if CVR_SCRIPTING_CONTEXT_WORLD` 条件编译块中，这样构建道具或 avatar 时便会排除这些代码，避免留下无效果的调用。

### 为什么道具的生成者离开后，道具不再响应？ [#a-prop-stops-responding-after-its-spawner-leaves]

每个道具副本在加载时就确定了所有者。如果生成者离开后道具仍然存在，剩余所有副本都会以 `Other` 身份运行，因此以 `Self` 为执行条件的代码在任何客户端都不会运行，而且 `Prop.GetCurrentProp().GetSpawner()` 与 `null` 比较时会判定为相等。通过 `OnPlayerLeft` 处理生成者离开的情况，并停止道具的运行，具体做法见[道具脚本指南](prop-scripting.md#when-the-spawner-leaves)。

## 重新构建后的序列化 [#serialization-after-a-rebuild]

### 为什么公共字段在重新构建后恢复默认值？ [#public-field-reset-after-rebuild]

在 Unity 的 Inspector 中设置的值在 CCK 构建后恢复成了默认值。可能是字段虽然声明为 `public`，但使用了不受支持的类型，也可能是字段使用了自定义类或结构体，而其中有不受支持的字段（只要有一个缺少 `[SerializeField]` 的私有字段、自动实现的属性或类型不受支持的字段，整个类型就会被跳过）。改用受支持的类型，为自定义类型添加 `[Serializable]` 和 `partial`，并修正其中的字段（见[序列化](serialization.md#your-own-classes-and-structs)）。

### 为什么私有字段丢失了 Inspector 中的设置值？ [#private-field-loses-its-inspector-value]

私有字段在游戏中以默认值初始化，未采用 Inspector 中设置的值。与 Unity 中的做法一样，为字段添加 `[SerializeField]`，即可在 Inspector 中显示该字段，并在构建时保存其值。仅添加 `[WasmSerialized]` 不会让字段出现在 Inspector 中，只会在构建时保存编辑器内该字段当时的值。这两个特性都不会保存脚本在运行时对字段所做的修改。每次加载内容时，字段都会恢复为构建时保存的值，因此需要在下次访问时继续使用的数据应通过[文件存储](file-storage.md)保存。

### 为什么公共字段会意外保留原值？ [#public-field-unexpectedly-keeps-a-value]

用于保存运行时状态的公共字段保留了在编辑器中的值，这是因为公共字段默认参与序列化。为字段添加 `[NonWasmSerialized]`。

## 世界权限 [#world-permissions]

### 为什么权限提示始终没有出现？ [#the-permission-prompt-never-appears]

每次加载世界时，游戏最多显示一次权限提示。如果申请内容与玩家此前为该世界保存的选择完全一致，就不会显示提示。按以下顺序排查。

1. 确认脚本是世界脚本。在道具或 avatar 中调用 `WorldPermissions.Request` 无效果。
2. 确认申请在 `Start` 或之后发起。从 `Awake` 或世界加载期间收到的 `OnWorldPermissionsChanged` 调用中发起的申请可能被丢弃。
3. 确认本次访问期间尚无其他申请。只有第一次打开提示的申请才会生效。
4. 确认玩家尚未就完全相同的申请内容作出选择。删除世界数据文件夹内的 `WasmPermissions.json`，即可再次测试权限提示（文件位置见[世界权限](world-permissions.md#testing)）。
5. 确认 `Request` 未抛出异常。如果 `HttpAllowedDomains` 中存在不以 `https://` 开头的域名，就会抛出异常 `only https protocol is allowed in http api`。

### 为什么每次访问世界都会出现权限提示？ [#the-prompt-appears-on-every-visit]

玩家保存的选择与脚本申请的内容不一致，因此每次访问都会再次询问。可能是玩家关闭了某项权限，也可能是 `FileStorageStorageLimit` 不在滑块的任何一个档位上，导致保存的值始终无法与申请值一致。申请 64 KB、1 MB 或 4 MB 等滑块已有的档位值。如果希望只申请一次，可查阅[世界权限](world-permissions.md#asking)。

### 为什么 `OnWorldPermissionsChanged` 一直未触发？ [#onworldpermissionschanged-never-fires]

可能是方法名拼写有误（正确名称为 `OnWorldPermissionsChanged`），也可能是脚本位于道具或其他玩家的 avatar 副本上，这些脚本不会收到该事件（佩戴者自身的 avatar 副本仍可收到世界的事件，见[世界权限](world-permissions.md#props-and-avatars)）。玩家在权限提示中按下 Ignore 时，也不会触发该事件。`void OnWorldPermissionsChanged()` 和 `void OnWorldPermissionsChanged(WorldPermissions granted)` 均可使用，方法可以是私有或公共的。即使未申请任何权限，该方法也会在世界加载期间运行一次。方法应不带参数，或只接受一个 `WorldPermissions` 参数。如果参数使用了其他类型，虽然构建仍会成功，但每次事件到达时，调用都会因无效的类型转换而失败。

### 为什么 `Player.GetUserId()` 返回 `00000000-0000-0000-0000-000000000000`？ [#playergetuserid-returns-00000000-0000-0000-0000-000000000000]

可能是玩家未允许该世界使用 User Identity 权限，也可能是在玩家按下 Apply 后触发的 `OnWorldPermissionsChanged` 调用中读取了该值，此时查询结果仍反映玩家之前的选择。等到下一帧再读取。

## 文件存储 [#file-storage]

### 为什么调用 `FileStorage` 时会抛出异常或没有效果？ [#filestorage-calls-throw-or-do-nothing]

在道具和 avatar 中，这些调用没有效果，只会返回空值，且不会报错。在世界中，玩家允许 File Storage 权限之前，调用会抛出异常并提示“File Storage API is currently not permitted.”。

将存储逻辑移到世界脚本中，由世界脚本决定在哪个客户端保存数据。世界脚本应调用 `WorldPermissions.Request(...)`（在 `Start` 中执行）。使用 `FileStorage` 的前提是 `OnWorldPermissionsChanged` 已报告授予 `FileStorageApiAllowed` 权限。

### 为什么首次保存时会抛出 `ArgumentNullException`？ [#the-first-save-throws-argumentnullexception]

即使玩家已允许 File Storage 权限，写入尚不存在的文件仍会抛出 `ArgumentNullException`。对不存在的文件名调用 `ReadFile`、`GetFileSize` 或 `DeleteFile` 也会抛出此异常。在当前游戏版本中，若未同时获得 Read User Files（`FileStorageReadRawFiles`）权限，就会出现此问题。应同时申请这两项权限，并在读取前调用 `FileExists` 确认文件存在。CCK 4.0.3-Preview.2-WASM 使用了比游戏更新的存储代码，因此在编辑器的 CCK 测试模式中不会复现此问题。完整差异见[文件存储](file-storage.md#differences-in-the-current-game-build)。

### 为什么保存了一段时间后就无法继续保存？ [#saves-stop-working-after-a-while]

写入时抛出异常并提示“The directory size limit was reach...”或“The max file limit was reached...”。原因是世界中保存的文件、文件头以及游戏自身的索引文件合计将超过玩家选择的存储配额，或世界中已有 1000 个文件。可用较少的数据覆盖不再需要的文件，复用文件名以减少新建文件（覆盖操作只计入大小差额，且当前游戏版本中的 `DeleteFile` 无法移除已保存的文件），也可精简数据，或通过 `WorldPermissions.Request` 申请更大的配额。玩家也可能在该世界的 Permissions 页面上调低了配额。

### 为什么保存的文件之后无法找到？ [#a-saved-file-cannot-be-found-again]

文件名可能包含 ASCII 以外的字符，当前游戏版本可以保存这类文件，却无法再次找到。也可能是两个文件名的区别仅在于 Windows 文件名不允许使用的字符（如 `/`），这些字符会被移除，导致两个名称指向同一个文件。文件名应简短且仅使用 ASCII 字符。

## 网络通信 [#networking]

### 为什么 `Networking.SendMessage` 发送失败时没有报错？ [#networkingsendmessage-silently-fails]

发送消息后，其他客户端均未收到。可能是载荷超过 8113 字节，或队列超过 256 KB，在这两种情况下，`Networking.WillMessageBeDropped(size)` 都会返回 true（使用 `BufferWriter.Position` 测量载荷大小，不能使用 `Length`）。也可能是突发发送预算已经耗尽，消息仍在等待发送，可通过 `Networking.NetworkCloggedPercentage()` 查看拥塞程度。还可能是 `playerIds` 中的 ID 全部属于已离开的玩家，或只包含发送方的 ID。如果发送方也需要收到自身发出的消息，必须设置 `loopback: true`。还有一种情况是消息到达时，接收端尚未加载该内容的副本。

根据具体原因拆分载荷、降低发送频率、刷新玩家列表，或让较晚加载的副本主动请求状态。完整规则见[网络通信](networking.md)。

### 为什么 avatar 发出的消息始终无法送达？ [#messages-from-an-avatar-never-arrive]

在当前游戏版本中，佩戴者自身的 avatar 副本使用的网络地址与其他副本不同，因此无法与其他副本交换消息。将网络通信逻辑放到由 avatar 生成的道具中。具体原因见[网络通信](networking.md#avatar-scripts)。

### 为什么事件处理程序会在错误的客户端上运行？ [#handlers-run-on-the-wrong-client]

原本只应在一个客户端上执行的逻辑却在所有客户端上运行，或者在任何客户端上都未运行。每个客户端运行的脚本都相同，只有脚本自身会决定哪个客户端负责执行逻辑。如果以 `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` 为执行条件，相应逻辑就不会在任何客户端上运行。当前游戏版本的 `GetInstanceOwner()` 返回的对象并非真实玩家，因此所有客户端上的比较结果均为 false。

由脚本自行选取权威端。各客户端均从 `Player.GetAllPlayers()` 中选出网络 ID 最小的玩家，选取结果在各端一致。只有选中的玩家是 `LocalPlayer.PlayerObject` 时才继续执行，否则直接返回。接收状态时，只接受来自该玩家的状态。选取权威端的辅助方法，以及玩家加入和离开时的处理方式见[网络通信](networking.md#authority-patterns)。道具脚本可使用 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` 作为执行条件，让生成者的客户端担任权威端。

## UnityEvent [#unityevents]

### 为什么 UnityEvent 调用未传到脚本？ [#unityevent-calls-do-not-reach-the-script]

按钮触发了事件，但脚本中的方法未执行。通常是以下原因之一。

| 原因 | 解决方法 |
| --- | --- |
| 方法缺少 `[ExternallyVisible]`。 | 添加该特性。缺少这个特性时，构建仍会重新绑定调用，但脚本始终找不到该方法。 |
| 方法未声明为 `public`。 | 将方法改为 public。 |
| 方法有多个参数。持久化调用只能传入零个或一个实参。 | 使用一个 `int`、`float`、`string`、`bool` 或 `Object` 参数，或不带参数。 |
| 构建时未重新绑定调用。 | 通过 CCK 重新构建，并在 Console 中的 `[RewireUnityEvents]` 日志行内查找目标。 |

[Unity 事件重新绑定](unity-events-rewiring.md)解释了重新绑定的过程及各类 Console 日志的含义。

## 求助时所需的信息 [#asking-for-help]

报告问题时，附上 CCK 和 Unity 的版本、在 `CCKWasmProjectDescriptor` 中修改过的选项，以及完整的原始报错行。构建问题应附 Unity 的 Console 中的报错，运行时问题则应附 `Player.log` 中的报错（日志位置见[编译错误排查与运行时调试](errors-and-debugging.md#where-the-log-is)）。最好提供能复现问题的最小脚本，并与[示例](/wasm/examples/)中的相应脚本进行对照。

## 相关页面 [#related]

[权限与访问控制](permissions.md)说明了脚本可以访问哪些对象，[世界权限](world-permissions.md)介绍权限提示及玩家的选择，[文件存储](file-storage.md)介绍存储方面的特殊情况，[Unity 事件重新绑定](unity-events-rewiring.md)则说明持久化调用如何传到脚本。
