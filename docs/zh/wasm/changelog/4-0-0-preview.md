---
title: 4.0.0 预览构建版本
description: WASM CCK 的构建版本，从 4.0.0 Preview.11.WASM.1 到 Preview.27-WASM.27。
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

这里记录封闭测试期间的预览构建版本，从首次提供 WASM 的版本到最后一个 `Preview.27` 构建版本。条目按发布时间排列，最新的在最后。

## 4.0.0-Preview.11.WASM.1

这是交给 WASM 封闭测试小组的首个构建版本。

**开发者公告**

新增 `CVRDataStore` 组件。它没有对脚本开放绑定，仅供模组开发者使用。`CVRParameterStream` 新增 `TimeSinceAFK`，`CVRInteractable` 新增 `DisplayGroupDetailPage`。构建面板新增全景预览，并重做了传送门的截图流程，以支持带深度信息的全景图。构建世界时会跳过显存用量验证。

修复了 `CVRInteractable` 的网络 ID 冲突自动修复功能。上传流程有所调整，服务器会逐文件报告状态，新的上传端点支持更新变量和部分上传。重构了测试模式，现在会在触发生命周期事件之前处理内容。修复了 LTCGI 适配器在使用最新版 LTCGI 时出错的问题。

**WASM**

修复了 Play Mode 下的测试。`CVRInteractable` 可以调用 WASM 中的方法。以你的 `WasmBehaviour` 为目标调用 `TriggerScriptEvent`，并传入方法名。目标方法必须带有 `[ExternallyVisible]` 特性。WASM 模块现在会自动下载并解压到 `%APPDATA%`（后续版本改为 `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`）。

**［已核实］** 随包提供 Wasmtime 22.0.0（`Packages/Wasmtime.22.0.0/`），包含 Windows、Linux、macOS-x64 和 macOS-arm64 的原生库。

## 4.0.0-Preview.11-WASM.2

**开发者公告**

修复了原场景被卸载后，世界既无法在本地测试，也无法在 Play Mode 测试的问题。**WASM** 新增了一个 `MenuItem`，可以用基础模板创建 `WasmBehaviour`。

## 4.0.0-Preview.11-WASM.3

**开发者公告**

**WASM** 更新模块，修复了 Interactable 无法正常使用的问题。

## 4.0.0-Preview.11-WASM.4

分支为 WASM，构建 ID 为 **20022802**。

**开发者公告**

推迟 `EnvConfig` 的初始化，避免编辑器启动时因切换构建目标而崩溃。**WASM** 尝试修复世界构建版本无法正确初始化 WASM 的问题，涉及本地测试和常规上传。

**［已核实］** 恢复了 `WasmScriptingBridge` 的初始化，后续处理事件的代码会用到它。

## 4.0.0-Preview.11-WASM.5

分支为 WASM，构建 ID 为 **20023329**。

**开发者公告**

接入了 `OnBecameVisible` 和 `OnBecameInvisible`。新增 `LocalPlayer.GetPosition()` 和 `GetRotation()`。

## 4.0.0-Preview.11-WASM.6

**开发者公告**

修复了构建世界时损坏目标场景光照贴图数据的问题。**WASM** 新增项目描述符组件。加入了初步的 Linux 支持，尚未测试。

## 4.0.0-Preview.12-WASM.8

跳过了 7（按存档记录，该版本从未公开发布）。

**开发者公告**

**WASM** 修复了 `CCKWasmProjectDescriptor`。将它添加到内容根对象后，你就可以切换调试模式、指定必须编译的脚本、设置项目的编译常量，以及改用外部项目目录。继续修复了 Linux 支持方面的问题，并新增 Verbose Wasm Build 选项。

## 4.0.0-Preview.12-WASM.9

**开发者公告**

**WASM** 用修复后的 `WasmBinder` 重新生成链接代码，并更新了模块版本。

## 4.0.0-Preview.12-WASM.10

分支为 NAK（临时），构建 ID 为 **20249206**。

**开发者公告**

新增 `LocalPlayer.Get/SetVelocity` 和 `LocalPlayer.Get/Set` 属性（位置、旋转和速度）。

修复了序列化源代码生成器的几个问题。命名空间中的 `WasmBehaviour` 现在可以正常工作，实例的自动实现属性可以正确处理，生成的影子类含有“无法序列化的类型”时导致的 AssetBundle 构建失败也已修复。

**［背景］** WASM 分支的构建配置出现了回归，因此这个版本临时从 `NAK` 分支发布。

## 4.0.0-Preview.12-WASM.12

跳过了 11。

**开发者公告**

新增 `OnPortalCreated(Portal portal)` 和 `OnPortalDestroyed(Portal portal)` 事件。为 `CustomRenderTexture`、`Texture2DArray` 和 `Texture3D` 添加了绑定。

重做了 WasmBehaviour 的初始化、反序列化和方法调用，**WASM 模块端无需再为这些操作使用反射**。如果你仍需要反射，可以在项目描述符中打开 `Enable Reflection`。

## 4.0.0-Preview.12-WASM.13

分支为 WASM，构建 ID 为 **20599241**。

**开发者公告**

修复了 `List<Object>` 和 `List<WasmBehaviour>` 的序列化。

## 4.0.0-Preview.12-WASM.14

分支为 WASM，构建 ID 为 **20599241**（沿用上一个版本的 ID）。

**开发者公告**

**引入权限系统。** 部分原有行为是有意禁用的，例如在道具和角色脚本中调用 `Instantiate`。其余大多是意外变化，因为当时的默认权限还无法适配所有绑定。

绑定抛出的异常会转发到 WASM 模块内抛出，VM 可以继续运行。补上了结构体的序列化支持，并修复了 `[SerializeField]` 特性无法正常工作的问题。

## 4.0.0-Preview.12-WASM.15

**开发者公告**

修复了 `sbyte` 序列化失败的问题。默认构建的 WASM 模块不再包含 Unity 编辑器专用的特性（`ColorUsage`、`HideInInspector`、`Property`、`Space`、`Tooltip`、`Header`）。如需保留这些特性，可以定义 `UNITY_EDITOR_ATTRIBUTES`。

## 4.0.0-Preview.13-WASM.16

分支为 WASM，构建 ID 为 **20913710**。

**开发者公告**

调整了 `Instantiate`、`AddComponent` 和 `GetComponent` 对 `WasmBehaviour` 的处理。修复了 `GetComponent` 返回对象的实际类型与查到的组件类型不一致的问题。

**新增 `CVRInput` API。** WASM 有了自己的输入模块，世界脚本和玩家自己角色上的脚本都可以设置输入。修复了 `FileStorage` 未创建工作目录的问题。

## 4.0.0-Preview.13-WASM.17

分支为 WASM，构建 ID 为 **20940079**。

**开发者公告**

修复了 WASM 输入模块无法处理 VR 输入的问题。修复了 `FileStorage` 返回的文件带有空指针的问题。

## 4.0.0-Preview.13-WASM.18

分支为 WASM，构建 ID 为 **21097861**。

**开发者公告**

修复了计算着色器所需的 `GraphicsBuffer` 绑定。新增 `GeometryUtility` 和 `CVRCamera` 的绑定。为角色、道具和世界的脚本运行上下文新增编译常量（`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`）。

## 4.0.0-Preview.13-WASM.18.1

**开发者公告**

修复了 CCK 自带的 `Newtonsoft.Json` 程序集与其他 `Newtonsoft.Json` 程序集冲突的问题。

## 4.0.0-Preview.16-WASM.18.1

**开发者公告**

修复了 Unity 2022 各版本中的上传问题。

## 4.0.0-Preview.16-WASM.19

**开发者公告**

WASM 模块新增 `Unity.Mathematics`。修复了可序列化类型有多个分部声明时导致模块无法运行的问题。移除了几处运行时代码必须启用反射才能执行的限制。

## 4.0.0-Preview.16-WASM.20

**开发者公告**

修复了间接继承自 `WasmBehaviour` 的行为无法运行的问题。也为 `Object.Instantiate` 补上了无需反射即可运行的修复。

## 4.0.0-Preview.16-WASM.20.1

**开发者公告**

修复了游戏事件无法正常工作的问题。

## 4.0.0-Preview.16-WASM.20.2

**开发者公告**

修复了所有 `WasmBehaviour` 事件都无法正常工作的问题。

## 4.0.0-Preview.16-WASM.21

**开发者公告**

重做了序列化，并加入测试框架以发现回归问题。`WasmBehaviour` 现在支持序列化 `UnityEvent`。这些事件**只能在你自己的代码中使用**，适合封装进可拖放的预制件，让不用 WASM 的创作者也能接入。为 `GetComponent` 的相关方法补上了无需反射即可运行的修复。

## 4.0.0-Preview.22-WASM.22

分支为 WASM，构建 ID 为 **22346714**。

**开发者公告**

新增 `ISerializableCallbackReceiver` 事件（OnBeforeSerialize 和 OnAfterDeserialize）。

**新增 `WorldPermissions` API。** 你可以查询当前权限，每次会话可以申请更改一次。WasmBehaviour 新增 `OnWorldPermissionsChanged` 事件。**访问 `UserId` 和 `Username` 需要 User Identity 权限。** 文件存储受 File Storage、Read Raw Files 和 File Storage Limit 权限控制。世界的文件存储路径改为 `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`。新增 World Permissions 界面，可从 World Details 菜单进入 Permissions。世界可以通过 `WorldPermissions.RequestPermissions(...)` 每次会话弹出一次授权请求。

网络玩家现在按 DarkRift 客户端 ID 识别，之前用的是玩家 GUID 的哈希值。重做了 WASM 访问管理器的句柄管理。**VM 的执行限制从 Wasmtime 的燃料机制改为 epoch 中断**，性能有所改善。序列化也做了重构，简化了实现并移除了魔法数字。

## 4.0.0-Preview.27-WASM.23

分支为 `feature_wasm`，构建 ID 为 **22724834**。

**开发者公告**

新增三个供世界使用的 **Prop** API，即 `SetCollisionExcludeLayers(LayerMask mask)`、`GetCollisionExcludeLayers()` 和 `ResetCollisionExcludeLayers()`。角色侧也实现了这些接口，但绑定还不能正常使用。

## 4.0.0-Preview.27-WASM.24

分支为 `feature_wasm`，构建 ID 为 **22727107**。

**开发者公告**

新增 **`WasmUtils` API**。

| 签名 |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

绑定抛出异常时，Unity 端的日志会写明绑定类。你不用再为模块中的每个调用都套上 try/catch 来定位问题。

## 4.0.0-Preview.27-WASM.25

分支为 `feature_wasm`，构建 ID 为 **22791065**。

**开发者公告**

**LocalPlayer** 新增以下成员，仅限世界使用。

| 成员 | 说明 |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | 对该碰撞体与玩家的所有碰撞体调用 `Physics.IgnoreCollision`。 |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | 传入的摄像机触发 `OnPreCull` 时，头部隐藏系统会隐藏本地玩家的头部。 |
| `Respawn()` | 无 |

新增仅限世界使用的 **WorldSettings** API，提供 `SetPropVisibility(bool)` 和 `SetPlayerVisibility(bool)`，效果分别与 `CVRWorld.SetPlayerPropVisibility` 和 `SetPlayerRemotePlayerVisibility` 相同。`FileStorage` 移除了已无实际用途的 `CanUseFileStorage` 和 `RequestUseFileStorage` 存根。

**［已核实］** 当前 CCK 的 `FileStorage` 适配层中已没有 `CanUseFileStorage` 和 `RequestUseFileStorage` 这两个辅助方法。调用 `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` 申请权限，再在 `OnWorldPermissionsChanged` 中检查 `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`，取得权限后再操作文件。

## 4.0.0-Preview.27-WASM.26

分支为 `feature_wasm`，构建 ID 为 **22792582**。

**开发者公告**

| API | 成员 | 说明 |
| --- | --- | --- |
| **LocalPlayer**（仅限世界） | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | 比先后调用 `SetPosition` 和 `SetRotation` 更高效，结果也更可预期。设为 `updateGround = true` 可重新计算玩家与地面或平台的依附关系。 |
| **LocalPlayer**（仅限世界） | `SignalDiscontinuity()` | 移动玩家后调用。角色的动态组件和远端玩家的插值都会跳过中间的移动过程，让本地和远端看到的玩家都直接出现在新位置。 |
| **Networking** | `long GetServerStartTime()` | 服务器启动时的 Unix 时间戳（毫秒）。 |
| **Networking** | `long GetServerUptime()` | 服务器已运行的时长（毫秒）。 |

## 4.0.0-Preview.27-WASM.27

分支为 `feature_wasm`，构建 ID 为 **22810120**。

> *“这个构建版本对现有 API 做了不少破坏性变更。之前也提过，目前还处于早期设计和开发阶段，这类变更会比较频繁。API 有变化时，通常需要调整代码并重新编译。”*

**破坏性变更：属性改为 `Get*()` 方法。** 团队这么做是为了让数据封送的开销更明显。这一约定只适用于 CVR 提供的 API，UnityEngine 和其他库沿用各自的写法。团队还在讨论下一步重构，打算为所有 CVR API 名称加上 `Api` 后缀（如 `PlayerApi`、`AvatarApi`、`PropApi`、`PortalApi`、`CloneApi`），避免与 `UnityEngine.Avatar` 和 `CVRAvatar` 组件产生命名冲突。

**Prop 重构**

| 旧接口 | 新接口 |
| --- | --- |
| `Spawner` 属性 | `GetSpawner()` |
| `RootObject` 属性 | `GetRootObject()` |
| `RootTransform` 属性 | `GetRootTransform()` |
| `Name` 属性 | `GetName()` |
| `ContentId` 属性 | `GetContentId()` |

**Player 重构**

| 旧接口 | 新接口 |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Avatar 重构**

| 旧接口 | 新接口 |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

**Avatar** 还新增了 `SetCollisionExcludeLayers(LayerMask)`、`GetCollisionExcludeLayers()` 和 `ResetCollisionExcludeLayers()`。

其他改动包括接通了 `CVR.Avatar` API 及其绑定（例如 `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`），并修复了访问管理器重做句柄管理后生命周期检查失效的问题。**`Username` 已移出 User Identity 世界权限的控制范围**，因此 `GetUsername()` 无需 `AccessUserIdentity`，`GetUserId()` 仍需要此权限。补上了 Avatar、Prop 和 Player 绑定的跨边界异常处理。绑定抛出异常时，错误日志现在会写明绑定类。
