---
title: CVR 宿主函数
description: CVR WASM 模块的导入项参考，涵盖 Player、Avatar、AvatarPoint、LocalPlayer、Networking、Portal、Prop、WasmUtils、World、WorldSettings、WorldPermissions 和 FileStorage，并列明各导入项适用的链接器及访问检查。
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "95a35387bbbf"
---

脚本访问玩家、道具、网络通信和文件存储等 CVR 专用接口时，都通过 `CVR` 导入模块调用宿主。该模块包含 226 个手写的宿主函数，`Player_fn_GetUserId_1` 就是其中之一。World、WorldSettings、WorldPermissions 和 FileStorage 仅为世界脚本提供绑定，其余接口则为世界、道具和 avatar 脚本提供绑定。大多数读取方法不调用 `CheckAccess`，修改方法则会检查所有者及作用域。

本页各表以 CCK 4.0.3-Preview.2-WASM（WASM 模块 0.0.86）和游戏的 public-scripting 2026-12-08 版本（构建 ID 27217775，即支持脚本的 2026.4.0 稳定版）为准。CCK 模块按原名导入游戏中的全部 226 个函数，同时额外声明了 12 个游戏未定义的 `CVRClone_*` 导入项，所以引用 `CVR.CVRClone` 的代码虽然能通过编译，但在任何类型的脚本中都只能调用占位实现。详见[未开放的 API](not-exposed.md#in-the-module-but-not-callable)。

## 导入项命名与访问规则 [#conventions]

本页列出的导入项均位于 `CVR` 模块，统一按 `<Type>_fn_<Method>_<n>` 或 `<Type>_get_<Property>_<n>` 命名，详见 [API 参考](index.md#import-naming)。

「C# API」一列给出脚本实际引用的成员，由 `Assembly-CSharp.dll` 中 `CVR` 和 `WasmScripting` 命名空间下的 CCK 存根提供。「所有者」和「作用域」两列给出传入 `CheckAccess(owner, scope, targetScope)` 的掩码，`none` 表示函数不调用 `CheckAccess`。如果检查的是某个句柄参数的作用域，单元格会标明该参数，例如 `Self (target)`。每节开头标明该组绑定由两个链接器提供，还是仅由世界链接器提供。世界链接器用于世界脚本，道具链接器用于道具和 avatar 脚本。若道具或 avatar 脚本调用仅限世界使用的导入项，存根会返回默认值。

这些函数均须在 Unity 主线程调用，否则会抛出 `InvalidOperationException`。

本页各表均适用 [API 参考](index.md#world-linker-versus-prop-linker)中所述的 avatar 脚本限制。当前游戏版本将 avatar 脚本的所有者上下文设为 `None`，因此凡是有所有者掩码的接口，从 avatar 脚本调用都会抛出 `WasmAccessDeniedException`，掩码为 `Any` 时也一样。只有标为 `none` 的接口可供 avatar 脚本调用。

## Player [#player]

世界链接器和道具链接器均提供 C# 类型 `CVR.Player` 对应的绑定。

| 导入项 | C# API | 所有者 | 作用域 | 说明 |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | 返回的玩家中包含本地玩家 |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | 世界获得 `AccessUserIdentity` 权限时返回用户 ID，否则返回 `Guid.Empty` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | 获取用户名无需世界权限 |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | 返回 `short` 类型的 ID，用于指定网络消息的接收方 |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | 返回表示视点的 `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | 返回表示语音点的 `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | 抛出 `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | 抛出 `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | 返回玩家所用的 `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | 以 `CVR.Prop[]` 返回玩家生成的道具 |

移动本地玩家时，应调用 [LocalPlayer.CharacterController](character-controller.md) 的 `TeleportTo`、`SetPosition` 等方法，因为表中的 `SetOrigin*` 方法尚未实现。

## LocalPlayer [#localplayer]

世界链接器和道具链接器均提供 C# 类型 `CVR.LocalPlayer` 对应的绑定。控制本地玩家移动和物理交互的接口集中在嵌套类 `LocalPlayer.CharacterController` 中，详见 [LocalPlayer.CharacterController](character-controller.md)。

| 导入项 | C# API | 所有者 | 作用域 | 说明 |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | 当前客户端的本地 `Player` 句柄 |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | 对指定摄像机隐藏本地 avatar 的头部，摄像机须位于脚本所在的内容中 |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

迁移旧脚本时，若用到了 `LocalPlayer.SetPosition`、`SetVelocity`、`SetRotation`、`SetImmobilized` 或 `IgnoreCollision` 等方法，需更改这些调用。此类方法已从 `LocalPlayer` 移除，替代方法由 `LocalPlayer.CharacterController` 提供。

## Avatar [#avatar]

世界链接器和道具链接器均提供 C# 类型 `CVR.Avatar` 对应的绑定。

| 导入项 | C# API | 所有者 | 作用域 | 说明 |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | 返回脚本所在的 avatar，脚本位于 avatar 之外时返回 `null` |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | 无作用域限制，世界脚本和道具脚本均可为任意 avatar 设置此值 |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint [#avatarpoint]

世界链接器和道具链接器均提供 C# 类型 `CVR.AvatarPoint` 对应的绑定，这是 `Player.GetViewPoint()` 和 `GetVoicePoint()` 的返回类型。此类型的函数均不调用 `CheckAccess`。

| 导入项 | C# API |
| --- | --- |
| `AvatarPoint_fn_GetPointTransform_1` | `GetPointTransform()` |
| `AvatarPoint_fn_GetPointPosition_1` | `GetPointPosition()`（世界空间） |
| `AvatarPoint_fn_GetLocalPointPosition_1` | `GetLocalPointPosition()` |
| `AvatarPoint_fn_GetRelativePointPosition_1` | `GetRelativePointPosition()` |
| `AvatarPoint_fn_GetPointRotation_1` | `GetPointRotation()`（世界空间） |
| `AvatarPoint_fn_GetLocalPointRotation_1` | `GetLocalPointRotation()` |
| `AvatarPoint_fn_GetRelativePointRotation_1` | `GetRelativePointRotation()` |
| `AvatarPoint_fn_GetPointForward_1` | `GetPointForward()` |
| `AvatarPoint_fn_GetPointRight_1` | `GetPointRight()` |
| `AvatarPoint_fn_GetPointUp_1` | `GetPointUp()` |

以下是 CCK 模块中的方法签名及其在游戏中的返回值。

| C# API | 返回值 | 游戏中的实际返回值 |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | 返回参考 Transform，avatar 没有参考 Transform 时返回 `null`（见下文） |
| `Vector3 GetPointPosition()` | 世界空间位置 | 有参考 Transform 时取其位置，否则取备用点的位置 |
| `Vector3 GetLocalPointPosition()` | 局部空间位置 | 视点以头部骨骼为参照，语音点以自身的父骨骼为参照 |
| `Vector3 GetRelativePointPosition()` | `Vector3` | 从该点的位置减去 avatar 根对象的位置 |
| `Quaternion GetPointRotation()` | 世界空间旋转 | |
| `Quaternion GetLocalPointRotation()` | 局部空间旋转 | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | 以 avatar 根对象的旋转为参照，返回该点的相对旋转 |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | 世界空间方向 | 有参考 Transform 时取其对应轴的方向，否则取备用点对应轴的方向 |

`Assembly-CSharp.dll` 中的 `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` 和 `AvatarHeadPoint` 负责创建这些点。加载 avatar 时，游戏会在头部骨骼下创建一个子 Transform 作为视点的参考 Transform，语音点的参考 Transform 则挂在 Voice Parent 设置所选的骨骼下。游戏会把参考 Transform 放在 avatar 的视点或语音点位置，并使其正前方与 avatar 静止姿势下的正前方一致。因此，视点会随头部骨骼移动和旋转，骨骼的俯仰变化也会反映在视点朝向上。视点与摄像机分属不同对象，需要精确对齐准星时应使用 `Camera.main`。详见 [CVR 摄像机](cvr-camera.md#the-players-view-cameramain)。

若 avatar 采用非人形骨架，或相应的点被标记为隐藏（当前游戏版本不会设置该标记），所有读取方法都会改用备用点。备用点位于玩家对象上方 1.6 米，并沿用玩家对象的旋转，因此其前向向量没有俯仰分量。参考 Transform 和备用 Transform 所在的游戏对象都带有 `ABI_INTERNAL_OBJECT` 标签，句柄作用域为 `ExternalContent`，因此脚本只能读取，无法移动这些对象。

## Prop [#prop]

世界链接器和道具链接器均提供 C# 类型 `CVR.Prop` 对应的绑定。该类型封装 `CVRSpawnable` 实例。

| 导入项 | C# API | 所有者 | 作用域 | 说明 |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | 返回脚本所在的道具，脚本位于道具之外时返回 `null` |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | 通过 `CVRSpawnable.Delete()` 删除道具。世界脚本可调用此方法，道具脚本须在生成者的客户端上运行才可调用 |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

作用域掩码为「Any (target)」时，作用域为 `None` 的句柄（如预制件资源的句柄）仍无法通过检查。

## Portal [#portal]

世界链接器和道具链接器均提供 C# 类型 `CVR.Portal` 对应的绑定。

| 导入项 | C# API | 所有者 | 作用域 | 说明 |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | 若传送门已失效，此调用无效果 |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Networking [#networking]

世界链接器和道具链接器均提供 C# 类型 `WasmScripting.Networking` 对应的绑定，这组函数均不调用 `CheckAccess`。消息收发规则和发送预算详见[网络通信](../networking.md)。

| 导入项 | C# API | 说明 |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` 或 `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | 调用时向宿主传入 `(msgPtr, msgLen, idsPtr, idsLen, sendType)`。回环投递由模块负责，宿主不会把发往本地客户端的消息排入队列 |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | 消息入队会使队列超过 262144 字节，或单条消息连同 15 字节的头部就超过 8128 字节的批次上限时，返回真 |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | 返回当前突发发送用量除以 32768 的结果，不限制结果范围 |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | 在当前游戏版本中，此函数的占位实现会直接返回原始句柄 `0`，因此模块收到的 `Player` 包装对象不对应任何实际玩家，`GetInstanceOwner() == LocalPlayer.PlayerObject` 始终为假。可按最小网络 ID 选取权威端，详见[网络通信](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | 毫秒 |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | 当前游戏版本始终返回 `0` |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | 返回当前 Unix 时间（毫秒）减去服务器启动时间的结果，因此在当前版本中实际返回的是当前 Unix 时间 |

模块通过导出项 `CVR_Networking_OnReceiveMessage` 接收传入的消息，并通过 `Networking.OnReceiveMessage(Player sender, Span<byte> message)` 委托将消息交给脚本。

## WasmUtils [#wasmutils]

世界链接器和道具链接器均提供 C# 类型 `WasmScripting.WasmUtils` 对应的绑定。`WasmUtils_fn_IsDestroyed_1`、`WasmUtils_fn_AddWasmBehaviour_1` 和 `WasmUtils_fn_CrashVM_1` 都没有在 `CVR.CCK.Wasm` 中声明公开的 CCK 存根，只供 CCK WASM 模块内部调用。宿主端由 `WasmScripting.UtilBindings` 和 `WasmScripting.WasmUtilsBindings` 分别实现其中的函数。

| 导入项 | C# API | 所有者 | 作用域 | 说明 |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | 返回宿主认定的句柄作用域 |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | 返回当前虚拟机的所有者上下文 |
| `WasmUtils_fn_IsDestroyed_1` | 运行时 | none | none | 包装对象所引用的对象已不存在时返回真。编辑器端的 `ProxyExtensions.IsDestroyed()` 会在 C# 中执行同样的检查 |
| `WasmUtils_fn_AddWasmBehaviour_1` | 运行时 | Any | Self (GameObject) | 添加 `WasmRuntimeBehaviour`，再以脚本行为 ID 为参数调用 `LateInitialize` |
| `WasmUtils_fn_CrashVM_1` | 运行时 | none | none | 将虚拟机标记为已崩溃，随后抛出异常 |

`WasmUtils.GetObjectContext()` 直接在模块内得出结果，无需导入宿主函数。

## World [#world]

C# 类型 `CVR.World` 对应的绑定仅由世界链接器提供。

| 导入项 | C# API | 说明 |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | 当前游戏版本会抛出 `NotImplementedException` |
| `World_get_Name_1` | `Name` | 抛出 `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | 抛出 `NotImplementedException` |

## WorldSettings [#worldsettings]

C# 类型 `CVR.WorldSettings` 对应的绑定仅由世界链接器提供，详见[世界设置](world-settings.md)。

| 导入项 | C# API | 所有者 | 作用域 | 调用 |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions [#worldpermissions]

C# 类型 `WasmScripting.WorldPermissions` 对应的绑定仅由世界链接器提供，CCK 和游戏都使用 `WasmScripting.WorldPermissionsBindings` 作为宿主绑定类。详见[世界权限](../world-permissions.md)。

| 导入项 | C# API | 所有者 | 作用域 | 说明 |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | 从模块内存读取所请求的权限集合，调用时可能显示权限提示 |

模块通过导出项 `CVR_WorldPermissions_OnWorldPermissionsChanged` 接收已授予的权限集合，脚本可从 `WorldPermissions.CurrentPermissions` 读取。

## FileStorage [#filestorage]

C# 类型 `WasmScripting.FileStorage` 对应的绑定仅由世界链接器提供。各函数都会先按 `(Any, Any)` 执行访问检查。如果世界没有 `FileStorageApiAllowed` 权限，`FileStorageManager` 随后会抛出异常。详见[文件存储](../file-storage.md)。

| 导入项 | C# API |
| --- | --- |
| `FileStorage_fn_ReadFile_1` | `ReadFile(string)` |
| `FileStorage_fn_ReadFile_2` | `ReadFile(string, int offset, int length)` |
| `FileStorage_fn_WriteFile_1` | `WriteFile(string, Span<byte>)` |
| `FileStorage_fn_WriteFile_2` | `WriteFile(string, Span<byte>, int offset)` |
| `FileStorage_fn_DeleteFile_1` | `DeleteFile(string)` |
| `FileStorage_fn_RenameFile_1` | `RenameFile(string, string)` |
| `FileStorage_fn_FileExists_1` | `FileExists(string)` |
| `FileStorage_fn_GetFiles_1` | `GetFiles()` |
| `FileStorage_fn_GetFileSize_1` | `GetFileSize(string)` |
| `FileStorage_fn_GetTotalSize_1` | `GetTotalSize()` |
| `FileStorage_fn_GetTotalCapacity_1` | `GetTotalCapacity()` |

## CVR 模块之外的接口 [#not-in-the-cvr-module]

有些 CVR 相关 API 位于此模块之外。`CVR.CVRInput` 直接读取宿主写入模块内存的结构体，因此无需宿主函数，详见 [CVR 输入](cvr-input.md)。`CVR.CVRCamera` 在 CCK 中有存根，但当前游戏版本尚未提供相应的宿主函数，详见 [CVR 摄像机](cvr-camera.md)。`Debug.Log*`、`Object.Destroy`、`Object.Instantiate`、`GameObject.GetComponent*` 和 `AddComponent` 则由 `UnityEngine` 导入模块手动绑定，相关实现在 `Assembly-CSharp.dll` 的 `WasmScripting.Bindings.Manual` 命名空间下。详见[绑定列表](bindings-surface.mdx)。

## 源码参考 [#source]

| 代码 | 用途 |
| --- | --- |
| `Assembly-CSharp.dll` 中的 `WasmScripting` 命名空间 | 保存 CCK 侧的宿主绑定实现 |
| `CVR` 和 `WasmScripting` 命名空间中的 CCK 存根（`Assembly-CSharp.dll`） | 提供脚本编译所用的 C# API |
| `PlayerBindings`、`WasmScripting.LocalPlayerBindings`、`WasmScripting.AvatarBindings`、`WasmScripting.PropBindings`、`WasmScripting.PortalBindings`、`WasmScripting.NetworkingBindings`、`WasmScripting.UtilBindings`、`WasmScripting.WasmUtilsBindings`、`WasmScripting.WorldBindings`、`WasmScripting.WorldSettingsBindings`、`WasmScripting.WorldPermissionsBindings`、`WasmScripting.FileStorageBindings` | 提供游戏侧的宿主绑定实现 |
| `BindingManager` | 为各链接器分配绑定组 |
| `WasmNetworkManager` | 管理网络消息队列及其容量限制 |

## 相关页面 [#related]

链接器的分工和访问检查机制详见 [API 参考](index.md)。另可参阅 [LocalPlayer.CharacterController](character-controller.md) 和[权限](../permissions.md)。
