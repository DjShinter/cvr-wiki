---
title: CVR Host Functions
description: Every import in the CVR WASM module (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage) with linker availability and access checks.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
---

Everything CVR-specific that a script can call, from players and props to networking and file storage, goes through the `CVR` import module. It holds 226 hand-written host functions with names like `Player_fn_GetUserId_1`. World, WorldSettings, WorldPermissions and FileStorage are bound only for world scripts, and everything else is bound for worlds, props and avatars. Most getters skip `CheckAccess`, while mutators check owner and scope.

The tables below are for CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86) against game build public-scripting 2026-12-20 (build 27542724). The CCK module imports every one of the 226 game functions under the same name. It also declares 12 `CVRClone_*` imports that the game does not define, so `CVR.CVRClone` compiles but is a stub everywhere (see [Not Exposed](not-exposed.md#in-the-module-but-not-callable)).

## Conventions

All imports are in the `CVR` module, with names of the form `<Type>_fn_<Method>_<n>` and `<Type>_get_<Property>_<n>` (see [API Reference](index.md#import-naming)).

In the tables, the C# API column is the member you write, from the CCK stubs in the `CVR` and `WasmScripting` namespaces (`Assembly-CSharp.dll`). Owner and Scope are the masks passed to `CheckAccess(owner, scope, targetScope)`, and `none` means the function does not call `CheckAccess`. Where the scope mask is checked against a handle argument, the cell names that argument, for example `Self (target)`. The Linkers line under each heading says "all" for the world linker and the prop linker (props and avatars), or "world" for world scripts only. A world-only import in a prop or avatar script is stubbed to return a default value.

Every function also throws `InvalidOperationException` when called off the Unity main thread.

Keep the avatar caveat from the [API Reference](index.md#world-linker-versus-prop-linker) in mind throughout. In this game build an avatar script's owner context is `None`, so every row with an owner mask throws `WasmAccessDeniedException` from an avatar, even `Any`. Only the rows marked `none` run in an avatar script.

## Player

Linkers: all. C# type `CVR.Player`.

| Import | C# API | Owner | Scope | Notes |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | Includes the local player |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Returns `Guid.Empty` unless the world granted `AccessUserIdentity` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Not gated by world permissions |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | `short` ID used to address network messages |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | Returns an `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | Returns an `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Throws `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Throws `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | Returns a `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | Returns `CVR.Prop[]` |

To move the local player, use [LocalPlayer.CharacterController](character-controller.md) (`TeleportTo`, `SetPosition`, ...) rather than the `SetOrigin*` functions above.

## LocalPlayer

Linkers: all. C# type `CVR.LocalPlayer`. The local player's movement and physics are in the nested `LocalPlayer.CharacterController` class, which has its own page: [LocalPlayer.CharacterController](character-controller.md).

| Import | C# API | Owner | Scope | Notes |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | `Player` handle for yourself |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Hides the local avatar's head for that camera; the camera must be inside your content |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

If you are porting an older script, the `LocalPlayer.SetPosition` / `SetVelocity` / `SetRotation` / `SetImmobilized` / `IgnoreCollision` style functions no longer exist on `LocalPlayer`; their replacements are on `LocalPlayer.CharacterController`.

## Avatar

Linkers: all. C# type `CVR.Avatar`.

| Import | C# API | Owner | Scope | Notes |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | The avatar this script runs on; `null` outside an avatar |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Not scope-limited: a world or prop script can set it on any avatar |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint

Linkers: all. C# type `CVR.AvatarPoint`, returned by `Player.GetViewPoint()` and `GetVoicePoint()`. None of these functions call `CheckAccess`.

| Import | C# API |
| --- | --- |
| `AvatarPoint_fn_GetPointTransform_1` | `GetPointTransform()` |
| `AvatarPoint_fn_GetPointPosition_1` | `GetPointPosition()` (world space) |
| `AvatarPoint_fn_GetLocalPointPosition_1` | `GetLocalPointPosition()` |
| `AvatarPoint_fn_GetRelativePointPosition_1` | `GetRelativePointPosition()` |
| `AvatarPoint_fn_GetPointRotation_1` | `GetPointRotation()` (world space) |
| `AvatarPoint_fn_GetLocalPointRotation_1` | `GetLocalPointRotation()` |
| `AvatarPoint_fn_GetRelativePointRotation_1` | `GetRelativePointRotation()` |
| `AvatarPoint_fn_GetPointForward_1` | `GetPointForward()` |
| `AvatarPoint_fn_GetPointRight_1` | `GetPointRight()` |
| `AvatarPoint_fn_GetPointUp_1` | `GetPointUp()` |

The signatures, as the CCK module declares them:

| C# API | Returns | What the game returns |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | The reference transform, or `null` when the avatar has none (see below) |
| `Vector3 GetPointPosition()` | world position | Reference transform position, else the fallback point |
| `Vector3 GetLocalPointPosition()` | local position | Relative to the head bone (view) or the voice parent bone |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Point position minus the avatar root position |
| `Quaternion GetPointRotation()` | world rotation | |
| `Quaternion GetLocalPointRotation()` | local rotation | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Point rotation relative to the avatar root rotation |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | world directions | The axes of the reference transform, else of the fallback point |

The points are built by `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` and `AvatarHeadPoint` in `Assembly-CSharp.dll`. When an avatar loads, the game creates a reference transform as a child of the avatar's head bone for the view point (the voice point uses the bone chosen by the avatar's voice parent setting). It is placed at the avatar's view or voice position and rotated so that its forward matches the avatar's forward at rest. The view point therefore moves and turns with the head bone, including head pitch to the extent the avatar's head bone pitches. It is not the camera, though, so for crosshair-exact aim use `Camera.main` (see [CVR Cameras](cvr-camera.md#the-players-view-cameramain)).

When the avatar is not humanoid, or while the point is flagged hidden (nothing in the current game build sets that flag), every getter falls back to a point 1.6 m above the player object with the player object's rotation, so the forward vector has no pitch. The reference and fallback transforms are game objects tagged `ABI_INTERNAL_OBJECT`. Their handles get scope `ExternalContent`, which means you can read them but not move them.

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), while a remote player is shown as a Lookalike or fallback body (their avatar is loading, blocked or culled), every position, rotation and direction getter reads that body's view or voice point instead of the avatar's reference transform or the 1.6 m fallback. `GetPointTransform()` still returns the avatar's reference transform, so it can be `null` or sit somewhere else than the values the other getters return; read positions through the getters. `Player.GetWornAvatar()` returns `null` only when the player has no full avatar loaded (still loading, blocked or failed); an avatar that is just hidden by culling stays loaded and is still returned, even while viewers see its Lookalike.
:::

## Prop

Linkers: all. C# type `CVR.Prop`, wrapping a `CVRSpawnable`.

| Import | C# API | Owner | Scope | Notes |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | The prop this script runs on; `null` outside a prop |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | Calls `CVRSpawnable.Delete()`. Works from worlds and from a prop script on its spawner's client |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

"Any (target)" still rejects a handle whose scope is `None` (a prefab asset).

## Portal

Linkers: all. C# type `CVR.Portal`.

| Import | C# API | Owner | Scope | Notes |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | Ignored if the portal is no longer valid |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Networking

Linkers: all. C# type `WasmScripting.Networking`. None of these functions call `CheckAccess`. For how messaging behaves and what the budgets are, see [Networking](../networking.md).

| Import | C# API | Notes |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` or `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | The host receives `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Loopback is handled on the guest side; the host never queues a message to the local client |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | True if the queue would pass 262144 bytes, or if the message alone exceeds the 8128-byte batch limit after 15 bytes of headers |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Current burst usage divided by 32768. Not clamped |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | Placeholder in the current game build: returns the raw handle `0` instead of looking up the owner, so the guest gets a `Player` wrapper that is not a real player and `GetInstanceOwner() == LocalPlayer.PlayerObject` is never true. Use the lowest network id pattern on [Networking](../networking.md#authority-patterns) instead |
| `Networking_get_Ping_1` | `Ping` | Milliseconds |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Returns `0` in this game build |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Current Unix time in ms minus the start time, so effectively the current Unix time in this build |

Incoming messages arrive through the guest export `CVR_Networking_OnReceiveMessage`, which your script sees as the `Networking.OnReceiveMessage(Player sender, Span<byte> message)` delegate.

## WasmUtils

Linkers: all. C# type `WasmScripting.WasmUtils`. `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` and `WasmUtils_fn_CrashVM_1` have no public CCK stub in `CVR.CCK.Wasm`. The CCK WASM module calls them internally, and your own code never does. On the host side these functions are split between `WasmScripting.UtilBindings` and `WasmScripting.WasmUtilsBindings`.

| Import | C# API | Owner | Scope | Notes |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | The handle's scope as the host sees it |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | This VM's owner context |
| `WasmUtils_fn_IsDestroyed_1` | runtime | none | none | True if the wrapped object no longer exists. The editor-side `ProxyExtensions.IsDestroyed()` does the same check in C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | runtime | Any | Self (GameObject) | Adds a `WasmRuntimeBehaviour` and calls `LateInitialize` with the behaviour ID |
| `WasmUtils_fn_CrashVM_1` | runtime | none | none | Marks the VM crashed and throws |

`WasmUtils.GetObjectContext()` has no host import because the guest answers it itself.

## World

Linkers: world. C# type `CVR.World`.

| Import | C# API | Notes |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Throws `NotImplementedException` in this game build |
| `World_get_Name_1` | `Name` | Throws `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Throws `NotImplementedException` |

## WorldSettings

Linkers: world. C# type `CVR.WorldSettings`. See [World Settings](world-settings.md).

| Import | C# API | Owner | Scope | Calls |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions

Linkers: world. C# type `WasmScripting.WorldPermissions`. The host binding is `WasmScripting.WorldPermissionsBindings` in both the CCK and the game. See [World Permissions](../world-permissions.md).

| Import | C# API | Owner | Scope | Notes |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Reads the requested set from guest memory and may open the permission prompt |

The granted set comes back through the guest export `CVR_WorldPermissions_OnWorldPermissionsChanged`, and you read it as `WorldPermissions.CurrentPermissions`.

## FileStorage

Linkers: world. C# type `WasmScripting.FileStorage`. Every function checks `(Any, Any)`, then `FileStorageManager` throws unless the world holds `FileStorageApiAllowed`. See [File Storage](../file-storage.md).

| Import | C# API |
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

## Not in the CVR module

A few CVR-related APIs are not in this module. `CVR.CVRInput` has no host functions because it reads a struct the host writes into guest memory (see [CVR Input](cvr-input.md)). `CVR.CVRCamera` has stubs in the CCK but no host functions in this build (see [CVR Cameras](cvr-camera.md)). `Debug.Log*`, `Object.Destroy`, `Object.Instantiate` and `GameObject.GetComponent*` / `AddComponent` are manual bindings in the `UnityEngine` import module, implemented in the `WasmScripting.Bindings.Manual` namespace in `Assembly-CSharp.dll` (see [Bindings Surface](bindings-surface.mdx)).

## Source

| Code | Role |
| --- | --- |
| `WasmScripting` namespace in `Assembly-CSharp.dll` | CCK copies of the host bindings. |
| The CCK stubs in the `CVR` and `WasmScripting` namespaces (`Assembly-CSharp.dll`) | The C# API you compile against. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Game copies. |
| `BindingManager` | Which groups each linker gets. |
| `WasmNetworkManager` | Networking queue and limits. |

## Related

[API Reference](index.md) covers the linker split and access-check model. See also [LocalPlayer.CharacterController](character-controller.md) and [Permissions](../permissions.md).
