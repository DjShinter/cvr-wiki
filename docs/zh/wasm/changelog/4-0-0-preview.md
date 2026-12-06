---
title: CCK 4.0.0 预览构建版本
description: WASM CCK 的预览构建版本，涵盖 4.0.0 Preview.11.WASM.1 至 Preview.27-WASM.27。
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

本页按发布时间从早到晚记录封闭测试期间的各个预览版，范围从首次提供 WASM 的构建版本到最后一个 `Preview.27` 构建版本。

## 4.0.0-Preview.11.WASM.1 [#400-preview11wasm1]

此版本是 WASM 封闭测试小组收到的首个构建版本。

**开发者公告**

新增的 `CVRDataStore` 组件没有开放脚本绑定，仅供模组开发者使用。`CVRParameterStream` 新增 `TimeSinceAFK`，`CVRInteractable` 新增 `DisplayGroupDetailPage`。构建面板加入了全景预览，并调整了传送门全景图的拍摄流程，以支持新的带深度信息的全景图。构建世界时，CCK 会跳过显存用量验证。

修复了 `CVRInteractable` 自动解决网络 ID 冲突时的问题。上传流程也有调整，服务器现在会逐个文件报告状态，新上传端点支持变量更新和部分上传。重构后的测试模式会先处理内容，再触发生命周期事件。此次还修复了 LTCGI 适配器与最新版 LTCGI 搭配使用时的报错。

**WASM**

修复了 Play Mode 下的测试问题。`CVRInteractable` 现在可以通过 `WasmBehaviour` 上的 `TriggerScriptEvent` 调用 WASM 方法，调用时须传入方法名，且目标方法必须带有 `[ExternallyVisible]` 特性。CCK 会自动将 WASM 模块下载并解压到 `%APPDATA%`，后续版本改用 `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`。

**［已核实］** 包内附带 Wasmtime 22.0.0（`Packages/Wasmtime.22.0.0/`），提供 Windows、Linux、macOS-x64 和 macOS-arm64 的原生库。

## 4.0.0-Preview.11-WASM.2 [#400-preview11-wasm2]

**开发者公告**

原场景卸载会导致世界无法在本地或 Play Mode 中测试，此版本修复了该问题。**WASM**　新增 `MenuItem`，可通过菜单从基础模板创建 `WasmBehaviour`。

## 4.0.0-Preview.11-WASM.3 [#400-preview11-wasm3]

**开发者公告**

**WASM**　更新后的模块支持通过 Interactable 调用 WASM 方法。

## 4.0.0-Preview.11-WASM.4 [#400-preview11-wasm4]

WASM 分支的构建 ID 为 **20022802**。

**开发者公告**

将 `EnvConfig` 推迟到稍后初始化，避免编辑器启动期间切换构建目标时崩溃。**WASM**　尝试修复构建世界时 WASM 初始化异常的问题，涉及本地测试和常规上传两种情况。

**［已核实］** 已恢复 `WasmScriptingBridge` 的初始化，后续的事件处理代码会引用该桥接层。

## 4.0.0-Preview.11-WASM.5 [#400-preview11-wasm5]

WASM 分支的构建 ID 为 **20023329**。

**开发者公告**

接入 `OnBecameVisible` 和 `OnBecameInvisible` 两个事件，并新增 `LocalPlayer.GetPosition()` 和 `GetRotation()`。

## 4.0.0-Preview.11-WASM.6 [#400-preview11-wasm6]

**开发者公告**

修复了构建世界时损坏目标场景光照贴图数据的问题。**WASM**　新增项目描述符组件。此版本可能已支持 Linux，尚未测试。

## 4.0.0-Preview.12-WASM.8 [#400-preview12-wasm8]

据存档记录，WASM.7 未公开发布，因此版本号直接跳至 WASM.8。

**开发者公告**

**WASM**　修复了 `CCKWasmProjectDescriptor`。将该组件添加到内容根对象后，即可启用或关闭调试、指定必须纳入编译的脚本、设置项目编译常量，或改用外部项目目录。这一版还修复了若干 Linux 兼容问题，并新增 Verbose Wasm Build 选项。

## 4.0.0-Preview.12-WASM.9 [#400-preview12-wasm9]

**开发者公告**

**WASM**　使用修复后的 `WasmBinder` 重新生成绑定代码，同时更新模块版本。

## 4.0.0-Preview.12-WASM.10 [#400-preview12-wasm10]

此版本临时使用 NAK 分支，构建 ID 为 **20249206**。

**开发者公告**

新增 `LocalPlayer.Get/SetVelocity` 接口，以及 `LocalPlayer.Get/Set` 的位置、旋转和速度属性。

修复了生成序列化代码时的多个问题。声明在命名空间中的 `WasmBehaviour` 和实例自动实现属性现在都能正确处理，生成的影子类中出现“无法序列化的类型”而导致 AssetBundle 构建失败的问题也已修复。

**［背景］** WASM 分支的构建配置出现回归，此版本因此临时改从 `NAK` 分支发布。

## 4.0.0-Preview.12-WASM.12 [#400-preview12-wasm12]

版本号跳过 WASM.11。

**开发者公告**

这一版新增 `OnPortalCreated(Portal portal)` 和 `OnPortalDestroyed(Portal portal)` 两个事件，并为 `CustomRenderTexture`、`Texture2DArray` 和 `Texture3D` 提供了绑定。

重做 WasmBehaviour 的初始化、反序列化和方法调用后，**这些操作在 WASM 模块内已不再依赖反射**。如仍需使用反射，可在项目描述符中启用新增的 `Enable Reflection` 选项。

## 4.0.0-Preview.12-WASM.13 [#400-preview12-wasm13]

WASM 分支的构建 ID 为 **20599241**。

**开发者公告**

现在可以正确序列化 `List<Object>` 和 `List<WasmBehaviour>`。

## 4.0.0-Preview.12-WASM.14 [#400-preview12-wasm14]

WASM 分支沿用上一版本的构建 ID **20599241**。

**开发者公告**

**引入权限系统。** 部分原有行为被有意禁用，例如道具和 avatar 脚本中的 `Instantiate` 调用。其余行为变化大多出乎预期，因为当时的默认权限还未覆盖所有绑定的需求。

绑定抛出的异常现在会转发给 WASM 模块，由模块抛出，虚拟机不会因此终止。此次还补上了此前遗漏的结构体序列化支持，并解决了 `[SerializeField]` 特性无法正常工作的问题。

## 4.0.0-Preview.12-WASM.15 [#400-preview12-wasm15]

**开发者公告**

修复了 `sbyte` 无法序列化的问题。从此版本起，Unity 编辑器专用特性（`ColorUsage`、`HideInInspector`、`Property`、`Space`、`Tooltip`、`Header`）只有在定义了 `UNITY_EDITOR_ATTRIBUTES` 时才会纳入构建后的 WASM 模块。

## 4.0.0-Preview.13-WASM.16 [#400-preview13-wasm16]

WASM 分支的构建 ID 为 **20913710**。

**开发者公告**

调整了 `Instantiate`、`AddComponent` 和 `GetComponent` 处理 `WasmBehaviour` 的方式，并修复了 `GetComponent` 返回对象的实际类型与查找到的组件类型不符的问题。

**新增 `CVRInput` API。** WASM 现在有独立的输入模块，世界脚本和本地 avatar 上的脚本均可设置输入。`FileStorage` 未创建工作目录的问题也已修复。

## 4.0.0-Preview.13-WASM.17 [#400-preview13-wasm17]

WASM 分支的构建 ID 为 **20940079**。

**开发者公告**

WASM 输入模块现在可以正常处理 VR 输入，`FileStorage` 返回的文件带有空指针的问题也已修复。

## 4.0.0-Preview.13-WASM.18 [#400-preview13-wasm18]

WASM 分支的构建 ID 为 **21097861**。

**开发者公告**

修复了计算着色器依赖的 `GraphicsBuffer` 绑定，并加入 `GeometryUtility` 和 `CVRCamera` 的绑定。此次还增加了编译常量 `CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`，分别对应 avatar、道具和世界的脚本运行上下文。

## 4.0.0-Preview.13-WASM.18.1 [#400-preview13-wasm181]

**开发者公告**

修复了 CCK 随附的 `Newtonsoft.Json` 程序集与其他 `Newtonsoft.Json` 程序集之间的冲突。

## 4.0.0-Preview.16-WASM.18.1 [#400-preview16-wasm181]

**开发者公告**

修复了 Unity 2022 各版本中出现的上传问题。

## 4.0.0-Preview.16-WASM.19 [#400-preview16-wasm19]

**开发者公告**

WASM 模块加入了 `Unity.Mathematics`，也解决了可序列化类型包含多个分部声明时模块无法运行的问题。原先必须启用反射才能执行的几条运行时代码路径也不再有这一限制。

## 4.0.0-Preview.16-WASM.20 [#400-preview16-wasm20]

**开发者公告**

现在，间接继承自 `WasmBehaviour` 的脚本行为也能正常运行，`Object.Instantiate` 也得到相应修复，可在未启用反射时调用。

## 4.0.0-Preview.16-WASM.20.1 [#400-preview16-wasm201]

**开发者公告**

游戏事件已恢复正常。

## 4.0.0-Preview.16-WASM.20.2 [#400-preview16-wasm202]

**开发者公告**

此次修复涵盖了 `WasmBehaviour` 的全部事件，这些事件此前均无法正常工作。

## 4.0.0-Preview.16-WASM.21 [#400-preview16-wasm21]

**开发者公告**

重做序列化逻辑，并加入测试框架以便发现回归。`WasmBehaviour` 现在支持序列化 `UnityEvent`，这类事件**仅供项目自身的代码使用**，主要用于制作可拖放的预制件，方便未使用 WASM 的创作者接入。此次还修复了 `GetComponent` 相关方法在未启用反射时无法运行的问题。

## 4.0.0-Preview.22-WASM.22 [#400-preview22-wasm22]

WASM 分支的构建 ID 为 **22346714**。

**开发者公告**

加入了 `ISerializableCallbackReceiver` 的 OnBeforeSerialize 和 OnAfterDeserialize 事件。

**新增 `WorldPermissions` API。** 脚本可以查询当前权限，并在每次会话中申请更改一次。WasmBehaviour 也新增了 `OnWorldPermissionsChanged` 事件。**读取 `UserId` 和 `Username` 需要 User Identity 权限。** 文件存储受 File Storage、Read Raw Files 和 File Storage Limit 三项权限控制，世界的文件存储目录已迁至 `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`。新增的 World Permissions 界面可通过 World Details 菜单下的 Permissions 打开。世界可以调用 `WorldPermissions.RequestPermissions(...)` 弹出授权请求，每次会话限一次。

联网玩家的识别依据由玩家 GUID 的哈希值改为 DarkRift 客户端 ID，WASM 访问管理器的句柄管理也已重做。**虚拟机改用 Wasmtime 的 epoch 中断来限制执行**，取代此前的燃料机制以改善性能。此次还简化了序列化实现，并移除了魔法数字。

## 4.0.0-Preview.27-WASM.23 [#400-preview27-wasm23]

此版本来自 `feature_wasm` 分支，构建 ID 为 **22724834**。

**开发者公告**

世界脚本现在可以调用 **Prop** 的三个新接口，分别是 `SetCollisionExcludeLayers(LayerMask mask)`、`GetCollisionExcludeLayers()` 和 `ResetCollisionExcludeLayers()`。avatar 也已实现这些接口，但当时的绑定还不能正常使用。

## 4.0.0-Preview.27-WASM.24 [#400-preview27-wasm24]

此版本来自 `feature_wasm` 分支，构建 ID 为 **22727107**。

**开发者公告**

新增的 **`WasmUtils` API** 提供以下方法。

| 签名 |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

绑定抛出异常时，Unity 端会在日志中注明绑定类，因此无需在模块内为每个调用都加上 try/catch。

## 4.0.0-Preview.27-WASM.25 [#400-preview27-wasm25]

此版本来自 `feature_wasm` 分支，构建 ID 为 **22791065**。

**开发者公告**

**LocalPlayer** 新增以下仅供世界脚本调用的成员。

| 成员 | 说明 |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | 对传入的碰撞体与玩家的每个碰撞体分别调用 `Physics.IgnoreCollision`。 |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | 指定摄像机触发 `OnPreCull` 时，头部隐藏系统会将本地玩家的头部隐藏。 |
| `Respawn()` | 无补充说明 |

新增的 **WorldSettings** API 仅供世界脚本使用，其中 `SetPropVisibility(bool)` 和 `SetPlayerVisibility(bool)` 的效果分别与 `CVRWorld.SetPlayerPropVisibility` 和 `SetPlayerRemotePlayerVisibility` 相同。此次还从 `FileStorage` 中移除了已无实际用途的 `CanUseFileStorage` 和 `RequestUseFileStorage` 存根。

**［已核实］** 当前 CCK 的 `FileStorage` 适配层已移除 `CanUseFileStorage` 和 `RequestUseFileStorage`。调用 `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` 申请权限，在 `OnWorldPermissionsChanged` 中检查 `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`，仅在获准后使用文件存储。

## 4.0.0-Preview.27-WASM.26 [#400-preview27-wasm26]

此版本来自 `feature_wasm` 分支，构建 ID 为 **22792582**。

**开发者公告**

| API | 成员 | 说明 |
| --- | --- | --- |
| **LocalPlayer**（仅限世界） | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | 相较于连续调用 `SetPosition` 和 `SetRotation`，此方法效率更高，结果也更可预测。传入 `updateGround = true` 即可重新计算玩家附着于地面或平台的状态。 |
| **LocalPlayer**（仅限世界） | `SignalDiscontinuity()` | 移动玩家后调用，让 avatar 的动态组件和远端客户端对该玩家的插值都跳过中间的移动过程。这样，本地和远端客户端看到的玩家都会直接出现在新位置。 |
| **Networking** | `long GetServerStartTime()` | 服务器启动时刻对应的 Unix 时间戳，单位为毫秒。 |
| **Networking** | `long GetServerUptime()` | 自服务器启动以来经过的时间，单位为毫秒。 |

## 4.0.0-Preview.27-WASM.27 [#400-preview27-wasm27]

此版本来自 `feature_wasm` 分支，构建 ID 为 **22810120**。

> *“此版本包含多项影响现有 API 兼容性的变更。如前所述，目前仍处于设计和开发的初期，这类变更会较为频繁。API 变更后，通常需要相应调整代码并重新编译。”*

**破坏性变更。** 原有属性改为 `Get*()` 方法，团队表示，这么做是为了让数据封送的开销更直观。新约定仅适用于 CVR 提供的 API，UnityEngine 和其他库仍各自沿用原有写法。团队还在讨论是否为所有 CVR API 名称统一加上 `Api` 后缀（如 `PlayerApi`、`AvatarApi`、`PropApi`、`PortalApi`、`CloneApi`），以免与 `UnityEngine.Avatar` 和 `CVRAvatar` 组件产生命名冲突。

**Prop 接口调整**

| 旧接口 | 新接口 |
| --- | --- |
| `Spawner` 属性 | `GetSpawner()` |
| `RootObject` 属性 | `GetRootObject()` |
| `RootTransform` 属性 | `GetRootTransform()` |
| `Name` 属性 | `GetName()` |
| `ContentId` 属性 | `GetContentId()` |

**Player 接口调整**

| 旧接口 | 新接口 |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Avatar 接口调整**

| 旧接口 | 新接口 |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

**Avatar** 这一版也增加了 `SetCollisionExcludeLayers(LayerMask)`、`GetCollisionExcludeLayers()` 和 `ResetCollisionExcludeLayers()`。

`CVR.Avatar` API 及其绑定现已可用，例如 `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`。此次还修复了访问管理器调整句柄管理后导致生命周期检查失效的问题。**User Identity 世界权限不再限制对 `Username` 的访问**，因此 `GetUsername()` 无需 `AccessUserIdentity`，而 `GetUserId()` 仍需该权限。Avatar、Prop 和 Player 绑定现在也会对跨边界传递的异常进行处理，绑定抛出异常时，错误日志会注明相应的绑定类。
