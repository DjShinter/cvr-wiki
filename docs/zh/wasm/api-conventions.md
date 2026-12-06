---
title: API 约定
description: CVR 和 Unity API 的方法与属性约定，以及 WASM API 中已迁移的接口。
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

CVR API 采用显式的 `Get*()` 和 `Set*()` 方法，提醒调用方每次都要跨边界封送数据，而 UnityEngine 和库 API 则沿用原有的属性访问方式。封闭测试期间，API 仍在调整，偶尔会有破坏性变更。原先通过属性访问的接口如果改成了方法，可在本页查找新用法。

## CCK 4.0.3-Preview.2-WASM 的脚本接口 [#author-facing-surface-as-of-cck-403-preview2-wasm]

### CVR 类型的方法约定 [#methods-not-properties-on-cvr-types]

在 CVR 类型中，凡是返回经包装的宿主对象或需要跨越虚拟机边界的操作，都通过方法提供。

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

每次调用都要在宿主和 WASM 模块之间封送数据，而与读取属性相比，显式调用方法更能体现这项开销。以 `player.Username` 为例，在高频循环中很容易把它当作简单的属性读取，但每读一次都会与宿主往返通信一次。

### 保留的旧版属性 [#legacy-properties-that-remain]

CVR 类型尚未全部迁移，例如 `CVR.Portal` 仍提供若干属性。

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

`CVR.World` 也保留了 `Name` 和 `ContentId` 两个属性，后续预览版可能会将它们改为 `Get*()` 方法。至于 2026-11-28 的 public-scripting 游戏构建版本（构建 ID 27001621），`World` 的三个宿主函数都会抛出 `NotImplementedException`。

### UnityEngine 和 TMPro 的属性 [#unityengine--tmpro-unchanged]

对于 Unity 代码惯用的属性，WASM 绑定保留了原有的访问方式。

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

对受作用域限制的 Unity 属性赋值时，绑定类会检查访问权限，通常只有满足 `CVRScriptScopeContext.Self` 才能写入。具体规则见权限页的[实用规则](permissions.md#rules-of-thumb)。

## `WasmScripting` 中的静态类型 [#static-types-in-wasmscripting]

这些辅助功能由 `WasmScripting` 命名空间下的静态类提供，其 CCK 存根会编译到 `Assembly-CSharp.dll` 中。

| 类型 | 成员 |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`、`SendMessage(BufferWriter, ...)`、`WillMessageBeDropped(int)`、`NetworkCloggedPercentage()`、`GetInstanceOwner()`（在当前游戏版本中只是占位实现，不会返回实际玩家，详见[网络通信](networking.md#authority-patterns)）、`Ping` 属性、`GetServerStartTime()`、`GetServerUptime()` 和 `OnReceiveMessage` 委托。 |
| `WasmScripting.FileStorage` | `ReadFile`、`WriteFile`、`DeleteFile`、`RenameFile`、`FileExists`、`GetFiles`、`GetFileSize`、`GetTotalSize`、`GetTotalCapacity`。由于没有 `CanUseFileStorage` 或 `RequestUseFileStorage` 辅助方法，需直接调用 `WorldPermissions.Request`。 |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)` 方法和 `CurrentPermissions` 静态属性。 |
| `WasmScripting.WasmUtils` | `GetObjectContext()` 由模块内部处理，无需从宿主导入，而 `GetScopeContext(UnityEngine.Object)` 和 `GetOwnerContext()` 都需要调用宿主。 |
| `WasmScripting.BufferWriter`、`WasmScripting.BufferReader` | 用于网络消息的二进制打包。详见 [BufferReader 与 BufferWriter](api/buffer-reader-writer.md)。 |

`CVR` 命名空间也提供以下静态类型。

| 类型 | 成员 |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`、`GetPlaySpaceScale()`、`GetPlaySpaceOffset()`、`SetHeadHiddenCamera(Camera, bool)`、`Respawn()`。 |
| `CVR.LocalPlayer.CharacterController` | 控制本地玩家的移动、重力、跳跃、传送和速度。`TeleportTo`、`SetPosition` 和 `SetVelocity` 等移动方法现已迁入该类型。详见 [LocalPlayer.CharacterController](api/character-controller.md)。 |
| `CVR.WorldSettings` | `SetPropVisibility(bool)` 和 `SetPlayerVisibility(bool)`，均仅限世界脚本使用。 |
| `CVR.CVRInput` | 提供输入值和覆盖输入的接口。详见 [CVRInput](api/cvr-input.md)。 |

## 列表和数组的返回值 [#lists-and-arrays-are-copies]

通过已绑定的属性或方法获取列表或数组时，例如访问 `Dropdown.options`、`Mesh.vertices` 或 `Renderer.materials`，脚本每次得到的都是新的副本。因此，即使按常规 Unity 代码的写法执行 `dropdown.options.Add(...)` 或 `mesh.vertices[0] = ...`，修改的也只是副本，游戏中的数据不会随之改变。要使修改生效，可先把值读入变量，修改后再赋回原属性（`renderer.materials = mats;`），也可直接调用类型提供的修改方法（`dropdown.AddOptions(...)`、`mesh.SetVertices(...)`）。列表本身是副本，但列表项可以是指向实际对象的有效句柄，例如直接修改其中一个 `Dropdown.OptionData` 仍会生效。

## 已知移除或迁移的接口 [#known-removed-surface]

`BufferReaderWriter` 已移除，写入和读取分别改用 `BufferWriter` 和 `BufferReader`。`LocalPlayer.SetPosition`、`SetVelocity`、`SetRotation` 等移动方法则迁到了 `LocalPlayer.CharacterController`。

`AccessUserIdentity` 这项世界权限只在调用 `GetUserId()` 时需要，读取用户名不受此限制。

## 接口迁移的排查步骤 [#how-to-tell-if-a-surface-has-moved]

如果原先能编译的调用现在出现 `error CS1061: 'Player' does not contain a definition for 'Username'`，可按以下顺序排查。

1. 查阅本页，找到迁移后的方法名（`GetUsername()`）。
2. 查看 CCK 存根（`CVR.Player`、`WasmScripting.Networking` 及 `Assembly-CSharp.dll` 中的其他存根类），以这些类为准确认模块侧可见的接口。
3. 在游戏的 CVR 绑定类（`PlayerBindings`、`PropBindings` 等）中查找宿主导入项，以确认仍有疑问的接口。导入项沿用模块侧的 API 名称，例如 `player.GetUsername()` 对应 `Player_fn_GetUsername_1`。

## 相关页面 [#related]

[CVR 宿主函数](api/cvr-bindings.md)列出了 WASM 模块导入时使用的原始绑定名称。[编写 WASM 脚本](authoring.md)介绍常用的编写流程，[权限](permissions.md)说明属性读取可能抛出异常的原因。
