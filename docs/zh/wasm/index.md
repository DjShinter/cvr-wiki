---
title: WASM 脚本
description: ChilloutVR 如何借助 Wasmtime 在沙箱中运行编译为 WebAssembly 的 C# 脚本，以及运行时架构、脚本编写、权限、API 参考和示例的查阅入口。
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8b7df6cdf4ed"
---

CVR 通过内嵌的 Wasmtime 运行时，以 WebAssembly 模块的形式运行 C# 脚本。CCK 使用 .NET 10 预览版的 NativeAOT 工具链和 WASI SDK 25 编译脚本，客户端则按内容根对象加载模块，每个世界、道具或 avatar 各加载一个。世界脚本可以使用完整的 API，道具和 avatar 脚本可用的接口较少，其中不包含对象创建、全局设置和世界服务。

本栏目以 CCK 4.0.3-Preview.2-WASM（WASM 模块 0.0.86）和 2026-12-08 的 public-scripting 游戏版本（构建号 27217775，即支持脚本的 2026.4.0 稳定版）为准。

> WASM 内容已经可以在跟随正式版的 public-scripting 分支和 public-nightly 分支上运行，构建这些内容所需的 WASM CCK 则仍处于封闭测试阶段。CVR 计划用 WASM 取代 Lua 脚本，目前开放的 API 和工具链仍会随 CCK 版本变化。

## 世界、道具和 avatar 的脚本 [#world-prop-and-avatar-scripts]

| | 世界 | 道具 | avatar |
| --- | --- | --- | --- |
| 宿主链接器 | 世界链接器 | 道具链接器 | 道具链接器 |
| 单次调用的计算预算 | 10 到 200 ms | 2 到 50 ms | 2 到 50 ms |
| 对象创建（`Instantiate`、`AddComponent`、`new GameObject`、`new Material`、`new Mesh`、`new RenderTexture` 以及 `new Texture2D` 的大多数重载） | 可用 | 无效果 | 无效果 |
| 全局渲染、物理、时间和画质设置 | 可用 | 无效果 | 无效果 |
| `Input`、计算着色器、`Graphics`（其中一个 `DrawMeshInstanced` 重载除外） | 可用 | 无效果 | 无效果 |
| `World`、`WorldSettings`、`WorldPermissions`、`FileStorage` | 可用 | 无效果 | 无效果 |
| Player、Prop、Portal、Networking、LocalPlayer API | 可用 | 可用 | 仅可调用无需访问检查的成员，即读取方法和 `Networking` |
| 执行访问检查的 Unity 成员（包括 `transform.position` 在内的几乎所有成员） | 可用 | 仅可访问通过检查的目标 | 调用时抛出异常 |
| 所有者上下文 | `Any` | 生成者端为 `Self`，其他客户端为 `Other` | 当前版本为 `None` |

道具或 avatar 脚本即使调用了仅限世界使用的 API，也能正常编译和加载，只是相应调用不会生效。avatar 脚本的限制更严格，在当前游戏版本中，只要调用的成员会执行访问检查，就会抛出异常。Unity 成员中仅有 `Debug.Log*`、`Object.ToString` 和 `Object.GetHashCode` 不执行这项检查。已绑定的成员中，约有 137 个可供 avatar 脚本调用，其中大多是 CVR 的读取方法。详见[运行时架构](architecture.md)和[权限](permissions.md)。

编写道具脚本可从[道具脚本指南](/wasm/prop-scripting/)入手，了解道具可调用的接口、从玩家视角瞄准和进行射线检测的方法、点击输入的读取方式，以及哪些调用无效果且不会报错。

## 编写前的 API 兼容性检查 [#before-you-write-code]

即使 Unity 成员未绑定或仅限世界使用，调用它的代码也能通过构建。运行时，这类调用可能返回 `0`、`false` 或零向量，也可能返回一个非 `null` 的句柄，直到首次使用该句柄时操作才会失败。这些调用均不会记录错误。在依赖某个成员之前，先在[类型参考](/wasm/api/types/)或[绑定列表](/wasm/api/bindings-surface/)中查看该成员的说明，再查阅相应内容类型的页面，确认它在 CVR 中的实际行为，避免沿用对常规 Unity 行为的假设。下表列出创作者和 AI 助手最容易误判的几种情况。

| 问题 | 当前游戏版本中的行为 |
| --- | --- |
| 道具能否读取鼠标或键盘输入？ | `UnityEngine.Input` 仅向世界脚本开放。道具可改用 `CVR.CVRInput`，在桌面模式下，鼠标左键对应 `InteractRight`，右键对应 `GripRight`。详见 [CVR 输入](/wasm/api/cvr-input/)。 |
| `OnMouseDown` 和其他 `OnMouse*` 事件是否会触发？ | 这些事件在所有内容类型中均不会触发。详见[事件](/wasm/events/)。 |
| 道具是否支持射线检测？ | 道具可以调用所有 `Physics` 查询，包括接受 `Ray` 的重载和 `QueryTriggerInteraction`。只有设置 `Physics.gravity` 的操作仅限世界使用。 |
| 道具应以哪个视点作为瞄准起点？ | 以 `Camera.main` 为起点（该成员只读），也可以用 `LocalPlayer.PlayerObject.GetViewPoint()` 作为备用。 |
| 输入处理应在哪个客户端执行？ | 每个客户端都会运行脚本，但只有生成者端满足 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`，因此应在该条件成立时才处理输入。 |
| 道具脚本能否创建对象或添加组件？ | 道具脚本中的 `Instantiate`、`AddComponent`、`new GameObject()`、`new Material(...)`、`new Mesh()` 和纹理构造函数都只是空存根。把需要的对象和组件预先放进道具，再按需切换状态。`new MaterialPropertyBlock()` 和 `new Keyframe(...)` 这类小型值对象仍可创建。游戏还通过 Unity 2022 兼容性导入项为道具脚本绑定了 `new PhysicMaterial()` 和接受 8 个参数的 `new Texture2D(...)` 重载，这两个构造函数也可使用。 |
| avatar 脚本可调用哪些成员？ | 仅可调用无需访问检查的成员，包括 CVR 的读取方法（`Player`、`Avatar`、`AvatarPoint`、`Prop`、`Portal` 和 `CharacterController` 的读取方法）、`Networking`、`WasmUtils.GetOwnerContext` 和 `Debug.Log*`。在当前游戏版本中，调用其余成员均会抛出 `WasmAccessDeniedException`，`transform.position` 和 `SetActive` 也在此列。`GetOwnerContext()` 返回 `None`，而且佩戴者端的脚本副本发出的消息不会送达其他客户端，因此需要让其他玩家看到效果或需要联网同步的逻辑应放在附着于 avatar 的道具中。详见[配饰切换](/wasm/examples/avatar/accessory-toggle/)。 |
| `Rigidbody.velocity` 是否可用？ | 世界和道具脚本均可使用。游戏将 Unity 2022 兼容性导入项注册到两个链接器，因此 CCK 模块中沿用 Unity 2022 名称的接口可以调用对应的 Unity 6 成员。`velocity` 读写的是 `linearVelocity`，`drag` 和 `angularDrag` 分别对应 `linearDamping` 和 `angularDamping`。`Object.GetInstanceID`、`TMP_Text.enableWordWrapping`、`PhysicMaterial` 以及另外约 60 个成员也通过兼容性导入项提供。与其他属性写入操作一样，写入这些属性时，目标对象必须属于脚本自身的内容，`GetInstanceID` 也有这一要求。在 avatar 脚本中，这些调用会和其他带访问检查的调用一样抛出异常。详见[未开放的 API](/wasm/api/not-exposed/#unity-2022-names)。 |
| 脚本能否驱动 CVR Wheel Hub Controller？ | CCK 载具组件没有 WASM 绑定，因此脚本无法直接驱动这些组件。可以通过 Animator 控制组件的输入，通过 CVR Parameter Stream 读取速度，也可以由脚本直接驱动 `WheelCollider`。详见 [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script)。 |
| 世界脚本能否保存文件？ | 用户授予 `FileStorageApiAllowed` 后，世界脚本即可使用 `FileStorage`。当前游戏版本还须获得 `FileStorageReadRawFiles` 才能创建文件，而编辑器测试模式使用的是较新的存储实现，因此测试时不会显现这一问题。详见[文件存储](/wasm/file-storage/#differences-in-the-current-game-build)。 |
| 后加入的玩家能否收到此前发送的网络消息？ | 后加入的玩家收不到此前的消息。可在脚本的 `Start` 中向所有者请求当前状态。详见[网络通信](/wasm/networking/)。 |

## 页面的纯文本版本 [#reading-these-pages-as-plain-text]

在任一页面的地址末尾加上 `.md`，即可访问对应的 Markdown 版本，例如 <https://cvr.wiki/wasm/events.md> 和 <https://cvr.wiki/wasm/prop-scripting.md>。请求原地址时附带 `Accept: text/markdown`，也会返回同一版本。<https://cvr.wiki/llms.txt> 列出了所有页面，<https://cvr.wiki/wasm/llms-full.txt> 和 <https://cvr.wiki/wasm/api/llms-full.txt> 则分别将对应栏目的全部内容汇集到一个文件中。如果工具只返回渲染后页面的摘要，或省略了代码块，可以直接读取这些纯文本文件。

## 栏目导览 [#how-this-section-is-organized]

### 快速入门 [#start-here]

按照[快速入门](/wasm/quickstart/)操作，可在五分钟内运行一个“Hello, world!”脚本。借助 AI 工具编写脚本时，可先查阅 [AI 辅助编写脚本](/wasm/ai-assisted-authoring/)，再使用[提示词生成器](/wasm/prompt-builder/)。

### 基本概念 [#concepts]

| 页面 | 内容 |
| --- | --- |
| [API 约定](/wasm/api-conventions/) | 方法式 API、命名空间及命名规则。 |
| [运行时架构](/wasm/architecture/) | Wasmtime 的接入方式、世界和道具各用哪种链接器，以及如何为每个内容根对象分配一个 Store。 |
| [运行时生命周期](/wasm/runtime-lifecycle/) | 从加载和实例化，到事件分发、销毁与清理。 |
| [编写 WASM 脚本](/wasm/authoring/) | 如何继承 `WasmBehaviour`，以及事件检测与 `CCKWasmProjectDescriptor`。 |
| [事件](/wasm/events/) | Unity、物理和游戏三类事件。 |
| [权限](/wasm/permissions/) | 各链接器的分工，以及所有者和作用域检查。 |
| [世界权限](/wasm/world-permissions/) | 须由用户授权的功能，涉及身份、存储及 HTTP 域名。 |
| [序列化](/wasm/serialization/) | `[WasmSerialized]`、`[NonWasmSerialized]` 的用法及默认值。 |
| [限制](/wasm/limits/) | 脚本的计算预算、保护机制及配额。 |
| [Unity 事件重新绑定](/wasm/unity-events-rewiring/) | `Button.onClick` 事件如何转发到脚本。 |

遇到问题时，可查阅[故障排查](/wasm/troubleshooting/)和[编译错误与调试](/wasm/errors-and-debugging/)，也可用[脚本验证器](/wasm/validator/)检查脚本。熟悉 VRChat 的创作者可查阅 [UdonSharp 对照表](/wasm/udonsharp-mapping/)。

### 构建 [#build]

[构建流程](/wasm/build-pipeline/)说明构建时生成的 `WasmModule.csproj`、`dotnet publish` 步骤，以及构建工具如何按需安装。

### 输入与输出 [#io]

[网络通信](/wasm/networking/)介绍 `SendType`、批处理、发送预算和探测方法，[文件存储](/wasm/file-storage/)则说明每个世界各自的键值文件及存储配额。

### 性能 [#performance]

[性能](/wasm/performance/)介绍互操作的开销，以及缓存、批处理和减少内存分配的方法。

### API 参考 [#api-reference]

从 [API 概览](/wasm/api/)进入 API 文档。

| 页面 | 内容 |
| --- | --- |
| [绑定列表](/wasm/api/bindings-surface/) | 列出所有已绑定的 Unity 类型，并标注仅限世界使用的类型。 |
| [CVR 宿主函数](/wasm/api/cvr-bindings/) | `CVR` 导入模块中的函数，包括 `Player_fn_GetUserId_1`。 |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | 本地玩家的移动与物理行为。 |
| [UnityEngine 绑定范围](/wasm/api/unity-surface/) | Unity 绑定如何生成、划分和实施保护。 |
| [未开放的 API](/wasm/api/not-exposed/) | 沙箱中未开放的接口及其替代用法。 |

### 示例 [#examples]

[示例索引](/wasm/examples/)收录了 [avatar](/wasm/examples/avatar/)、[道具](/wasm/examples/prop/)和[世界](/wasm/examples/world/)各自的上下文包，以及 [UdonSharp 移植版](/wasm/examples/ports/)。其他创作者编写的脚本可在[社区示例](/wasm/community-examples/)中查阅。

## 源码参考 [#reference-sources]

游戏端的宿主运行时代码位于 `Assembly-CSharp.dll`，其中 `WasmScripting` 命名空间包含虚拟机、绑定和保护类，`ABI_RC.Systems.WasmScripting` 命名空间则包含对接内容加载流程的代码和权限页面。自动生成的 Unity 绑定位于 `WasmScripting.Bindings.*` 下。

CCK 将编辑器与构建代码编译到 `Assembly-CSharp-Editor.dll`，其中包括 `WasmBuildProcessor`、`WasmBuildUtility` 和 `CCKWasmProjectDescriptorEditor`。与游戏端对应的运行时代码连同特性、枚举、存根和绑定一起编译到 `Assembly-CSharp.dll`，主要分布在 `WasmScripting`、`WasmScripting.Bindings.*`、`WasmScripting.Enums` 和 `CVR` 命名空间中。

CCK 将 Wasmtime 随包放在 `Assets/CVR.CCK.Wasm/Wasmtime/` 下，目录内有 `CVR.Wasmtime.dll` 和适用于 `win-x64`、`android-aarch64` 的原生运行时。
