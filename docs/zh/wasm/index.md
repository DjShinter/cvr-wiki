---
title: WASM 脚本
description: 介绍 ChilloutVR 如何通过 Wasmtime 在沙箱中以 WebAssembly 模块运行 C# 脚本，并提供架构、脚本编写、权限、API 参考和示例的入口。
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8315589578f0"
---

CVR 在内嵌的 Wasmtime 运行时中以 WebAssembly 模块运行你的 C# 脚本。CCK 用 .NET 10 预览版的 NativeAOT 工具链和 WASI SDK 25 编译这些脚本，客户端为每个内容根对象加载一个模块，也就是每个世界、道具或角色各一个。世界脚本能用完整的 API。道具和角色能用的接口较少，不包含对象创建、全局设置和世界服务。

本栏目以 CCK 4.0.3-Preview.2-WASM（WASM 模块 0.0.86）和 2026-11-28 的游戏版本 public-scripting（构建号 27001621）为准。

> 目前，WASM 内容已能在跟随稳定版的 public-scripting 分支和 public-nightly 分支上运行，用来构建这些内容的 WASM CCK 仍在封闭测试。CVR 计划用 WASM 取代 Lua 脚本，目前 API 范围和工具链仍会随 CCK 版本变化。

## 世界、道具和角色脚本

| | 世界 | 道具 | 角色 |
| --- | --- | --- | --- |
| 宿主链接器 | 世界链接器 | 道具链接器 | 道具链接器 |
| 单次调用的计算预算 | 10 到 200 ms | 2 到 50 ms | 2 到 50 ms |
| 创建对象（`Instantiate`、`AddComponent`、`new GameObject`、`new Material`、`new Mesh`、`new Texture2D`、`new RenderTexture`） | 可以 | 不可以 | 不可以 |
| 全局渲染、物理、时间和画质设置 | 可以 | 不可以 | 不可以 |
| `Input`、计算着色器、`Graphics` | 可以 | 不可以 | 不可以 |
| `World`、`WorldSettings`、`WorldPermissions`、`FileStorage` | 可以 | 不可以 | 不可以 |
| Player、Prop、Portal、Networking、LocalPlayer API | 可以 | 可以 | 仅限不做访问检查的成员（读取方法和 `Networking`） |
| 执行访问检查的 Unity 成员（几乎所有成员，包括 `transform.position`） | 可以 | 可以，目标须通过检查 | 不可以，会抛出异常 |
| 所有者上下文 | `Any` | 生成者端是 `Self`，其他客户端是 `Other` | 此版本为 `None` |

在道具或角色脚本中调用世界专用 API 时，脚本能编译和加载，但调用没有效果。角色脚本的限制更多。在当前游戏版本中，调用任何会做访问检查的成员都会抛出异常。Unity 成员中只有 `Debug.Log*`、`Object.ToString` 和 `Object.GetHashCode` 不做这项检查。角色脚本中能运行的已绑定成员约有 137 个，大多是 CVR 的读取方法。详见[运行时架构](architecture.md)和[权限](permissions.md)。

如果你要编写道具脚本，先看[道具脚本指南](/wasm/prop-scripting/)。里面介绍了道具能调用哪些接口、怎样从玩家视角瞄准并做射线检测、怎样读取点击，以及哪些调用会悄无声息地失效。

## 写代码前先确认

有些 Unity 成员没有绑定，有些仅限世界使用，调用这些成员时构建仍能通过。调用可能返回 `0`、`false`、零向量，或者给你一个非 `null` 的句柄，却在第一次使用时失败。这些调用都不会记录错误。使用某个成员前，先到[类型参考](/wasm/api/types/)或[绑定列表](/wasm/api/bindings-surface/)查一下，再读对应内容类型的页面，确认它在 CVR 里的行为。下表列的是创作者和 AI 助手最常弄错的地方。

| 问题 | 当前游戏版本的表现 |
| --- | --- |
| 道具能读取鼠标或键盘输入吗？ | `UnityEngine.Input` 仅限世界使用。请读取 `CVR.CVRInput`。在桌面模式下，鼠标左键对应 `InteractRight`，右键对应 `GripRight`。见 [CVR 输入](/wasm/api/cvr-input/)。 |
| `OnMouseDown` 和其他 `OnMouse*` 事件会触发吗？ | 在任何内容类型中都不会触发。见[事件](/wasm/events/)。 |
| 道具能做射线检测吗？ | 可以。所有 `Physics` 查询都为道具提供了绑定，包括接受 `Ray` 的重载和 `QueryTriggerInteraction`。只有设置 `Physics.gravity` 是世界专用的。 |
| 道具从哪里瞄准？ | 用 `Camera.main`（只读），也可以用 `LocalPlayer.PlayerObject.GetViewPoint()` 作为备用。 |
| 哪些客户端运行输入处理代码？ | 每个客户端都会运行脚本。只在 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` 成立时处理输入，这个条件只在生成者端成立。 |
| 道具能创建对象或添加组件吗？ | 不可以。`Instantiate`、`AddComponent`、`new GameObject()`、`new Material(...)`、`new Mesh()` 以及所有纹理构造函数在道具中都只有空存根。把需要的对象和组件预先放进道具，再按需切换。像 `new MaterialPropertyBlock()` 和 `new Keyframe(...)` 这样的小型值对象仍可创建。 |
| 角色脚本能调用什么？ | 只能调用不做访问检查的成员，包括 CVR 的读取方法（`Player`、`Avatar`、`AvatarPoint`、`Prop`、`Portal` 和 `CharacterController` 的读取方法）、`Networking`、`WasmUtils.GetOwnerContext` 和 `Debug.Log*`。其余成员在当前游戏版本都会抛出 `WasmAccessDeniedException`，包括 `transform.position` 和 `SetActive`。`GetOwnerContext()` 返回 `None`，佩戴者端脚本发出的消息也无法到达其他客户端。把其他玩家需要看见或需要联网同步的逻辑放在附着的道具中。见[配饰切换](/wasm/examples/avatar/accessory-toggle/)。 |
| `Rigidbody.velocity` 能用吗？ | 不能。CCK 模块仍提供 Unity 2022 的成员名，游戏则已移除 `velocity`、`drag`、`angularDrag`、`Object.GetInstanceID`、`TMP_Text.enableWordWrapping` 等绑定，除此之外还有约 110 个被移除。Unity 6 的 `linearVelocity` 等成员也没有绑定。即使在世界脚本里，这些调用也只能通过编译，运行时没有效果，只会返回默认值。用 `rb.GetPointVelocity(rb.worldCenterOfMass)` 读取速度，用 `AddForce(..., ForceMode.VelocityChange)` 改变速度。见[未开放的 API](/wasm/api/not-exposed/#unity-2022-names-the-game-no-longer-binds)。 |
| 脚本能驱动 CVR Wheel Hub Controller 吗？ | CCK 的载具组件没有 WASM 绑定，无法直接驱动。可以通过 Animator 控制组件的输入，通过 CVR Parameter Stream 读取速度，也可以自己驱动 `WheelCollider`。见 [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script)。 |
| 世界能保存文件吗？ | 可以。用户授予 `FileStorageApiAllowed` 后就能用 `FileStorage`。当前游戏版本还需要 `FileStorageReadRawFiles` 才能创建文件。编辑器的测试模式使用较新的存储代码，所以测不出这个问题。见[文件存储](/wasm/file-storage/#differences-in-the-current-game-build)。 |
| 后来加入的玩家能收到之前的网络消息吗？ | 收不到。在 `Start` 中向所有者请求当前状态。见[网络通信](/wasm/networking/)。 |

## 以纯文本阅读这些页面

在页面地址后加上 `.md`，就能访问它的 Markdown 版本，例如 <https://cvr.wiki/wasm/events.md> 或 <https://cvr.wiki/wasm/prop-scripting.md>。向原地址发送带有 `Accept: text/markdown` 的请求，也会拿到相同内容。 <https://cvr.wiki/llms.txt> 列出所有页面，<https://cvr.wiki/wasm/llms-full.txt> 和 <https://cvr.wiki/wasm/api/llms-full.txt> 则各自把整个栏目放在一个文件里。如果工具只返回渲染后的页面摘要，或漏掉了代码块，可以直接用这些文本。

## 栏目导览

### 入门

按[快速入门](/wasm/quickstart/)操作，五分钟就能跑起一个 “Hello, world!” 脚本。如果你想借助 AI 工具，先读 [AI 辅助编写脚本](/wasm/ai-assisted-authoring/)，再使用[提示词生成器](/wasm/prompt-builder/)。

### 基本概念

| 页面 | 内容 |
| --- | --- |
| [API 约定](/wasm/api-conventions/) | 方法式 API、命名空间和命名规则。 |
| [运行时架构](/wasm/architecture/) | Wasmtime 的接入方式、世界和道具链接器，以及每个内容根对象各有一个 Store。 |
| [运行时生命周期](/wasm/runtime-lifecycle/) | 加载、实例化、事件分发和清理。 |
| [编写 WASM 脚本](/wasm/authoring/) | 继承 `WasmBehaviour`、事件检测和 `CCKWasmProjectDescriptor`。 |
| [事件](/wasm/events/) | Unity 事件、物理事件和游戏事件。 |
| [权限](/wasm/permissions/) | 链接器的划分、所有者和作用域检查。 |
| [世界权限](/wasm/world-permissions/) | 需要用户授权的功能（身份、存储和 HTTP 域名）。 |
| [序列化](/wasm/serialization/) | `[WasmSerialized]`、`[NonWasmSerialized]` 和默认值。 |
| [限制](/wasm/limits/) | 计算预算、保护机制和配额。 |
| [Unity 事件重新绑定](/wasm/unity-events-rewiring/) | `Button.onClick` 如何传到你的脚本。 |

遇到问题时，可以查看[故障排查](/wasm/troubleshooting/)、[编译错误与调试](/wasm/errors-and-debugging/)，或使用[脚本验证器](/wasm/validator/)。如果你之前用的是 VRChat，可以看 [UdonSharp 对照表](/wasm/udonsharp-mapping/)。

### 构建

[构建流程](/wasm/build-pipeline/)介绍生成的 `WasmModule.csproj`、`dotnet publish` 步骤和工具的按需安装。

### 输入输出

[网络通信](/wasm/networking/)介绍 `SendType`、批处理、预算和探测方法。[文件存储](/wasm/file-storage/)介绍每个世界的键值文件和存储配额。

### 性能

[性能](/wasm/performance/)介绍互操作开销、缓存、批处理和如何减少内存分配。

### API 参考

先看 [API 概览](/wasm/api/)。

| 页面 | 内容 |
| --- | --- |
| [绑定列表](/wasm/api/bindings-surface/) | 所有已绑定的 Unity 类型，并标明哪些仅限世界使用。 |
| [CVR 宿主函数](/wasm/api/cvr-bindings/) | `CVR` 导入模块（`Player_fn_GetUserId_1` 等函数）。 |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | 本地玩家的移动和物理。 |
| [UnityEngine 绑定范围](/wasm/api/unity-surface/) | Unity 绑定的生成方式、分组和保护机制。 |
| [未开放的 API](/wasm/api/not-exposed/) | 沙箱中无法使用的接口及可用的替代方案。 |

### 示例

[示例索引](/wasm/examples/)提供[角色](/wasm/examples/avatar/)、[道具](/wasm/examples/prop/)和[世界](/wasm/examples/world/)的上下文包，还有 [UdonSharp 移植版](/wasm/examples/ports/)。其他创作者编写的脚本收录在[社区示例](/wasm/community-examples/)中。

## 参考源码

在游戏端，宿主运行时代码位于 `Assembly-CSharp.dll` 的 `WasmScripting` 命名空间（虚拟机、绑定和保护机制）和 `ABI_RC.Systems.WasmScripting` 命名空间（接入内容加载的代码和权限页面）。生成的 Unity 绑定位于 `WasmScripting.Bindings.*` 下。

在 CCK 中，编辑器和构建代码编译到 `Assembly-CSharp-Editor.dll`（`WasmBuildProcessor`、`WasmBuildUtility`、`CCKWasmProjectDescriptorEditor`）。与游戏端对应的运行时代码，以及特性、枚举、存根和绑定，则编译到 `Assembly-CSharp.dll`，大多位于 `WasmScripting`、`WasmScripting.Bindings.*`、`WasmScripting.Enums` 和 `CVR` 命名空间。

CCK 附带的 Wasmtime 位于 `Assets/CVR.CCK.Wasm/Wasmtime/`，包括 `CVR.Wasmtime.dll` 和适用于 `win-x64`、`android-aarch64` 的原生运行时。
