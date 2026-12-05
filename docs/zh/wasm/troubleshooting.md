---
title: 故障排查
description: CVR WASM 脚本常见的构建和运行时问题，以及如何识别和解决这些问题。
tags: [wasm, troubleshooting]
sourceHash: "9e8248ab9852"
---

这里整理了编写 CVR WASM 脚本时实际遇到的故障，说明你会看到什么、问题出在哪里，以及该怎么改。你可以按问题出现的阶段排查：构建时（Unity 和 CCK 的发布步骤）、CVR 运行时，以及涉及权限、序列化、网络通信和存储的逻辑问题。

要查验证器的所有诊断 ID、C# 编译错误在 ChilloutVR 中的成因，或是游戏日志的位置和该搜索的日志行，请参阅[编译错误与调试](errors-and-debugging.md)。

## 构建时

### CCK 首次构建卡在“Installing...”

首次构建时，进度条在“Installing .NET SDK”或“Installing WASI SDK”停了好几分钟。这一步会把 .NET SDK、WASI SDK 和 CCK WASM 模块下载到本地应用程序数据目录下的 `ChilloutVR/CVRBuildTools/`，等一会儿是正常的。等它完成一次，后续构建就会复用缓存。如果下载确实卡住了，删除尚未下载完整的 `local-dotnet/` 或 `wasi-sdk/` 文件夹，再重试构建，`WasmBuildUtility.EnsureDotnetInstalled` 会重新下载。

### WasmBehaviour 子类出现 `error CS0103`

明明已经导入类型，Unity 的 Console 却显示 `The name 'Foo' does not exist in the current context`。发布 WASM 时，`Microsoft.NET.Sdk` 用 CCK WASM 模块的适配程序集代替 Unity 的完整 `UnityEngine` DLL。即使 Unity 编辑器内的编译能通过，适配层之外的类型（如 `UnityEngine.Application`）也会在 dotnet publish 阶段报错。移除对该类型的调用，或换用已绑定的接口。缺少哪些接口可查阅[未开放的 API](api/not-exposed.md)。

### `error NETSDK1005`：找不到匹配的目标框架

如果 dotnet publish 报目标框架错误，说明你安装的 dotnet 版本与 `WasmBuildUtility.DotnetVersion` 锁定的版本不一致（当前 CCK 锁定的是 `10.0.100-preview.5.25277.114`）。删除 `local-dotnet` 文件夹（位于 `CVRBuildTools` 内），让构建流程重新安装指定版本。

### `WasmCompilationException: Failed To Compile Wasm`

CCK 构建失败时，这条异常上方会有一行或多行 `error`，通常是 `error CS*`。异常信息还会给出 `dotnet publish` 的退出码，并重复列出除警告之外的所有输出。这表示脚本在 WASM 编译阶段出了错。到 Unity 的 Console 向上滚动，找到报错行并修正。常见原因有调用未绑定的 API（见上文）、在 `IlcDisableReflection=true` 时遇到需要反射才能解析的泛型方法，以及 `async void` 方法将 `Task` 带出了 `Update` 或事件处理程序的作用域。

### ILC 报反射相关错误

你看到 `IL2026`、`IL3050` 或 `IL3002`，其中关于“Using dynamic code”的警告被当成了错误。你的代码需要用到运行时反射，而默认的 csproj 中设置了 `<IlcDisableReflection>true</IlcDisableReflection>`。优先改掉用到反射的代码，因为 Unity 的绑定接口几乎用不到反射。也可以设置 `CCKWasmProjectDescriptor.enableReflection = true`，但这样会让模块体积明显增大。

## 运行时：CVR 日志中可见的错误

绑定转发给你脚本的每个异常，宿主都会在日志中记一行 `<import> threw <Type>, dispatching to the wasm module to handle.`。你可以在 CVR 日志中看到导入项名称，例如 `Transform_set_position_1`。

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`

你写入了自身内容根对象之外的对象，例如别的玩家的角色，或从道具脚本写入世界中的对象。外部对象可以读取，写入时需要引用自身根对象下的子对象。如果目标作用域是 `None`，说明它属于预制件资源。请改用场景中的实例。

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`

这类调用只能在内容所有者的客户端上执行。道具的所有者是它的生成者，`Prop.Destroy` 就是一个例子。调用前先检查 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`，或给所有者发网络消息，由对方的客户端执行调用。

### 角色脚本中所有 Unity 调用都抛出异常

同一份脚本在 CCK 测试模式和道具上都能运行，放到角色上却会抛出 `WasmAccessDeniedException`，提示“this script runs as None”。连 `transform.position` 这样的读取也会失败。客户端把角色根对象的对象上下文和所有者上下文都判定为 `None`，而所有访问掩码都不接受 `None`（见[权限与访问控制](permissions.md#layer-2-the-script-context)）。当前构建版本里无法从脚本端解决。角色脚本中只保留无需访问检查的调用，或把这部分逻辑移到道具或世界里。

### 脚本没有反应，也没有报错

调用没有效果，日志也没有记录。可以按下表排查。

| 原因 | 检查方法 |
| --- | --- |
| 该函数只供世界脚本使用，而你的脚本在道具或角色上。道具链接器没有该函数，于是用空存根补上了导入项。 | 参阅[绑定列表](api/bindings-surface.mdx)和[运行时架构](architecture.md#what-only-the-world-linker-has)。 |
| 当前客户端没有绑定这个函数。 | 在游戏中查该类型的绑定类，例如 `WasmScripting.Bindings.UnityEngine.TransformLinks`，或查 CVR 的绑定类，例如 `PlayerBindings`。 |
| 道具和角色只能调用部分重载，而你用了另一个重载（当前游戏构建版本中没有成员按重载区分，以后若有才需要排查这一项）。 | 在该成员的[类型参考](api/types/)页面上，徽标会标出可用的重载。 |
| CCK 模块声明了 API，但游戏没有为它提供任何绑定（`CVR.CVRClone`）。 | 参阅[未开放的 API](api/not-exposed.md#in-the-module-but-not-callable)。 |
| 调用了应当返回对象的空存根。存根返回的句柄是 `0`，它不是空引用，因此会通过非空检查。接下来对它的调用会失败，或作用在无关的对象上。 | 在调用前检查内容类型，别等到拿到返回值才检查。 |
| 事件方法名和 `UnityEvents` 或 `GameEvents` 中的名称不完全一致。 | 正确的方法名是 `OnWorldPermissionsChanged`，别写成 `OnPermissionsResult`。 |
| UnityEvent 的持久化调用未重新绑定。 | 确认目标是 `WasmBehaviour` 的子类，然后重新构建。 |
| 保护机制把值限制在允许的范围内。例如，`Light.cullingMask` 会移除第 13 至 15 层，阴影距离也有上限。 | 参阅[限制](limits.md#guards)。 |

排查时，可以对照 `WasmScripting.Enums.UnityEvents` 和 `GameEvents` 枚举检查事件名，对照绑定列表检查调用，并用 `#if CVR_SCRIPTING_CONTEXT_WORLD` 包住仅在世界中运行的代码。

### 日志中出现 `TrapException`

调用超出了计算预算，或者模块触发了 WASM 陷阱，例如内存访问越界、执行到不可达指令，或出现未处理的模块异常。后续会怎样取决于陷阱出现的时机。在加载或创建脚本行为时触发，虚拟机会被标记为已崩溃，后续事件都不会运行。在后续事件中触发，虚拟机会记下日志并继续运行，所以 `Update` 一旦超时，就可能每帧都报错。

把耗时的工作分摊到多帧，避免长时间循环遍历玩家或场景对象，并在事件处理程序里捕获预期会出现的异常。道具和角色每次调用最多用 50 ms，每秒的计算预算也是 50 ms。世界每次调用最多用 200 ms，每秒的预算也是 200 ms（见[限制](limits.md#compute-budget)）。

### 纹理、着色器或物理调用抛出 `InvalidOperationException`

保护机制拒绝了传入的参数。超过 16384 像素或 1 GiB 的纹理、未初始化的纹理、未以 `_CCK`、`_AudioTexture` 或 `_Udon` 为前缀的全局着色器属性、大于 1000 的重力值，以及非有限值，都会被拒绝。参数的取值范围可查阅[限制](limits.md#guards)。

### `OnWorldPermissionsChanged` 一直不触发

用户在 CVR 界面中切换了权限，你的脚本却没有响应。可能是方法名和枚举中的名称不完全一致，也可能是方法是静态的或带有参数。私有方法也可以，因为扫描时使用的是 `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`，但这个事件要求方法不带参数。确认方法签名是 `void OnWorldPermissionsChanged()`。

## 运行时：重新构建后行为悄悄变了

### 重新构建后公共字段恢复默认值

你在 Unity 的 Inspector 里设置的值，在 CCK 构建后变回了默认值。可能是字段虽然声明为 `public`，但类型不受支持，也可能是字段所在的类没有加 `[WasmSerialized]`。换成受支持的类型（见[序列化](serialization.md)），如果是自定义类，就给类加上 `[WasmSerialized]`。

### 私有字段每次加载都会重置

本应在脚本重新加载后保留的私有计数器或缓存又从 0 开始了，因为私有字段默认不序列化。给字段加上 `[WasmSerialized]`。

### 公共字段意外保留了值

也可能遇到相反的情况：界面状态或调试计数器怎么也不重置，因为公共字段默认会序列化。给字段加上 `[NonWasmSerialized]`。

## 网络通信

### `Networking.SendMessage` 发送失败却没有报错

你调用了 `Networking.SendMessage(...)`，但远端客户端都没收到。可能是载荷超过 8113 字节，也可能是队列超过 256 KB，两种情况下 `Networking.WillMessageBeDropped(size)` 都会返回 true。也可能是突发发送预算用完了。用 `Networking.NetworkCloggedPercentage()` 查看拥塞程度，数值高时就放慢发送速度。还要检查 `playerIds`：里面的 ID 可能全是已经离开的玩家，或者只有你自己的 ID。如果你希望回环投递，也就是收到自己发出的广播，需要设置 `loopback: true`。

根据实际原因，把载荷拆成多块、降低发送频率，或刷新玩家列表。完整的消息丢弃规则见[网络通信](networking.md)。

### 事件处理程序在错误的客户端上运行

原本只想让一个客户端执行的逻辑，结果在所有客户端上都执行了，或在哪个客户端上都没执行。每个客户端都运行同一份脚本，由你的代码决定哪个是权威端。如果用 `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` 作条件，代码在哪都不会执行。当前游戏构建版本中的 `GetInstanceOwner()` 是占位实现，不会返回实际的玩家，因此所有客户端上的比较结果都是 false。

在脚本里自行选出权威端。让每个客户端从 `Player.GetAllPlayers()` 中找出网络 ID 最小的玩家。各端得到的结果相同，只有该玩家是 `LocalPlayer.PlayerObject` 时才继续执行，其余客户端直接返回。接收状态时，只接受来自该玩家的消息。辅助方法和玩家加入或离开时的处理见[网络通信](networking.md#authority-patterns)。对于道具，使用 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` 作条件，让生成者的客户端担任权威端。

## 文件存储

### 调用 `FileStorage` 时抛出异常或没有反应

道具和角色没有这些函数，调用的是空存根，不会抛出异常。在世界中，用户批准 `FileStorageApiAllowed` 之前，调用会抛出“File Storage API is currently not permitted.”。

如果你在角色或道具脚本中使用了文件存储，把这部分移到世界脚本中，由世界脚本决定在哪个客户端保存。世界脚本应在 `Start` 中调用一次 `WorldPermissions.Request(...)`，并且只在 `CurrentPermissions.FileStorageApiAllowed` 为 true 时调用 `FileStorage`。

### 首次保存时抛出 `ArgumentNullException`

用户已授予文件存储权限，但写入尚不存在的文件时会抛出 `ArgumentNullException`。用不存在的文件名调用 `ReadFile`、`GetFileSize` 或 `DeleteFile` 也一样。当前游戏构建版本中，查询没有对应文件的名称时，除非还授予了 `FileStorageReadRawFiles`，否则会返回空结果。申请 `FileStorageApiAllowed` 时一并申请 `FileStorageReadRawFiles = true`，读取前先用 `FileExists` 检查文件是否存在。编辑器中的 CCK 测试模式不会出现这个问题，因为 CCK 4.0.3-Preview.2-WASM 带的存储代码比游戏构建版本里的更新。两者的具体差异见[文件存储](file-storage.md#differences-in-the-current-game-build)。

### 超出存储配额

世界的存储用量接近配额时，写入可能会失败。写入后，世界的 `LocalStorage` 文件夹中的总字节数会超过 `FileStorageStorageLimit`，或世界已经有 1000 个文件。写入前先删除一些文件，或者再次调用 `WorldPermissions.Request`，传入更大的 `FileStorageStorageLimit` 来申请更高的配额。

## Unity 事件重新绑定

### 持久化调用没有传到脚本

Unity 按钮触发了事件，但对应的方法没有在 WASM 中运行。常见原因如下。

| 原因 | 处理方法 |
| --- | --- |
| 持久化调用的目标仍然是 `WasmBehaviour` 类型，还没替换成运行时类型。构建后查看 Inspector，目标应该显示为 `WasmRuntimeBehaviour`。 | 通过 CCK 重新构建，让它再执行一次重新绑定。 |
| 脚本里的方法未声明为 `public`。重新绑定的代码只按公共方法处理。 | 把方法声明为 public。 |
| 方法有多个参数。只能重新绑定带一个参数或不带参数的方法。 | 把多个参数打包成结构体，通过一个字符串或字节数据参数传给方法。 |

## 如何求助

报告问题时，请附上 CCK 和 Unity 的版本、你在 `CCKWasmProjectDescriptor` 中启用了哪些开关，以及原始报错行。构建问题请贴 Unity 的 Console 中的报错，运行时问题请贴 `Player.log` 中的报错（日志位置见[编译错误与调试](errors-and-debugging.md#where-the-log-is)）。最好附上能复现问题的最小脚本。如果是从某个[示例](/wasm/examples/)改出来的，附上改动的差异也很有帮助。

## 相关页面

[权限与访问控制](permissions.md)介绍链接器如何区分内容类型，以及如何检查访问权限。[世界权限](world-permissions.md)介绍权限的申请和批准流程。[Unity 事件重新绑定](unity-events-rewiring.md)介绍如何重新绑定持久化调用。
