---
title: API 约定
description: 说明 CVR 类型为何使用 Get 和 Set 方法、Unity 类型为何保留属性，以及 WASM API 中哪些接口已迁移。
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

CVR 提供的 API 使用显式的 `Get*()` 和 `Set*()` 方法，提醒你每次调用都涉及互操作数据封送。UnityEngine 和其他库的 API 则保留惯用的属性访问方式。封闭测试期间，接口还在调整，偶尔会有破坏性变更。如果以前用的属性突然变成了方法，可以来这里查。

## CCK 4.0.3-Preview.2-WASM 提供给创作者的接口

### CVR 类型使用方法

返回包装后的宿主对象或跨越虚拟机边界的接口都采用方法形式。

```csharp
// Player
string   userId    = player.GetUserId();
string   name      = player.GetUsername();
short    netId     = player.GetNetworkId();
GameObject rootGO  = player.GetGameObject();
AvatarPoint view   = player.GetViewPoint();
AvatarPoint voice  = player.GetVoicePoint();
Avatar   avatar    = player.GetWornAvatar();
Prop[]   spawned   = player.GetSpawnedProps();

// Avatar
Player   wearer    = avatar.GetWearer();
string   aName     = avatar.GetName();
string   aId       = avatar.GetContentId();
GameObject aRoot   = avatar.GetRootObject();
Transform  aT      = avatar.GetRootTransform();
avatar.SetCollisionExcludeLayers(someLayerMask);
LayerMask exclude  = avatar.GetCollisionExcludeLayers();
avatar.ResetCollisionExcludeLayers();

// Prop
Player   spawner   = prop.GetSpawner();
string   pName     = prop.GetName();
string   pId       = prop.GetContentId();
GameObject pRoot   = prop.GetRootObject();
Transform  pT      = prop.GetRootTransform();
prop.Destroy();

// World
World world = World.GetCurrentWorld();
string wName = world.Name;          // one of the few remaining property accessors
string wId   = world.ContentId;
```

每次调用都要在宿主和 WASM 模块之间封送数据。方法调用更容易让你留意这笔开销。例如在频繁执行的循环中，`player.Username` 看起来只是读了个属性，实际上每读一次都要与宿主通信一次。

### 保留的旧属性

CVR 类型的迁移还没全部完成，`CVR.Portal` 仍然公开了几个属性。

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

`CVR.World` 也保留了 `Name` 和 `ContentId` 两个属性。它们可能会在之后的预览版中改成 `Get*()` 方法。在 2026-11-28 的 public-scripting 游戏构建版本（构建 ID 27001621）中，`World` 的三个宿主函数都会抛出 `NotImplementedException`。

### UnityEngine 和 TMPro 的属性

Unity 代码使用属性，绑定也沿用原有的属性访问方式。

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

写入受作用域限制的 Unity 属性时，绑定类会检查权限，通常要求 `CVRScriptScopeContext.Self`。详见权限页的[实用规则](permissions.md#rules-of-thumb)。

## `WasmScripting` 中的静态类型

这些辅助功能以静态类的形式放在 `WasmScripting` 命名空间中。它们是 CCK 存根，会编译到 `Assembly-CSharp.dll`。

| 类型 | 成员 |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`、`SendMessage(BufferWriter, ...)`、`WillMessageBeDropped(int)`、`NetworkCloggedPercentage()`、`GetInstanceOwner()`（当前游戏构建版本中的占位实现，无法返回真实玩家，见[网络](networking.md#authority-patterns)）、`Ping`（属性）、`GetServerStartTime()`、`GetServerUptime()` 和 `OnReceiveMessage` 委托。 |
| `WasmScripting.FileStorage` | `ReadFile`、`WriteFile`、`DeleteFile`、`RenameFile`、`FileExists`、`GetFiles`、`GetFileSize`、`GetTotalSize`、`GetTotalCapacity`。这里没有 `CanUseFileStorage` 或 `RequestUseFileStorage` 辅助方法，请直接调用 `WorldPermissions.Request`。 |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)`、`CurrentPermissions` 静态属性。 |
| `WasmScripting.WasmUtils` | `GetObjectContext()`（由模块在内部处理，无需从宿主导入）、`GetScopeContext(UnityEngine.Object)` 和 `GetOwnerContext()`（两者都会调用宿主）。 |
| `WasmScripting.BufferWriter`、`WasmScripting.BufferReader` | 用于打包网络消息的二进制数据。参阅 [BufferReader 与 BufferWriter](api/buffer-reader-writer.md)。 |

`CVR` 命名空间也有自己的静态类型。

| 类型 | 成员 |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`、`GetPlaySpaceScale()`、`GetPlaySpaceOffset()`、`SetHeadHiddenCamera(Camera, bool)`、`Respawn()`。 |
| `CVR.LocalPlayer.CharacterController` | 管理本地玩家的移动、重力、跳跃、传送和速度。`TeleportTo`、`SetPosition` 和 `SetVelocity` 等移动方法现已移到这里。参阅 [LocalPlayer.CharacterController](api/character-controller.md)。 |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`、`SetPlayerVisibility(bool)`。仅限世界使用。 |
| `CVR.CVRInput` | 读取和覆盖输入值。参阅 [CVRInput](api/cvr-input.md)。 |

## 列表和数组返回副本

已绑定的属性或方法如果返回列表或数组，例如 `Dropdown.options`、`Mesh.vertices` 或 `Renderer.materials`，每次都会给脚本一份新副本。用 `dropdown.options.Add(...)` 或 `mesh.vertices[0] = ...` 修改副本，游戏里的数据不会变。这点很容易让习惯了普通 Unity 代码的人踩坑。先把值读到变量中，改完再赋回去（`renderer.materials = mats;`），也可以直接调用类型提供的修改方法（`dropdown.AddOptions(...)`、`mesh.SetVertices(...)`）。列表里的对象仍可能是有效句柄，例如你可以直接修改其中一个 `Dropdown.OptionData` 对象。

## 已知移除或迁移的接口

`BufferReaderWriter` 已移除。写入用 `BufferWriter`，读取用 `BufferReader`。`LocalPlayer.SetPosition`、`SetVelocity`、`SetRotation` 等移动方法已移到 `LocalPlayer.CharacterController`。

读取用户名无需 `AccessUserIdentity`。只有 `GetUserId()` 需要这项世界权限。

## 如何确认接口是否已迁移

如果以前能编译的调用现在报 `error CS1061: 'Player' does not contain a definition for 'Username'`，按以下顺序排查。

1. 在本页查找迁移后的名称（`GetUsername()`）。
2. 查看 CCK 存根（`CVR.Player`、`WasmScripting.Networking` 以及 `Assembly-CSharp.dll` 中的其他存根类）。模块能调用哪些接口，以这些存根为准。
3. 如果还是拿不准，到游戏的 CVR 绑定类（`PlayerBindings`、`PropBindings` 等）里查宿主导入项。导入项按模块侧的 API 命名，所以 `player.GetUsername()` 对应 `Player_fn_GetUsername_1`。

## 相关页面

[CVR 宿主函数](api/cvr-bindings.md)列出了 WASM 模块实际导入的函数名，[编写 WASM 脚本](authoring.md)介绍常规编写流程，[权限](permissions.md)解释读取属性时为什么可能抛出异常。
