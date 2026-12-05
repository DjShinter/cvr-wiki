---
title: CVR 宿主函数
description: 介绍 CVR WASM 模块的所有导入项（Player、Avatar、AvatarPoint、LocalPlayer、Networking、Portal、Prop、WasmUtils、World、WorldSettings、WorldPermissions、FileStorage），以及它们在哪些链接器中可用、会执行哪些访问检查。
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "0faae41ce16c"
---

从玩家、道具到网络通信和文件存储，脚本能调用的 CVR 专用接口都经由 `CVR` 导入模块。模块包含 226 个手写的宿主函数，命名示例为 `Player_fn_GetUserId_1`。World、WorldSettings、WorldPermissions 和 FileStorage 只为世界脚本绑定，其余接口在世界、道具和角色中都有绑定。大多数读取方法会跳过 `CheckAccess`，修改方法则会检查所有者和作用域。

下表对应 CCK 4.0.3-Preview.2-WASM（WASM 模块 0.0.86）和游戏的 public-scripting 2026-11-28 版本（构建 ID 27001621）。CCK 模块按原名导入了游戏中的全部 226 个函数，还声明了游戏未定义的 12 个 `CVRClone_*` 导入项。因此，使用 `CVR.CVRClone` 的代码能通过编译，但在各类脚本中都只有占位实现（见[未开放的 API](not-exposed.md#in-the-module-but-not-callable)）。

## 阅读说明

所有导入项都位于 `CVR` 模块中，格式为 `<Type>_fn_<Method>_<n>` 或 `<Type>_get_<Property>_<n>`（见 [API 参考](index.md#import-naming)）。

表中的「C# API」是你在代码中使用的成员，由 `Assembly-CSharp.dll` 中 `CVR` 和 `WasmScripting` 命名空间下的 CCK 存根提供。「所有者」和「作用域」是传给 `CheckAccess(owner, scope, targetScope)` 的掩码。`none` 表示该函数不调用 `CheckAccess`。如果作用域掩码用于检查句柄参数，单元格会注明对应参数，例如 `Self (target)`。每节开头会注明是两个链接器均提供绑定，还是只有世界链接器提供绑定。前者包括世界链接器和道具链接器（用于道具和角色），后者仅供世界脚本使用。道具或角色脚本调用仅限世界使用的导入项时，会由存根返回默认值。

在 Unity 主线程之外调用这些函数，都会抛出 `InvalidOperationException`。

使用这些表时，请留意 [API 参考](index.md#world-linker-versus-prop-linker)中关于角色脚本的限制。在这个游戏版本中，角色脚本的所有者上下文是 `None`，所以只要对应行有所有者掩码，从角色脚本调用就会抛出 `WasmAccessDeniedException`，即使掩码是 `Any` 也一样。角色脚本只能调用标为 `none` 的接口。

## Player

两个链接器均提供绑定。C# 类型为 `CVR.Player`。

| 导入项 | C# API | 所有者 | 作用域 | 说明 |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | 包含本地玩家 |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | 世界有 `AccessUserIdentity` 权限时才会返回用户 ID，否则返回 `Guid.Empty` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | 不受世界权限限制 |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | 用于指定网络消息接收方的 `short` 类型 ID |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | 返回一个 `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | 返回一个 `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | 抛出 `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | 抛出 `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | 返回一个 `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | 返回 `CVR.Prop[]` |

要移动本地玩家，请使用 [LocalPlayer.CharacterController](character-controller.md) 中的 `TeleportTo`、`SetPosition` 等方法。上面的 `SetOrigin*` 方法尚未实现。

## LocalPlayer

两个链接器均提供绑定。C# 类型为 `CVR.LocalPlayer`。本地玩家的移动和物理交互由嵌套类 `LocalPlayer.CharacterController` 提供，详见 [LocalPlayer.CharacterController](character-controller.md)。

| 导入项 | C# API | 所有者 | 作用域 | 说明 |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | 你自己的 `Player` 句柄 |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | 让该摄像机不渲染本地角色的头部。摄像机必须位于你的内容内 |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

迁移旧脚本时，请留意 `LocalPlayer.SetPosition`、`SetVelocity`、`SetRotation`、`SetImmobilized` 和 `IgnoreCollision` 这类函数已从 `LocalPlayer` 移除。你可以在 `LocalPlayer.CharacterController` 中找到替代方法。

## Avatar

两个链接器均提供绑定。C# 类型为 `CVR.Avatar`。

| 导入项 | C# API | 所有者 | 作用域 | 说明 |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | 脚本所在的角色。在角色外返回 `null` |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | 世界脚本或道具脚本可以给任意角色设置此值，作用域不受限制 |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint

两个链接器均提供绑定。C# 类型为 `CVR.AvatarPoint`，由 `Player.GetViewPoint()` 和 `GetVoicePoint()` 返回。这些函数都不调用 `CheckAccess`。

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

下表列出 CCK 模块声明的签名。

| C# API | 返回值 | 游戏中的实际返回值 |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | 参考 Transform。如果角色没有参考 Transform，则返回 `null`（见下文） |
| `Vector3 GetPointPosition()` | 世界空间中的位置 | 参考 Transform 的位置，没有时使用备用点的位置 |
| `Vector3 GetLocalPointPosition()` | 局部空间中的位置 | 相对于头部骨骼（视点）或语音点的父骨骼 |
| `Vector3 GetRelativePointPosition()` | `Vector3` | 点的位置减去角色根对象的位置 |
| `Quaternion GetPointRotation()` | 世界空间中的旋转 | |
| `Quaternion GetLocalPointRotation()` | 局部空间中的旋转 | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | 点相对于角色根对象的旋转 |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | 世界空间中的方向 | 参考 Transform 的轴向，没有时使用备用点的轴向 |

这些点由 `Assembly-CSharp.dll` 中的 `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` 和 `AvatarHeadPoint` 创建。角色加载时，游戏在头部骨骼下创建一个子 Transform，作为视点的参考 Transform。语音点的父骨骼则由角色的语音父级设置决定。参考 Transform 放在角色的视点或语音点位置，朝向与角色静止时的正前方一致。因此，视点会随头部骨骼移动和旋转，俯仰也会随头部骨骼变化。需要精确对齐准星时，请改用 `Camera.main`（见 [CVR 摄像机](cvr-camera.md#the-players-view-cameramain)）。

对于非人形角色，或当视点或语音点被标记为隐藏时（当前游戏版本没有任何逻辑会设置这个标记），所有读取方法都会改用一个备用点。这个点在玩家对象上方 1.6 米，采用玩家对象的旋转，因此前向向量没有俯仰。参考 Transform 和备用 Transform 都是带有 `ABI_INTERNAL_OBJECT` 标签的游戏对象。它们的句柄作用域是 `ExternalContent`，你可以读取它们，但不能移动它们。

## Prop

两个链接器均提供绑定。C# 类型为 `CVR.Prop`，它包装了一个 `CVRSpawnable`。

| 导入项 | C# API | 所有者 | 作用域 | 说明 |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | 脚本所在的道具。在道具外返回 `null` |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | 调用 `CVRSpawnable.Delete()`。世界脚本和运行在生成者客户端上的道具脚本可以调用 |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

「Any (target)」仍会拒绝作用域为 `None` 的句柄（例如预制件资源的句柄）。

## Portal

两个链接器均提供绑定。C# 类型为 `CVR.Portal`。

| 导入项 | C# API | 所有者 | 作用域 | 说明 |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | 传送门已失效时会忽略本次调用 |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Networking

两个链接器均提供绑定。C# 类型为 `WasmScripting.Networking`。这些函数都不调用 `CheckAccess`。消息收发行为和容量限制见[网络通信](../networking.md)。

| 导入项 | C# API | 说明 |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` 或 `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | 宿主接收 `(msgPtr, msgLen, idsPtr, idsLen, sendType)`。回环投递由模块处理，宿主不会将发给本地客户端的消息加入队列 |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | 如果入队后队列会超过 262144 字节，或者单条消息加上 15 字节的消息头后超过 8128 字节的批次上限，则返回真 |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | 当前突发发送用量除以 32768，结果不做范围限制 |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | 当前游戏版本中的占位实现。它直接返回原始句柄 `0`，因此模块拿到的 `Player` 包装对象不对应任何实际玩家，`GetInstanceOwner() == LocalPlayer.PlayerObject` 始终为假。请使用[网络通信](../networking.md#authority-patterns)中按最小网络 ID 选定权威端的做法 |
| `Networking_get_Ping_1` | `Ping` | 毫秒 |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | 这个游戏版本中返回 `0` |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | 以毫秒计的当前 Unix 时间减去启动时间，因此这个版本实际返回当前 Unix 时间 |

收到的消息经由模块导出项 `CVR_Networking_OnReceiveMessage` 传入，你的脚本通过 `Networking.OnReceiveMessage(Player sender, Span<byte> message)` 委托接收。

## WasmUtils

两个链接器均提供绑定。C# 类型为 `WasmScripting.WasmUtils`。`WasmUtils_fn_IsDestroyed_1`、`WasmUtils_fn_AddWasmBehaviour_1` 和 `WasmUtils_fn_CrashVM_1` 在 `CVR.CCK.Wasm` 中没有公开的 CCK 存根。CCK WASM 模块会在内部调用它们，你自己的代码不会直接调用。宿主端的实现分布在 `WasmScripting.UtilBindings` 和 `WasmScripting.WasmUtilsBindings` 中。

| 导入项 | C# API | 所有者 | 作用域 | 说明 |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | 宿主看到的句柄作用域 |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | 当前虚拟机的所有者上下文 |
| `WasmUtils_fn_IsDestroyed_1` | 运行时 | none | none | 被包装的对象已不存在时返回真。编辑器端的 `ProxyExtensions.IsDestroyed()` 在 C# 中做相同的检查 |
| `WasmUtils_fn_AddWasmBehaviour_1` | 运行时 | Any | Self (GameObject) | 添加一个 `WasmRuntimeBehaviour`，并传入行为 ID 调用 `LateInitialize` |
| `WasmUtils_fn_CrashVM_1` | 运行时 | none | none | 将虚拟机标记为已崩溃并抛出异常 |

`WasmUtils.GetObjectContext()` 由模块自己返回结果，无需从宿主导入。

## World

仅世界链接器提供绑定。C# 类型为 `CVR.World`。

| 导入项 | C# API | 说明 |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | 这个游戏版本中会抛出 `NotImplementedException` |
| `World_get_Name_1` | `Name` | 抛出 `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | 抛出 `NotImplementedException` |

## WorldSettings

仅世界链接器提供绑定。C# 类型为 `CVR.WorldSettings`。参阅[世界设置](world-settings.md)。

| 导入项 | C# API | 所有者 | 作用域 | 调用 |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions

仅世界链接器提供绑定。C# 类型为 `WasmScripting.WorldPermissions`。CCK 和游戏中的宿主绑定均为 `WasmScripting.WorldPermissionsBindings`。参阅[世界权限](../world-permissions.md)。

| 导入项 | C# API | 所有者 | 作用域 | 说明 |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | 从模块内存读取请求的权限集合，并可能弹出权限提示 |

已授予的权限集合通过模块导出项 `CVR_WorldPermissions_OnWorldPermissionsChanged` 返回，你可以用 `WorldPermissions.CurrentPermissions` 读取。

## FileStorage

仅世界链接器提供绑定。C# 类型为 `WasmScripting.FileStorage`。每个函数都会检查 `(Any, Any)`。接着，如果世界没有 `FileStorageApiAllowed` 权限，`FileStorageManager` 会抛出异常。参阅[文件存储](../file-storage.md)。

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

## CVR 模块之外的接口

还有几个 CVR 相关的 API 位于这个模块之外。`CVR.CVRInput` 读取宿主写入模块内存的结构体，无需宿主函数（见 [CVR 输入](cvr-input.md)）。`CVR.CVRCamera` 在 CCK 中有存根，但在这个版本中没有宿主函数（见 [CVR 摄像机](cvr-camera.md)）。`Debug.Log*`、`Object.Destroy`、`Object.Instantiate` 以及 `GameObject.GetComponent*` 和 `AddComponent` 都是 `UnityEngine` 导入模块中的手动绑定，实现在 `Assembly-CSharp.dll` 的 `WasmScripting.Bindings.Manual` 命名空间中（见[绑定列表](bindings-surface.mdx)）。

## 源码参考

| 代码 | 用途 |
| --- | --- |
| `Assembly-CSharp.dll` 中的 `WasmScripting` 命名空间 | CCK 中的宿主绑定实现。 |
| `CVR` 和 `WasmScripting` 命名空间中的 CCK 存根（`Assembly-CSharp.dll`） | 编译时使用的 C# API。 |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | 游戏中的实现。 |
| `BindingManager` | 决定每个链接器可用的绑定组。 |
| `WasmNetworkManager` | 管理网络消息队列及其限制。 |

## 相关页面

[API 参考](index.md)介绍了链接器的分工和访问检查机制。另见 [LocalPlayer.CharacterController](character-controller.md) 和[权限](../permissions.md)。
