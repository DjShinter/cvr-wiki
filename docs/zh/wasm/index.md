---
title: WASM 脚本
description: "ChilloutVR WASM 脚本简介、世界、道具和 avatar 脚本的功能、常见误解及指南、API 参考和示例的位置。"
tags: [wasm, scripting]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "1eb8878be023"
---

WASM 脚本允许在世界、道具和 avatar 中使用 C# 脚本。`WasmBehaviour` 的编写方式与 Unity 的 `MonoBehaviour` 十分相似。构建内容时，CCK 会将该内容的所有脚本编译成一个 WebAssembly 模块，游戏则在每个加载该内容的客户端的沙箱中运行这个模块。

本栏目以 CCK 4.0.3-Preview.2-WASM（WASM 模块 0.0.86）及 2026-12-31 的 public-scripting 游戏版本（构建 ID 27800895）为准。

> 当前状态：WASM 内容已经可以在跟随稳定版的 public-scripting 分支和 public-nightly 分支上运行，但构建这些内容所需的 WASM CCK 仍处于封闭测试阶段。CVR 计划用 WASM 取代 Lua 脚本，目前 API 和工具链仍会随 CCK 版本变化。

## 世界、道具和 avatar 的脚本 [#world-prop-and-avatar-scripts]

| | 世界 | 道具 | avatar |
| --- | --- | --- | --- |
| 单次调用的最长时间 | 200 ms | 50 ms | 50 ms |
| 修改自身内容中的对象 | 可用 | 可用 | 不可用，当前游戏版本中会抛出异常 |
| 读取其他对象、玩家和道具 | 可用 | 可用 | 仅可通过不执行访问检查的 CVR 读取方法 |
| 创建对象（`Instantiate`、`new GameObject`、`new Material`、Unity 的 `AddComponent`） | 可用 | 不可用 | 不可用 |
| 使用 `AddComponent<T>()` 添加自定义脚本类 | 不可用，当前游戏版本中会抛出异常 | 不可用，会抛出异常 | 不可用 |
| 全局设置（渲染、物理、时间、画质）、`Input`、计算着色器 | 可用 | 不可用 | 不可用 |
| `World`、`WorldSettings`、`WorldPermissions`、`FileStorage` | 可用 | 不可用 | 不可用 |
| `Player`、`Prop`、`Portal`、`Networking`、`LocalPlayer` | 可用 | 可用 | 仅限大多数读取方法和 `Networking` |
| `WasmUtils.GetOwnerContext()` | 所有客户端上均为 `Any` | 生成者的客户端上为 `Self`，其他客户端上为 `Other` | `None` |

道具或 avatar 脚本中仅限世界使用的调用可以正常编译和加载，但运行时无效果，只返回默认值。avatar 脚本的限制更严格，在当前游戏版本中，调用任何会执行访问检查的成员都会抛出异常，几乎所有 Unity 成员都属于这种情况，甚至包括 `transform.position` 和 `Time.deltaTime`。详见[脚本的运行方式](architecture.md)和[脚本的访问范围](permissions.md)。

编写道具脚本时，可先查阅[道具脚本指南](/wasm/prop-scripting/)，了解道具可调用的接口、从玩家视点瞄准和进行射线检测的方法、点击输入的读取方式，以及哪些调用无效果且不会报错。

## 编写前的 API 兼容性检查 [#before-you-write-code]

并非所有 Unity 成员都可用，调用不可用成员时有两种失败情况。CCK 模块中不存在的成员会导致构建失败，通常报错为 `CS1061`、`CS0117`、`CS0103` 或 `CS0246`。可以通过编译但不支持当前内容类型的成员（例如在道具中调用仅限世界使用的接口）会在运行时静默失败，返回 `0`、`false`、零向量、`null`，或返回一个非 `null`、直到首次使用才失败的对象引用。这些情况均不会记录错误日志。在使用某个成员前，先在[类型参考](/wasm/api/types/)或[绑定列表](/wasm/api/bindings-surface/)中查阅该成员的说明。下表列出创作者和 AI 助手最常误判的情况。

| 问题 | 当前游戏版本中的行为 |
| --- | --- |
| 道具能否读取鼠标或键盘输入？ | `UnityEngine.Input` 仅限世界使用。道具可通过 `CVR.CVRInput` 读取输入，桌面模式下鼠标左键对应 `InteractRight`，右键对应 `GripRight`。详见 [CVR 输入](/wasm/api/cvr-input/)。 |
| `OnMouseDown` 和其他 `OnMouse*` 事件是否会触发？ | 在所有内容类型中均不会触发。详见[事件](/wasm/events/#mouse-events)。 |
| 道具是否支持射线检测？ | 支持。道具可调用所有已绑定的 `Physics` 查询，包括接受 `Ray` 的重载和 `QueryTriggerInteraction`。只有设置 `Physics.gravity` 时才仅限世界使用。 |
| 道具的瞄准起点在哪里？ | 使用 `Camera.main`（可读取，不可写入），或以 `LocalPlayer.PlayerObject.GetViewPoint()` 作为备用。 |
| 哪些客户端执行输入处理代码？ | 运行脚本的所有客户端都会执行。对于世界，就是所有客户端，对于道具，则是内容过滤设置中 Scripts 类别允许该脚本运行的客户端。在道具中，应仅在 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` 时处理输入，该条件只在生成者端成立。世界中所有客户端的 `GetOwnerContext()` 都为 `Any`，因此应让各客户端读取本地玩家的输入，再向其他客户端发送所需数据。 |
| 道具能否创建对象或添加组件？ | 无法创建 Unity 对象。道具脚本中的 `Instantiate`、用于 Unity 组件的 `AddComponent`、`new GameObject()`、`new Material(...)`、`new Mesh()` 和纹理构造函数均无效果。将所需对象和组件预先放入道具，再按需切换状态。`new MaterialPropertyBlock()` 和 `new Keyframe(...)` 等小型值对象仍可创建，`new PhysicMaterial()` 以及接受八个参数的 `new Texture2D(...)` 同样可用。当前游戏版本中，使用 `AddComponent<T>()` 添加自定义脚本类也会抛出异常（仅在编辑器的 CCK 测试模式中可用），因此应在 Unity 中预先将脚本添加到对象上，必要时先禁用脚本，随后通过 `enabled` 启用。 |
| avatar 脚本可调用哪些成员？ | 仅限无需访问检查的成员，包括 CVR 的读取方法（`Player`、`Avatar`、`AvatarPoint`、`Prop`、`Portal` 和 `CharacterController` 的读取方法）、`Networking`、`WasmUtils.GetOwnerContext` 和 `Debug.Log*`。其他调用均会抛出异常，包括 `transform.position`、`SetActive`、`Time.deltaTime` 和 `Player.GetUsername()`。需要产生可见效果或通过网络通信的逻辑应放入附着在 avatar 上的道具中。详见 [avatar 脚本](/wasm/permissions/#avatar-scripts)和[配饰切换](/wasm/examples/avatar/accessory-toggle/)。 |
| 能否捕获 `WasmAccessDeniedException`？ | 不能。游戏中的所有错误都会以带有游戏异常消息的 `WasmScripting.WasmRemoteException` 传给脚本。应捕获 `Exception` 并读取异常消息。详见[脚本抛出异常时](/wasm/architecture/#when-your-script-throws)。 |
| `[WasmSerialized]` 能否跨会话保留数值？ | 不能。这项特性只负责将编辑器中的值传入构建产物。脚本运行时修改的值都不会自动保存，世界可通过 `FileStorage` 保存数据。详见[序列化](/wasm/serialization/)。 |
| `Rigidbody.velocity` 是否可用？ | 世界和道具脚本均可使用，须采用 Unity 2022 中的名称。使用 `velocity`、`drag` 和 `angularDrag`，CCK 模块中没有 Unity 6 的名称 `linearVelocity`、`linearDamping` 和 `angularDamping`，使用这些名称会报错 `CS1061`。游戏会将对旧名称的调用转交给对应的 Unity 6 成员，`Object.GetInstanceID`、`TMP_Text.enableWordWrapping`、`PhysicMaterial` 及另外约 60 个成员也采用相同的兼容方式。与其他属性写入方法一样，写入这些属性时，目标对象必须位于脚本所在的内容中。详见[未开放的 API](/wasm/api/not-exposed/#unity-2022-names)。 |
| 脚本能否驱动 CVR Wheel Hub Controller？ | 无法直接驱动，因为 CCK 载具组件没有 WASM 绑定。可通过 Animator 控制组件的输入，通过 CVR Parameter Stream 读取速度，或由脚本直接驱动 `WheelCollider`。详见 [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script)。 |
| 道具能否设置 `AudioSource` 的 `priority` 或 `spatialize`？ | 不能。这两个属性的写入方法仅限世界使用，在道具中无效果，但道具可以读取这两个属性。`SetSpatializerFloat` 在任何内容类型中均无效果，并返回 `false`。可通过 `spatialBlend`、`spread`、`minDistance` 和 `maxDistance` 调整道具的声音效果。详见[未开放的 API](/wasm/api/not-exposed/#in-the-module-but-not-callable)。 |
| 世界能否保存文件？ | 世界脚本可以使用 `FileStorage` 保存文件，前提是玩家授予 `FileStorageApiAllowed`。当前游戏版本还须获得 `FileStorageReadRawFiles` 才能创建文件，而编辑器测试模式使用较新的存储实现，因此测试时不会显现这一问题。详见[文件存储](/wasm/file-storage/#differences-in-the-current-game-build)。 |
| 后加入的玩家能否收到此前发送的网络消息？ | 不能。可在 `Start` 中向负责管理状态的客户端请求当前状态。详见[网络通信](/wasm/networking/)。 |

## 页面的纯文本版本 [#reading-these-pages-as-plain-text]

在任一页面的地址末尾加上 `.md`，即可访问该页面的 Markdown 版本，例如 https://cvr.wiki/wasm/events.md 或 https://cvr.wiki/wasm/prop-scripting.md 。请求原地址时附带 `Accept: text/markdown`，也会返回同一版本。https://cvr.wiki/llms.txt 列出了所有页面，https://cvr.wiki/wasm/llms-full.txt 和 https://cvr.wiki/wasm/api/llms-full.txt 则分别将对应栏目的全部内容汇集到一个文件中。如果工具只返回渲染后页面的摘要，或省略了代码块，可使用这些纯文本文件。

## 栏目导览 [#how-this-section-is-organized]

### 快速入门 [#start-here]

按照[快速入门](/wasm/quickstart/)操作，几分钟内即可运行一个“Hello, world!”脚本。借助 AI 工具编写脚本时，可先查阅 [AI 辅助编写脚本](/wasm/ai-assisted-authoring/)，再使用[提示词生成器](/wasm/prompt-builder/)。

### 基本概念 [#concepts]

| 页面 | 内容 |
| --- | --- |
| [API 约定](/wasm/api-conventions/) | Get 和 Set 方法、需要导入的命名空间、返回副本的列表及已重命名的成员。 |
| [脚本的运行方式](/wasm/architecture/) | 每份内容对应一个模块、对象引用、时间预算和异常。 |
| [脚本生命周期](/wasm/runtime-lifecycle/) | 加载顺序、帧事件、执行脚本的客户端、脚本移除与重新加载。 |
| [编写 WASM 脚本](/wasm/authoring/) | 脚本类的编写规则、脚本之间的协作及编译宏定义。 |
| [事件](/wasm/events/) | 每个事件的签名、触发时机及触发事件的客户端。 |
| [脚本的访问范围](/wasm/permissions/) | 脚本所在的内容、仅限所有者调用的接口、被拒绝的调用及 avatar 的限制。 |
| [世界权限](/wasm/world-permissions/) | 玩家允许访问用户 ID、文件存储和网络请求的授权提示。 |
| [序列化](/wasm/serialization/) | Inspector 中哪些值会传入脚本字段、支持的类型，以及 UnityEvent 字段。 |
| [限制](/wasm/limits/) | 时间预算、保护机制和配额。 |
| [从 Unity 事件调用脚本](/wasm/unity-events-rewiring/) | 通过按钮、开关、滑动条和 CVR Interactable 调用脚本方法。 |

遇到问题时，可查阅[故障排查](/wasm/troubleshooting/)、[编译错误与调试](/wasm/errors-and-debugging/)，并使用[验证器](/wasm/validator/)检查脚本。熟悉 VRChat 的创作者可查阅 [UdonSharp 对照表](/wasm/udonsharp-mapping/)。

### 构建 [#build]

[构建流程](/wasm/build-pipeline/)介绍点击 Build & Test 或 Build & Upload 后的处理流程、首次构建时安装的工具、构建错误的查看方法，以及项目描述符设置。

### 输入与输出 [#io]

[网络通信](/wasm/networking/)介绍 `SendType`、批处理、预算和探测方法，[文件存储](/wasm/file-storage/)则说明各世界独立的文件及存储配额。

### 性能 [#performance]

[性能](/wasm/performance/)介绍调用游戏接口的开销，以及缓存、批处理和减少内存分配的方法。

### API 参考 [#api-reference]

从 [API 概览](/wasm/api/)进入参考文档。

| 页面 | 内容 |
| --- | --- |
| [绑定列表](/wasm/api/bindings-surface/) | 所有已绑定的 Unity 类型，并标注仅限世界使用的类型。 |
| [CVR API](/wasm/api/cvr-bindings/) | 所有 CVR API 调用及其支持的内容类型和访问规则。 |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | 本地玩家的移动与物理行为。 |
| [UnityEngine 绑定范围](/wasm/api/unity-surface/) | 哪些 Unity 成员已绑定，哪些成员仅限世界使用。 |
| [未开放的 API](/wasm/api/not-exposed/) | 沙箱中未开放的接口及其替代用法。 |

### 示例 [#examples]

[示例索引](/wasm/examples/)收录了 [avatar](/wasm/examples/avatar/)、[道具](/wasm/examples/prop/)和[世界](/wasm/examples/world/)各自的上下文包，以及 [UdonSharp 移植版](/wasm/examples/ports/)。其他创作者编写的脚本可在[社区示例](/wasm/community-examples/)中查阅。
