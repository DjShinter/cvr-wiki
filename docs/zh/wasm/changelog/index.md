---
title: WASM CCK 更新日志
description: 记录 CVR WASM CCK 从首个测试预览版到 4.0.3-Preview.2-WASM 的完整历史，并与实际发布的安装包核对。
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

这里记录了封闭测试分支上发布的每个 CVR WASM CCK 构建版本，从 `Preview.N-WASM.M` 和 `Release-WASM.M` 到 `4.0.2 Preview.N` 和 `4.0.3` 系列（最新版为 `4.0.3-Preview.2-WASM`）。4.0.2 Preview.3 重写了绑定层，与之前构建的内容不兼容。升级前请先阅读该版本的条目。

各条目收录了开发者发布的更新说明，并在有记录时附上 Steam 构建 ID。Steam 分支密钥已省略，分支名称和构建 ID 均有保留。标有 **［已核实］** 或 **［未公告］** 的内容来自对安装包内容和开发者聊天消息的交叉核对。

## 版本

| 页面 | 涵盖版本 |
| --- | --- |
| [4.0.3 构建版本](./4-0-3.md) | 4.0.3-Preview.2-WASM（最新） |
| [4.0.2 构建版本](./4-0-2.md) | Preview.1 至 Preview.3-Wasm.44 |
| [4.0.1 构建版本](./4-0-1.md) | Release-WASM.35 至 Release-WASM.38 |
| [4.0.0 Release 构建版本](./4-0-0-release.md) | Release-WASM.28 至 Release-WASM.34 |
| [4.0.0 预览构建版本](./4-0-0-preview.md) | Preview.11.WASM.1 至 Preview.27-WASM.27 |

## 变更速览

| 版本 | 构建 ID | 主要变更 |
| --- | --- | --- |
| Preview.11.WASM.1 | 无 | 首次发布。自动下载 WASM 模块，并可通过 `[ExternallyVisible]` 调用 WASM 方法。 |
| Preview.11-WASM.2 | 无 | 修复本地测试和 Play Mode 测试，添加用于创建 WasmBehaviour 的菜单项。 |
| Preview.11-WASM.3 | 无 | Interactable 和 WASM 之间的方法调用可以正常运行了。 |
| Preview.11-WASM.4 | 20022802 | 同步 develop 分支的改动，修复 `WasmScriptingBridge` 的初始化。 |
| Preview.11-WASM.5 | 20023329 | 接入 `OnBecameVisible/Invisible` 事件，为 LocalPlayer 加入 `GetPosition/GetRotation`。 |
| Preview.11-WASM.6 | 无 | 修复构建世界会损坏光照贴图数据的问题。新增项目描述符，可能支持 Linux。 |
| Preview.12-WASM.8 | 无 | 加入 `CCKWasmProjectDescriptor` 组件，以及用于输出详细 WASM 构建日志的开关。 |
| Preview.12-WASM.9 | 无 | 重新生成绑定代码。 |
| Preview.12-WASM.10 | （NAK 20249206） | LocalPlayer 的 `Get/Set` 属性，修复源代码生成器。 |
| Preview.12-WASM.12 | 无 | 新增传送门事件，绑定 `CustomRenderTexture`、`Texture2DArray` 和 `Texture3D`。WasmBehaviour 无需反射即可初始化。 |
| Preview.12-WASM.13 | 20599241 | 修复 `List<Object>` 和 `List<WasmBehaviour>` 的序列化。 |
| Preview.12-WASM.14 | 20599241 | **引入权限系统。** 绑定异常会转发到虚拟机。支持结构体序列化。 |
| Preview.12-WASM.15 | 无 | 只有设置了 `UNITY_EDITOR_ATTRIBUTES` 编译常量，WASM 模块才会包含编辑器特性。 |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` 支持 `Instantiate`、`AddComponent` 和 `GetComponent`。新增 CVR 输入 API，支持创建 FileStorage 目录。 |
| Preview.13-WASM.17 | 20940079 | 修复 VR 输入，以及 FileStorage 的空文件指针问题。 |
| Preview.13-WASM.18 | 21097861 | 新增 `GraphicsBuffer`、`GeometryUtility` 和 `CVRCamera` 绑定。新增区分内容上下文的脚本编译常量。 |
| Preview.13-WASM.18.1 | 无 | 修复 Newtonsoft.Json 程序集冲突。 |
| Preview.16-WASM.18.1 | 无 | 修复 Unity 2022 各版本中的上传问题。 |
| Preview.16-WASM.19 | 无 | 加入 `Unity.Mathematics`。可序列化类型可分成多个 partial 声明。行为组件可在不使用反射的情况下运行。 |
| Preview.16-WASM.20 | 无 | 支持经由继承链派生自 WasmBehaviour 的类型，并修复 `Object.Instantiate` 在无反射模式下的问题。 |
| Preview.16-WASM.20.1 | 无 | 修复游戏事件。 |
| Preview.16-WASM.20.2 | 无 | 修复 WasmBehaviour 的所有事件。 |
| Preview.16-WASM.21 | 无 | 重做序列化并引入测试框架。支持序列化 WasmBehaviour 上的 UnityEvent。 |
| Preview.22-WASM.22 | 22346714 | **新增 `WorldPermissions` API。** Username 和 UserId 受用户身份权限控制。重做句柄管理，从指令计量（fuel）切换到 epoch 中断。 |
| Preview.27-WASM.23 | 22724834 | 新增道具的碰撞排除层 API。 |
| Preview.27-WASM.24 | 22727107 | 新增用于查询上下文的 `WasmUtils` API。Unity 端会记录绑定异常。 |
| Preview.27-WASM.25 | 22791065 | LocalPlayer 新增 `IgnoreCollision`、`SetHeadHiddenCamera` 和 `Respawn`。新增 WorldSettings API，移除未使用的 FileStorage 权限存根。 |
| Preview.27-WASM.26 | 22792582 | LocalPlayer 新增 `SetPositionAndRotation` 和 `SignalDiscontinuity`。Networking 新增查询服务器时间的方法。 |
| Preview.27-WASM.27 | 22810120 | **破坏性变更**　CVR API 的属性改为 `Get*()` 方法。`CVR.Avatar` 绑定启用。读取 Username 不再需要用户身份权限。 |
| Release-WASM.28 | 无 | **首个标为 Release 的 WASM CCK。** 所有异常都封装为 `ScriptException`，包含源文件和行号、出错行预览，以及各堆栈帧的调用信息。运行时模块从 0.0.65 升到 0.0.66。 |
| Release-WASM.29 | 无 | 修复代码量大的项目中异常处理失效的问题。运行时模块从 0.0.66 升到 0.0.67。 |
| Release-WASM.30 | 无 | 修复 Unity 数学类型。运行时模块从 0.0.67 升到 0.0.68。 |
| Release-WASM.31 | 23402374 | **.28 以来首次调整绑定范围。** 绑定 `JointSpring`、`WheelCollider`、`WheelFrictionCurve`、`WheelHit` 和 `RequireComponent` 特性。重做了 Unity 事件重新绑定，可处理目标 Behaviour 上的属性。运行时模块从 0.0.68 升到 0.0.71。 |
| Release-WASM.32 | 无 | **CCK 基础版本从 4.0.0 升到 4.0.1。** 重写序列化器，正确处理 Unity 的假空值，引用改用 `.Value` 包装。新增预览版文件名生成逻辑（`PreviewNumber`）。修复 `CVRLineRendererHelper` 的 `[AddComponentMenu]` 标签。运行时模块从 0.0.71 升到 0.0.72。 |
| Release-WASM.33 | 无 | **热修复。** 序列化器碰到空值时从 `return` 改为 `continue`，避免列表从空元素开始被截断，导致存档数据在没有报错的情况下损坏。构建处理器把每个 `WasmBehaviour` 预序列化一次并存入字典，无需在处理每个目标时就地序列化。改动仅限 CCK 编辑器，运行时模块仍为 0.0.72。 |
| Release-WASM.34 | 无 | `WasmBehaviour` 序列化后能保留 `AnimationCurve` 和 `Gradient` 引用。运行时模块从 0.0.72 升到 0.0.73。 |
| Release-WASM.35 | 无 | 文件名改用 `4.0.1`。构建处理器会保留原组件，直到引用重新映射完成。修复 UnityEvent 字段索引。 |
| Release-WASM.36 | 无 | **破坏性变更（源代码）**　`LocalPlayer` 的移动相关成员移到新的 `LocalPlayer.CharacterController` API（约 140 个成员）。运行时模块为 0.0.75。 |
| Release-WASM.38 | 无 | **破坏性变更（源代码）**　`BufferReaderWriter` 拆分为 `BufferReader` 和 `BufferWriter`，并使用新的传输格式。网络预算提高到原来的 4 倍。新增摄像机渲染回调，移除 `GetComponent(string)`。运行时模块为 0.0.81。 |
| 4.0.2 Preview.1 | 24425111 | CCK 升到 4.0.2，文件名以 `CCK_WASM_` 开头。新增 TMP 下拉菜单和输入框，以及 UGUI 的 `Selectable`、`Slider` 和 `Toggle` 绑定。移除旧的 `LocalPlayer` 宿主函数，新增 `CVRContentPlacard`，加强文件存储检查。 |
| 4.0.2 Preview.2 | 25082814 | 改动仅限 CCK。构建世界不再需要 Force Text 序列化，二进制场景也可以复制光照数据。 |
| 4.0.2 Preview.3 | 25084587 | **破坏性变更：重写绑定层。** 拆分世界和道具链接器，所有宿主函数改名，字符串使用 UTF-8，引入带版本号的句柄、计算预算和保护机制，并改用 CVR 自行构建的 Wasmtime 绑定。之前上传的内容必须重新构建。 |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **影响道具的破坏性变更**　`GameObject.AddComponent` 改为仅世界可用。`RenderParams` 恢复绑定（仅世界可用）。修复带对象参数的 `TriggerScriptEvent`。运行时模块为 0.0.86。 |
| 4.0.3-Preview.2-WASM | 无记录 | CCK 升到 4.0.3，绑定保持不变。新增面部追踪表情条目及验证、Animator Update Mode 检查和 Parameter Stream 类型，收紧 WASM 构建错误检查，并重写 CCK 端的文件存储。运行时模块仍为 0.0.86。 |

所有 `Preview.27-WASM.2x` 构建版本都在 Steam 的 `feature_wasm` 分支上发布。更早的版本发布时，测试尚未集中到这个分支。`Release-WASM.28` 首次从文件名中去掉 `Preview.N` 前缀（`CCK_4.0.0_Release-WASM.28.unitypackage`），不再标为预览版，当时底层 API 仍在设计中。从 Release-WASM.35 起，文件名使用 `4.0.1`。4.0.2 系列重新采用预览版命名，先是 `CCK_WASM_4.0.2_Preview.N.unitypackage`，随后是 `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`。从 Release-WASM.34 起，开发者未再发布更新日志，因此对应条目完全根据安装包内容整理。归档中没有 `Release-WASM.37` 安装包。

## 未随附 CCK 的客户端构建版本

以下 `feature_wasm` 客户端构建版本发布时没有提供新的 CCK 安装包。CCK 一列列出当时应搭配使用的版本。

| 公告日期 | 构建 ID | CCK | 变更 |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | 改善了 WasmVM 初始化日志。在 Wine 和 Proton 下试验从缓存加载模块。WasmBehaviour 实例化失败时只会禁用该行为组件，虚拟机可以继续运行。 |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | 支持序列化数组、列表、枚举和 WasmBehaviour，与 Unity 的行为一致。WasmBehaviour 现在必须声明为 `partial` 并重新编译。 |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | 修复 `GetAllPlayers` 错误追加本地玩家的问题。 |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | 每次调用 `Object.Instantiate` 时都会筛选组件和 UnityEvent。 |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | 修复脚本上下文系统封装数千个组件时性能严重下降的问题。 |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | 现在会检查作为方法参数传入的对象是否处于正确的作用域。 |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | 运行时通过构造函数或 `Object.Instantiate` 创建的 Unity 对象会随内容一起销毁。当天发布的第二个版本把 `.materials` 和 `.mesh` 的结果也纳入了清理范围。 |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | 支持按成员覆盖绑定权限。修复 Any 所有者上下文中的 `GetComponent` 绑定。只读的 `Transform` 和 `Camera` 绑定对 Any 作用域开放。 |
| 2026-05-15 | 23246067 | Release-WASM.30 | 同步到最新的每夜构建。 |
| 2026-05-25 | 23391138 | Release-WASM.30 | 同步到最新的每夜构建，并加快虚拟机按对象查找索引的速度。 |
| 2026-06-19 | 23814647 | Release-WASM.34 | 同步到最新稳定版。 |
| 2026-06-30 | 23975742 | Release-WASM.34 | 同步到最新稳定版。 |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | 同步了公开脚本分支。 |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | 使用 GS2 构建，无法加入其他分支玩家所在的实例。 |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | 用 develop 分支的最新改动（GS2）重新构建。启动时会显示 Unity 启动画面。 |
| 2026-11-24 | 未公布 | 4.0.2 Preview.3-Wasm.44 | 为适配 GS2，同步了 `public-scripting`。在 4.0.2 绑定层重写前构建的内容必须重新构建。 |
| 2026-11-27 | 未公布 | 4.0.2 Preview.3-Wasm.44 | 同步到最新的每夜构建。为客户端升级到 Unity 6 时移除的功能临时提供 Unity 2022 WASM 绑定。 |

## 说明

**开发者公告**部分引用了 CVR 封闭测试频道中的公告，按各构建版本发布时的内容收录。上游没有为 WASM CCK 提供官方更新日志文件，这些公告是唯一按时间顺序保存的记录。

**［已核实］**、**［未公告］**和**［更正］**标记的是通过检查已发布的安装包和当前游戏构建版本得出的结论。公告和实际发布的内容有出入时，以实际内容为准，并在条目中注明差异。这里省略了 Steam 分支密钥，保留了分支名称（`WASM`、`NAK`、`feature_wasm`）和构建 ID。

## 相关页面

[API 约定](../api-conventions.md)介绍历次重构后形成的接口规则，[运行时架构](../architecture.md)介绍现在的运行时设计，[验证器](../validator.mdx)可以按当前记录的绑定范围交互式检查脚本。
