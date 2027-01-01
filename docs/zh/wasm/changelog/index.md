---
title: WASM CCK 更新日志
description: CVR WASM CCK 从首个测试预览版到 4.0.3-Preview.2-WASM 的完整版本记录，已与实际发布的安装包交叉核对。
tags: [wasm, changelog, history]
sourceHash: "a7d52193b82d"
---

本页记录了 CVR WASM CCK 在封闭测试分支发布的全部构建版本，涵盖 `Preview.N-WASM.M` 和 `Release-WASM.M` 系列，直至 `4.0.2 Preview.N` 和 `4.0.3` 系列（最新版本为 `4.0.3-Preview.2-WASM`）。4.0.2 Preview.3 重写了绑定层，导致此前构建的内容不再兼容，升级前先查看该版本的记录。

各条目收录开发者发布的更新日志，并在有记录时注明 Steam 构建 ID。Steam 分支密钥已隐去，分支名和构建 ID 均予以保留。标有 **[已核实]** 或 **[未公告]** 的内容来自安装包与开发者聊天公告的交叉核对。

## 版本 [#versions]

| 页面 | 涵盖版本 |
| --- | --- |
| [4.0.3 系列](./4-0-3.md) | 4.0.3-Preview.2-WASM（最新） |
| [4.0.2 系列](./4-0-2.md) | Preview.1 至 Preview.3-Wasm.44 |
| [4.0.1 系列](./4-0-1.md) | Release-WASM.35 至 Release-WASM.38 |
| [4.0.0 Release 系列](./4-0-0-release.md) | Release-WASM.28 至 Release-WASM.34 |
| [4.0.0 Preview 系列](./4-0-0-preview.md) | Preview.11.WASM.1 至 Preview.27-WASM.27 |

## 版本概览 [#at-a-glance]

| 版本 | 构建 ID | 主要变更 |
| --- | --- | --- |
| Preview.11.WASM.1 | 无 | 首次发布。自动下载 WASM 模块，支持通过 `[ExternallyVisible]` 调用 WASM 方法。 |
| Preview.11-WASM.2 | 无 | 修复本地测试和 Play Mode 测试，添加用于创建 WasmBehaviour 的菜单项。 |
| Preview.11-WASM.3 | 无 | Interactable 与 WASM 之间的方法调用可正常运行。 |
| Preview.11-WASM.4 | 20022802 | 合入 develop 分支的变更，修复 `WasmScriptingBridge` 初始化。 |
| Preview.11-WASM.5 | 20023329 | 接入 `OnBecameVisible/Invisible` 事件和 LocalPlayer 的 `GetPosition/GetRotation`。 |
| Preview.11-WASM.6 | 无 | 修复世界构建损坏光照贴图数据的问题。新增项目描述符，可能支持 Linux。 |
| Preview.12-WASM.8 | 无 | 发布 `CCKWasmProjectDescriptor` 组件，新增 WASM 详细构建日志开关。 |
| Preview.12-WASM.9 | 无 | 重新生成绑定层的连接代码。 |
| Preview.12-WASM.10 | (NAK 20249206) | LocalPlayer 的 `Get/Set` 属性，修复源代码生成器。 |
| Preview.12-WASM.12 | 无 | 新增传送门事件以及 `CustomRenderTexture`、`Texture2DArray` 和 `Texture3D` 的绑定。WasmBehaviour 初始化不再依赖反射。 |
| Preview.12-WASM.13 | 20599241 | 修复 `List<Object>` 和 `List<WasmBehaviour>` 的序列化。 |
| Preview.12-WASM.14 | 20599241 | **引入权限系统。** 将绑定异常转发到虚拟机，支持结构体序列化。 |
| Preview.12-WASM.15 | 无 | 除非设置 `UNITY_EDITOR_ATTRIBUTES` 编译符号，否则编辑器特性不会进入 WASM 模块。 |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` 支持 `Instantiate`、`AddComponent` 和 `GetComponent`。新增 CVR Input API 和 FileStorage 目录创建功能。 |
| Preview.13-WASM.17 | 20940079 | 修复 VR 输入和 FileStorage 文件空指针问题。 |
| Preview.13-WASM.18 | 21097861 | 新增 `GraphicsBuffer`、`GeometryUtility` 和 `CVRCamera` 绑定，以及按内容上下文区分的脚本编译符号。 |
| Preview.13-WASM.18.1 | 无 | 修复 Newtonsoft.Json 程序集冲突。 |
| Preview.16-WASM.18.1 | 无 | 修复 Unity 2022 各版本中的上传问题。 |
| Preview.16-WASM.19 | 无 | 新增 `Unity.Mathematics`，支持由多个 partial 声明组成的可序列化类型，脚本行为无需反射。 |
| Preview.16-WASM.20 | 无 | 修复通向 WasmBehaviour 的继承链，以及不使用反射时的 `Object.Instantiate`。 |
| Preview.16-WASM.20.1 | 无 | 修复游戏事件。 |
| Preview.16-WASM.20.2 | 无 | 修复所有 WasmBehaviour 事件。 |
| Preview.16-WASM.21 | 无 | 重写序列化机制，新增测试框架。支持 WasmBehaviour 上的 UnityEvent 序列化。 |
| Preview.22-WASM.22 | 22346714 | **新增 `WorldPermissions` API。** Username 和 UserId 受 User-Identity 权限限制。重写句柄管理机制，从 Fuel 改用 epoch 中断。 |
| Preview.27-WASM.23 | 22724834 | 新增道具的碰撞排除层 API。 |
| Preview.27-WASM.24 | 22727107 | 新增 `WasmUtils` API（查询上下文）。在 Unity 端记录绑定异常。 |
| Preview.27-WASM.25 | 22791065 | LocalPlayer 新增 `IgnoreCollision`、`SetHeadHiddenCamera` 和 `Respawn`。新增 WorldSettings API，移除无效的 FileStorage 权限存根。 |
| Preview.27-WASM.26 | 22792582 | LocalPlayer 新增 `SetPositionAndRotation` 和 `SignalDiscontinuity`。Networking 新增服务器时间相关方法。 |
| Preview.27-WASM.27 | 22810120 | **破坏性变更。** CVR API 的属性改成 `Get*()` 方法。`CVR.Avatar` 绑定可用。Username 不再需要 User-Identity 权限。 |
| Release-WASM.28 | 无 | **首个带 Release 标识的 WASM CCK。** 所有异常均封装为 `ScriptException`，附带源文件及行号、出错行预览，以及包含各堆栈帧的调用堆栈。运行时模块从 0.0.65 升至 0.0.66。 |
| Release-WASM.29 | 无 | 修复代码量较大的项目中异常处理失效的问题。运行时模块从 0.0.66 升至 0.0.67。 |
| Release-WASM.30 | 无 | 修复 Unity 数学类型无法正常使用的问题。运行时模块从 0.0.67 升至 0.0.68。 |
| Release-WASM.31 | 23402374 | **.28 之后首次变更绑定范围。** 添加 `JointSpring`、`WheelCollider`、`WheelFrictionCurve`、`WheelHit` 和 `RequireComponent` 特性的绑定。重写目标 Behaviour 属性的 Unity 事件重接机制。运行时模块从 0.0.68 升至 0.0.71。 |
| Release-WASM.32 | 无 | **CCK 基础版本从 4.0.0 升至 4.0.1。** 重写序列化器，正确处理 Unity 的假空值，并为引用增加 `.Value` 包装。新增预览版文件名生成机制（`PreviewNumber`）。修复 `CVRLineRendererHelper` 的 `[AddComponentMenu]` 标签。运行时模块从 0.0.71 升至 0.0.72。 |
| Release-WASM.33 | 无 | **热修复。** 序列化器遇到空值时由 `return` 改用 `continue`，修复列表在空元素处截断、造成存档数据损坏且不报错的问题。构建处理器提前将每个 `WasmBehaviour` 序列化一次并存入字典，供各目标复用。仅涉及 CCK 编辑器部分，运行时模块仍为 0.0.72。 |
| Release-WASM.34 | 无 | `AnimationCurve` 和 `Gradient` 引用在 `WasmBehaviour` 序列化后得以保留。运行时模块从 0.0.72 升至 0.0.73。 |
| Release-WASM.35 | 无 | 文件名中的版本改为 `4.0.1`。构建处理器在引用重映射完成前会保留原组件。修复 UnityEvent 字段索引。 |
| Release-WASM.36 | 无 | **破坏性变更（源代码）。** `LocalPlayer` 的移动相关成员迁至新的 `LocalPlayer.CharacterController` API（约 140 个成员）。运行时模块为 0.0.75。 |
| Release-WASM.38 | 无 | **破坏性变更（源代码）。** `BufferReaderWriter` 拆分为 `BufferReader` 和 `BufferWriter`，采用新的传输格式。网络预算增至原先的 4 倍。新增摄像机渲染回调，移除 `GetComponent(string)`。运行时模块为 0.0.81。 |
| 4.0.2 Preview.1 | 24425111 | CCK 升至 4.0.2，文件名以 `CCK_WASM_` 开头。新增 TMP 下拉菜单、输入框以及 UGUI 的 `Selectable`、`Slider`、`Toggle` 绑定。移除旧的 `LocalPlayer` 宿主函数。新增 `CVRContentPlacard`，加强 FileStorage 的防护。 |
| 4.0.2 Preview.2 | 25082814 | 仅涉及 CCK。世界构建不再要求 Force Text 序列化，可复制二进制场景的光照数据。 |
| 4.0.2 Preview.3 | 25084587 | **破坏性变更：重写绑定层。** 世界与道具改用各自的绑定接口，所有宿主函数改名，字符串采用 UTF-8，新增带版本号的句柄、计算时间预算及保护机制，并改用 CVR 自行构建的 Wasmtime 绑定。此前上传的内容必须重新构建。 |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **影响道具的破坏性变更。** `GameObject.AddComponent` 改为仅限世界使用。恢复 `RenderParams`（仅限世界）。修复带对象参数的 `TriggerScriptEvent`。运行时模块为 0.0.86。 |
| 4.0.3-Preview.2-WASM | 无记录 | CCK 升至 4.0.3，绑定无变更。新增面部追踪表情条目及其验证、Animator Update Mode 检查、新的 Parameter Stream 类型。WASM 构建错误处理更加严格，FileStorage 重写仅涉及 CCK 中的实现。运行时模块仍为 0.0.86。 |

所有 `Preview.27-WASM.2x` 版本均发布于 Steam 的 `feature_wasm` 分支，更早的版本发布时尚未统一到该分支。`Release-WASM.28` 首次在文件名中省去 `Preview.N` 前缀（`CCK_4.0.0_Release-WASM.28.unitypackage`），取消了预览版标识，不过当时底层 API 仍在设计阶段。自 Release-WASM.35 起，文件名采用版本号 `4.0.1`。4.0.2 系列恢复预览版命名，先采用 `CCK_WASM_4.0.2_Preview.N.unitypackage`，后改为 `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`。从 Release-WASM.34 开始，开发者未发布更新日志，因此这些条目完全根据安装包内容整理。归档中没有 `Release-WASM.37` 安装包。

## 未附新 CCK 安装包的客户端版本 [#client-builds-without-a-cck]

以下 `feature_wasm` 客户端构建在公告发布时没有新 CCK 安装包。CCK 一栏标明了预定搭配使用的安装包版本。

| 公告日期 | 构建 ID | CCK | 变更 |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | 精简 WasmVM 初始化日志，试验在 Wine 和 Proton 下从缓存加载模块。WasmBehaviour 实例化失败时仅禁用该脚本行为，整个虚拟机不会因此被禁用。 |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | 数组、列表、枚举及 WasmBehaviour 的序列化与 Unity 一致。WasmBehaviour 现须声明为 `partial` 并重新编译。 |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | 修复 `GetAllPlayers` 错误追加本地玩家的问题。 |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | 每次调用 `Object.Instantiate` 都会执行组件和 UnityEvent 筛选。 |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | 修复脚本上下文系统为数千个组件创建包装对象时速度严重下降的问题。 |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | 方法参数中的对象会接受作用域检查。 |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | 运行时通过构造函数或 `Object.Instantiate` 创建的 Unity 对象随内容一并销毁。当日发布的第二个版本将 `.materials` 和 `.mesh` 返回的对象也纳入这一机制。 |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | 支持按成员覆盖绑定权限，修复 Any 所有者上下文中的 `GetComponent` 绑定。只读的 `Transform` 和 `Camera` 绑定向 Any 作用域开放。 |
| 2026-05-15 | 23246067 | Release-WASM.30 | 与最新每夜构建同步。 |
| 2026-05-25 | 23391138 | Release-WASM.30 | 同步最新每夜构建，并加快虚拟机内对象到索引的映射。 |
| 2026-06-19 | 23814647 | Release-WASM.34 | 与最新稳定版同步。 |
| 2026-06-30 | 23975742 | Release-WASM.34 | 与最新稳定版同步。 |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | 与公开脚本分支同步。 |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | 使用 GS2 构建，因此无法和其他分支的玩家加入同一实例。 |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | 合入 develop 分支的最新改动（GS2）重新构建。启动时显示 Unity 启动画面。 |
| 2026-11-24 | 未公布 | 4.0.2 Preview.3-Wasm.44 | 为适配 GS2 同步 `public-scripting`。在 4.0.2 绑定层变更前构建的内容须重新构建。 |
| 2026-11-27 | 未公布 | 4.0.2 Preview.3-Wasm.44 | 同步最新每夜构建，并针对客户端升级到 Unity 6 时移除的接口临时提供 Unity 2022 WASM 绑定。 |

## Public-scripting 客户端版本 [#public-scripting-client-builds]

以下 `public-scripting` 客户端构建发布时没有新 CCK 安装包，也没有开发者公告，因此各条目记录的是游戏版本本身的变更。

### 2027-01-01 [#2027-01-01]

构建版本 27823568 的 WASM API 没有变化，仍使用 CCK 4.0.3-Preview.2-WASM。详见 [2026.6.1 音频修复](/releases/2026-6-0#hotfix-202661)。

### 2026-12-31 [#2026-12-31]

构建 27800895，搭配 CCK 4.0.3-Preview.2-WASM 使用。绑定无变更。如果客户端通过 Scripts 内容过滤设置屏蔽脚本，avatar 和道具中的 WASM 脚本现会被移除。获取 avatar 参考点的方法也会跟随远端玩家的 Lookalike。参见 [4.0.3 系列](./4-0-3.md#game-build-27800895)。

### 2026-12-20 [#2026-12-20]

构建 27542724，搭配 CCK 4.0.3-Preview.2-WASM 使用。`AudioSource.SetSpatializerFloat` 不再有绑定，`priority` 和 `spatialize` 的写入方法改为仅限世界使用。参见 [4.0.3 系列](./4-0-3.md#game-build-27542724)。

## 记录来源 [#notes]

**开发者公告**部分引用 CVR 封闭测试频道中的开发者公告，保留各版本发布时的原文。WASM CCK 没有官方的更新日志文件，这些公告是唯一按时间连续记录变更的资料。

**[已核实]**、**[未公告]** 和 **[更正]** 标记表示通过检查已发布的构建及当前游戏版本得到的内容，来源独立于开发者公告。如果公告与实际发布内容有出入，会注明差异并以实际发布内容为准。Steam 分支密钥已省略。保留分支名（`WASM`、`NAK`、`feature_wasm`）和构建 ID。

## 相关页面 [#related]

[API 约定](../api-conventions.md)介绍历次重构后形成的当前接口规则。[运行时架构](../architecture.md)介绍现有运行时的设计，[脚本验证器](../validator.mdx)可根据当前接口快照交互式检查脚本。
