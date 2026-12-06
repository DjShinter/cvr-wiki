---
title: WASM CCK 更新日志
description: CVR WASM CCK 从首个测试预览版到 4.0.3-Preview.2-WASM 的完整版本记录，已与实际发布的安装包核对。
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

本页收录封闭测试分支发布的全部 CVR WASM CCK 构建版本，涵盖 `Preview.N-WASM.M`、`Release-WASM.M`、`4.0.2 Preview.N` 和 `4.0.3` 系列，最新版本为 `4.0.3-Preview.2-WASM`。4.0.2 Preview.3 重写了绑定层，与此前构建的内容不兼容，升级前应先查阅该版本的条目。

各条目收录开发者发布的更新说明，有记录时也会附上 Steam 构建 ID。记录保留分支名称和构建 ID，省略 Steam 分支密钥。标有 **［已核实］** 或 **［未公告］** 的说明来自对安装包内容和开发者在聊天频道所发公告的核对。

## 版本索引 [#versions]

| 版本说明 | 版本范围 |
| --- | --- |
| [4.0.3 构建版本](./4-0-3.md) | 4.0.3-Preview.2-WASM（最新版） |
| [4.0.2 构建版本](./4-0-2.md) | Preview.1 至 Preview.3-Wasm.44 |
| [4.0.1 构建版本](./4-0-1.md) | Release-WASM.35 至 Release-WASM.38 |
| [4.0.0 Release 构建版本](./4-0-0-release.md) | Release-WASM.28 至 Release-WASM.34 |
| [4.0.0 预览版](./4-0-0-preview.md) | Preview.11.WASM.1 至 Preview.27-WASM.27 |

## 主要变更一览 [#at-a-glance]

| 版本 | 构建 ID | 主要变更 |
| --- | --- | --- |
| Preview.11.WASM.1 | 无 | 首个发布版本，支持自动下载 WASM 模块，并可通过 `[ExternallyVisible]` 调用 WASM 方法。 |
| Preview.11-WASM.2 | 无 | 修复本地测试与 Play Mode 测试中的问题，并新增用于创建 WasmBehaviour 的菜单项。 |
| Preview.11-WASM.3 | 无 | Interactable 与 WASM 之间的双向方法调用现可正常工作。 |
| Preview.11-WASM.4 | 20022802 | 合入 develop 分支的改动，并修复 `WasmScriptingBridge` 的初始化问题。 |
| Preview.11-WASM.5 | 20023329 | 接入 `OnBecameVisible/Invisible` 事件，同时为 LocalPlayer 新增 `GetPosition/GetRotation`。 |
| Preview.11-WASM.6 | 无 | 修复世界构建时光照贴图数据损坏的问题，并加入项目描述符。此版本可能支持 Linux。 |
| Preview.12-WASM.8 | 无 | 随包提供 `CCKWasmProjectDescriptor` 组件，并增加 WASM 构建详细日志开关。 |
| Preview.12-WASM.9 | 无 | 重新生成绑定层代码。 |
| Preview.12-WASM.10 | （NAK 20249206） | 为 LocalPlayer 增加 `Get/Set` 属性，同时修复源代码生成器。 |
| Preview.12-WASM.12 | 无 | 加入传送门事件及 `CustomRenderTexture`、`Texture2DArray` 和 `Texture3D` 的绑定。WasmBehaviour 初始化时无需使用反射。 |
| Preview.12-WASM.13 | 20599241 | 修正 `List<Object>` 和 `List<WasmBehaviour>` 的序列化行为。 |
| Preview.12-WASM.14 | 20599241 | **引入权限系统。** 此版本会将绑定异常转发给虚拟机，并支持结构体序列化。 |
| Preview.12-WASM.15 | 无 | WASM 模块默认省略编辑器特性，只有定义 `UNITY_EDITOR_ATTRIBUTES` 编译常量后才会包含这些特性。 |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` 支持 `Instantiate`、`AddComponent` 和 `GetComponent`，同时加入 CVR 输入 API 和 FileStorage 目录创建功能。 |
| Preview.13-WASM.17 | 20940079 | 修复 VR 输入问题和 FileStorage 的空文件指针问题。 |
| Preview.13-WASM.18 | 21097861 | 加入 `GraphicsBuffer`、`GeometryUtility` 和 `CVRCamera` 的绑定，并为脚本提供区分内容上下文的编译常量。 |
| Preview.13-WASM.18.1 | 无 | 解决 Newtonsoft.Json 程序集冲突。 |
| Preview.16-WASM.18.1 | 无 | 修正 Unity 2022 各版本中的上传问题。 |
| Preview.16-WASM.19 | 无 | 加入 `Unity.Mathematics`，支持拆成多个 partial 声明的可序列化类型，脚本行为也可在不使用反射的情况下运行。 |
| Preview.16-WASM.20 | 无 | 支持通过多级继承派生自 WasmBehaviour 的类型，并修复 `Object.Instantiate` 在不使用反射时的问题。 |
| Preview.16-WASM.20.1 | 无 | 修复游戏事件相关问题。 |
| Preview.16-WASM.20.2 | 无 | 修复 WasmBehaviour 上所有事件的处理。 |
| Preview.16-WASM.21 | 无 | 重写序列化逻辑并加入测试框架，同时支持序列化 WasmBehaviour 上的 UnityEvent。 |
| Preview.22-WASM.22 | 22346714 | **新增 `WorldPermissions` API。** 读取 Username 和 UserId 受用户身份权限控制。此版本也重写了句柄管理逻辑，并从指令计量（fuel）改用 epoch 中断。 |
| Preview.27-WASM.23 | 22724834 | 新增用于设置道具碰撞排除层的 API。 |
| Preview.27-WASM.24 | 22727107 | 新增 `WasmUtils` API 以查询上下文，绑定异常也会记入 Unity 端的日志。 |
| Preview.27-WASM.25 | 22791065 | 为 LocalPlayer 新增 `IgnoreCollision`、`SetHeadHiddenCamera` 和 `Respawn`，加入 WorldSettings API，并移除闲置的 FileStorage 权限存根。 |
| Preview.27-WASM.26 | 22792582 | 为 LocalPlayer 加入 `SetPositionAndRotation` 和 `SignalDiscontinuity`，为 Networking 加入查询服务器时间的方法。 |
| Preview.27-WASM.27 | 22810120 | **破坏性变更。** CVR API 改用 `Get*()` 方法读取原先通过属性提供的值。此版本启用了 `CVR.Avatar` 绑定，读取 Username 也无需再取得用户身份权限。 |
| Release-WASM.28 | 无 | **首个标为 Release 的 WASM CCK。** 所有异常都会封装为 `ScriptException`，其中包含源文件和行号、出错行预览，以及按堆栈帧列出的调用信息。运行时模块由 0.0.65 升至 0.0.66。 |
| Release-WASM.29 | 无 | 修复项目代码量较大时异常处理失效的问题，运行时模块由 0.0.66 升至 0.0.67。 |
| Release-WASM.30 | 无 | 修复 Unity 数学类型无法正常使用的问题，运行时模块由 0.0.67 升至 0.0.68。 |
| Release-WASM.31 | 23402374 | **Release-WASM.28 以来首次调整绑定范围。** 新增 `JointSpring`、`WheelCollider`、`WheelFrictionCurve`、`WheelHit` 以及 `RequireComponent` 特性的绑定，并重写了 Unity 事件重新绑定逻辑，以处理目标 Behaviour 上的属性。运行时模块由 0.0.68 升至 0.0.71。 |
| Release-WASM.32 | 无 | **CCK 基础版本由 4.0.0 升至 4.0.1。** 重写后的序列化器能正确处理 Unity 的假空值，并用 `.Value` 封装引用。此外还新增了按 `PreviewNumber` 生成预览版文件名的逻辑，修正了 `CVRLineRendererHelper` 的 `[AddComponentMenu]` 标签。运行时模块由 0.0.71 升至 0.0.72。 |
| Release-WASM.33 | 无 | **热修复。** 序列化器遇到空值时，由 `return` 改用 `continue`，避免列表在空元素处截断，造成存档数据损坏却不报错。构建处理器会将每个 `WasmBehaviour` 预序列化一次并存入字典，以便各个构建目标复用结果。此次改动仅涉及 CCK 编辑器，运行时模块仍为 0.0.72。 |
| Release-WASM.34 | 无 | 序列化 `WasmBehaviour` 时会保留 `AnimationCurve` 和 `Gradient` 的引用，运行时模块由 0.0.72 升至 0.0.73。 |
| Release-WASM.35 | 无 | 安装包文件名改用 `4.0.1`。构建处理器会保留原组件，直到完成引用重映射。此外还修正了 UnityEvent 字段索引。 |
| Release-WASM.36 | 无 | **影响源代码的破坏性变更。** `LocalPlayer` 中负责移动的成员迁入新的 `LocalPlayer.CharacterController` API，该 API 约有 140 个成员。运行时模块为 0.0.75。 |
| Release-WASM.38 | 无 | **影响源代码的破坏性变更。** `BufferReaderWriter` 拆为 `BufferReader` 和 `BufferWriter`，并改用新的传输格式。网络预算增至原来的 4 倍，同时新增摄像机渲染回调，移除 `GetComponent(string)`。运行时模块为 0.0.81。 |
| 4.0.2 Preview.1 | 24425111 | CCK 升至 4.0.2，安装包文件名以 `CCK_WASM_` 开头。新增 TMP 下拉菜单和输入框以及 UGUI 的 `Selectable`、`Slider` 和 `Toggle` 的绑定，移除旧的 `LocalPlayer` 宿主函数。此版本也加入了 `CVRContentPlacard`，并加强了文件存储检查。 |
| 4.0.2 Preview.2 | 25082814 | 改动仅涉及 CCK。构建世界时不再强制使用 Force Text 序列化，二进制场景也支持复制光照数据。 |
| 4.0.2 Preview.3 | 25084587 | **破坏性变更。** 重写绑定层后，世界和道具使用各自的链接器，所有宿主函数均已改名，跨边界传递的字符串改用 UTF-8。此版本还加入了带版本号的句柄、计算预算和保护机制，并改用 CVR 自行构建的 Wasmtime 绑定。此前上传的内容必须重新构建。 |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **影响道具的破坏性变更。** `GameObject.AddComponent` 仅向世界脚本开放，恢复绑定的 `RenderParams` 也仅供世界使用。此版本还修复了带对象参数的 `TriggerScriptEvent`，运行时模块为 0.0.86。 |
| 4.0.3-Preview.2-WASM | 无记录 | CCK 升至 4.0.3，绑定与运行时模块均未变更，后者仍为 0.0.86。面部追踪新增表情条目和相应验证，同时加入 Animator Update Mode 检查和新的 Parameter Stream 类型。WASM 构建的错误检查更严格，文件存储重写仅涉及 CCK。 |

所有 `Preview.27-WASM.2x` 构建版本都在 Steam 的 `feature_wasm` 分支发布，更早的版本发布时尚未统一使用该分支。`Release-WASM.28` 首次省去文件名中的 `Preview.N` 前缀，采用 `CCK_4.0.0_Release-WASM.28.unitypackage` 这一文件名，取消了预览版标识，不过当时底层 API 仍在设计中。自 Release-WASM.35 起，文件名中的 CCK 版本改为 `4.0.1`。4.0.2 系列重新采用预览版命名，先用 `CCK_WASM_4.0.2_Preview.N.unitypackage`，随后改为 `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`。从 Release-WASM.34 起，开发者未再发布更新日志，因此对应条目均根据安装包内容整理。归档中没有 `Release-WASM.37` 安装包。

## 未附新 CCK 安装包的客户端版本 [#client-builds-without-a-cck]

以下是 `feature_wasm` 分支发布时未提供新 CCK 安装包的客户端构建版本。CCK 一栏注明了各构建原定搭配使用的安装包。

| 公告日期 | 构建 ID | CCK | 主要变更 |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | 精简 WasmVM 初始化日志，并在 Wine 和 Proton 下试验从缓存加载模块。WasmBehaviour 实例化失败时，只禁用相应的脚本行为，虚拟机仍会运行。 |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | 与 Unity 一样支持序列化数组、列表、枚举和 WasmBehaviour。WasmBehaviour 须声明为 `partial` 并重新编译。 |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | 修正 `GetAllPlayers` 错误地将本地玩家追加到结果中的问题。 |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | 组件和 UnityEvent 筛选会在每次调用 `Object.Instantiate` 时执行。 |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | 修复脚本上下文系统在为数千个组件创建包装对象时严重拖慢运行的问题。 |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | 方法收到对象参数时，会检查该对象是否处于正确的作用域。 |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | 运行时经构造函数或 `Object.Instantiate` 创建的 Unity 对象会随内容一起销毁。当日第二个构建版本也将 `.materials` 和 `.mesh` 返回的对象纳入这一清理流程。 |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | 可针对单个成员覆盖绑定权限，并修复了 Any 所有者上下文中的 `GetComponent` 绑定。只读的 `Transform` 和 `Camera` 绑定现已向 Any 作用域开放。 |
| 2026-05-15 | 23246067 | Release-WASM.30 | 与最新的每夜构建保持同步。 |
| 2026-05-25 | 23391138 | Release-WASM.30 | 同步最新的每夜构建，并加快虚拟机按对象查找索引的速度。 |
| 2026-06-19 | 23814647 | Release-WASM.34 | 与最新稳定版保持同步。 |
| 2026-06-30 | 23975742 | Release-WASM.34 | 与最新稳定版保持同步。 |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | 与公开脚本分支同步。 |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | 此版本使用 GS2 构建，因此无法与其他分支的玩家加入同一实例。 |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | 根据 develop 分支的最新改动（GS2）重新构建，启动时会显示 Unity 启动画面。 |
| 2026-11-24 | 未公布 | 4.0.2 Preview.3-Wasm.44 | 为适配 GS2 而同步了 `public-scripting`。在 4.0.2 重写绑定层之前构建的内容，均须重新构建。 |
| 2026-11-27 | 未公布 | 4.0.2 Preview.3-Wasm.44 | 同步最新的每夜构建，并为客户端升级到 Unity 6 时移除的接口临时补上 Unity 2022 的 WASM 绑定。 |

## 记录来源 [#notes]

标为**开发者公告**的段落引用 CVR 封闭测试频道的原始公告，保留各构建版本发布时的表述。WASM CCK 没有上游官方更新日志文件，这些公告是唯一按时间顺序留下的变更记录。

**［已核实］**、**［未公告］**和**［更正］**均标明据已发布的安装包和当前游戏版本查证得出的内容。公告与实际发布内容有出入时，条目会注明差异，并以实际发布的内容为准。记录保留分支名称（`WASM`、`NAK`、`feature_wasm`）和构建 ID，省略 Steam 分支密钥。

## 相关页面 [#related]

[API 约定](../api-conventions.md)说明历次重构后采用的接口规则，[运行时架构](../architecture.md)介绍当前的运行时设计，也可通过[脚本验证器](../validator.mdx)按当前记录的绑定范围交互式检查脚本。
