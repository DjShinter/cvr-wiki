---
title: API 约定
description: "ChilloutVR WASM API 的形式：CVR 类型的 Get 和 Set 方法、Unity 类型的属性、要导入的命名空间及列表副本。"
tags: [wasm, api, conventions]
sourceHash: "e685847facf2"
---

WASM API 中的 CVR 类型采用 `Get` 和 `Set` 方法，Unity 类型则保留 Unity 原有的属性。本页介绍这些接口的形式、需要导入的命名空间、与常规 Unity 代码不同的几项行为，以及近期 CCK 版本中发生变化的名称。封闭测试期间 API 仍在调整，如果之前能通过编译的调用突然出现编译错误，可以在本页查找原因。

## CVR 类型的方法 [#methods-on-cvr-types]

CVR 类型（`Player`、`Avatar`、`Prop`、`AvatarPoint`、`LocalPlayer` 等）中，几乎所有返回游戏数据的成员都是方法。这样可以从代码中直观看出每次调用都要向游戏查询数据。每帧读取一次值并存入局部变量，避免在循环中重复调用同一个读取方法。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;   // UnityEngine also has an Avatar type

public partial class ApiShapes : WasmBehaviour
{
    void Start()
    {
        Player player = LocalPlayer.PlayerObject;
        string name    = player.GetUsername();
        short netId    = player.GetNetworkId();
        AvatarPoint view = player.GetViewPoint();
        Avatar avatar  = player.GetWornAvatar();
        Prop[] props   = player.GetSpawnedProps();

        Player wearer  = avatar.GetWearer();
        string avatarId = avatar.GetContentId();
        Transform root = avatar.GetRootTransform();

        foreach (Prop prop in props)
        {
            Player spawner = prop.GetSpawner();
            Debug.Log("[Api] " + prop.GetName() + " by " + spawner.GetNetworkId());
        }

        Debug.Log("[Api] " + name + " " + netId + " " + avatarId + " " + root.position + " " + view.GetPointPosition() + " " + wearer.GetNetworkId());
    }

    void OnPortalCreated(Portal created)
    {
        Player spawner = created.Spawner;         // still a property
        Vector3 where  = created.GetPosition();   // a method
        bool anchored  = created.IsAnchored();
        Debug.Log("[Api] portal by " + spawner.GetNetworkId() + " at " + where + " anchored " + anchored);
    }
}
```

以上代码可在世界和道具脚本中运行。在 avatar 脚本中，`GetUsername()` 和 `root.position` 会抛出异常（见 [avatar 脚本](permissions.md#avatar-scripts)）。

部分成员仍采用属性形式。`LocalPlayer.PlayerObject` 和 `Networking.Ping` 都是每次读取时向游戏查询的属性。`Portal` 保留了 `Spawner`、`RootObject` 和 `RootTransform` 属性，同时提供 `GetPosition()`、`GetRotation()`、`SetPosition()`、`SetRotation()` 和 `IsAnchored()` 方法。`World` 提供 `World.GetCurrentWorld()` 以及 `Name` 和 `ContentId` 属性，但在当前游戏版本中，三者在世界脚本中均会失败。游戏抛出 `NotImplementedException`，脚本收到的是 `WasmRemoteException`，消息为 `The method or operation is not implemented.`

## Unity 类型的属性 [#properties-on-unity-types]

已绑定的 Unity 类型保留原有的属性和方法，例如 `transform.position`、`rigidbody.mass`、`light.color` 和 `text.text`（用于 `TextMeshProUGUI`）。每次访问仍需调用游戏，属性写入方法只对脚本所在内容中的对象有效（见[权限与访问控制](permissions.md#reading-and-changing)）。Unity 并非所有成员都有绑定，使用前应查看[类型参考](/wasm/api/types/)。

`Vector3`、`Quaternion`、`Color`、`Matrix4x4` 和 `Mathf` 等值类型的运算完全在模块内部执行，因此数学运算无需调用游戏。

## 需要导入的命名空间 [#namespaces-to-import]

在每个脚本开头同时添加 `using CVR;` 和 `using WasmScripting;`，引用 API 类型时省略命名空间前缀。有些类型在 Unity 编辑器和模块中的命名空间不同，例如 `Networking` 和 `SendType`，因此在一处可用的完全限定名称可能在另一处无法通过编译。

| 类型 | 用途 |
| --- | --- |
| `Networking` | `SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` 及其接受 `Span<byte>` 的重载、`WillMessageBeDropped(int)`、`NetworkCloggedPercentage()`、`Ping`、`GetServerStartTime()`、`GetServerUptime()`、`GetInstanceOwner()` 和委托 `OnReceiveMessage`。当前游戏版本中，`GetServerStartTime()` 返回 0，因此 `GetServerUptime()` 仅返回当前的 Unix 时间戳（毫秒），而 `GetInstanceOwner()` 无法返回实际的玩家。见[网络通信](networking.md)。 |
| `BufferWriter`、`BufferReader` | 打包和解包网络消息。见 [BufferReader 和 BufferWriter](api/buffer-reader-writer.md)。 |
| `FileStorage` | `ReadFile`、`WriteFile`、`DeleteFile`、`RenameFile`、`FileExists`、`GetFiles`、`GetFileSize`、`GetTotalSize`、`GetTotalCapacity`。仅限世界脚本，且须经玩家授权。见[文件存储](file-storage.md)。 |
| `WorldPermissions` | `Request(WorldPermissions)` 和 `CurrentPermissions`。仅限世界脚本。见[世界权限](world-permissions.md)。 |
| `WorldSettings` | `SetPropVisibility(bool)`、`SetPlayerVisibility(bool)`。仅限世界脚本。 |
| `WasmUtils` | `GetOwnerContext()`、`GetScopeContext(UnityEngine.Object)` 和 `GetObjectContext()`，最后一个方法无需向游戏查询即可返回构建时所针对的内容类型。 |
| `LocalPlayer` | `PlayerObject`、`GetPlaySpaceScale()`、`GetPlaySpaceOffset()`、`SetHeadHiddenCamera(Camera, bool)`、`Respawn()`。 |
| `LocalPlayer.CharacterController` | 本地玩家的移动、重力、跳跃、传送和速度。见 [LocalPlayer.CharacterController](api/character-controller.md)。 |
| `CVRInput` | 本地玩家的输入，以及在世界中覆盖输入。见 [CVR 输入](api/cvr-input.md)。 |

`Avatar` 同时存在于 `CVR.Avatar` 和 `UnityEngine.Avatar` 中，因此同时导入两个命名空间后，直接使用 `Avatar` 无法通过编译（`CS0104`）。按上例添加 `using Avatar = CVR.Avatar;` 即可。

## 列表和数组的副本 [#lists-and-arrays-are-copies]

返回列表或数组的绑定成员，例如 `Dropdown.options`、`Mesh.vertices` 和 `Renderer.materials`，每次都会向脚本返回一个新副本。通过 `dropdown.options.Add(...)` 或 `mesh.vertices[0] = ...` 等方式修改副本不会改变游戏中的数据。先将值读入变量，修改后再赋值回去（`renderer.materials = mats;`），或调用类型自身提供的修改方法（`dropdown.AddOptions(...)`、`mesh.SetVertices(...)`）。但这类列表中的对象有所不同，例如 `Dropdown.OptionData` 元素是对实际对象的引用，因此直接修改该元素会生效。

## 编译成功但无效果的调用 [#calls-that-compile-but-do-nothing]

`Debug.DrawLine` 和 `Debug.DrawRay` 可以通过编译，但不会绘制任何内容。仅限世界的调用在道具和 avatar 脚本中也能通过编译，但只返回默认值（见[脚本的运行方式](architecture.md#what-only-world-scripts-can-call)）。有些成员虽然在 CCK WASM 模块中声明，却未在游戏中绑定，例如 `CVR.CVRClone` 的所有成员，清单见[未开放的 API](api/not-exposed.md)。

## 已迁移的名称 [#names-that-have-moved]

`BufferReaderWriter` 已移除，改用 `BufferWriter` 写入，`BufferReader` 读取。`LocalPlayer.SetPosition`、`SetVelocity`、`SetRotation` 等移动相关调用已迁移到 `LocalPlayer.CharacterController`。原先以属性形式提供的玩家数据，如 `player.Username`，现已改为 `player.GetUsername()` 等方法。

读取用户名无需权限。只有 `GetUserId()` 需要世界权限 `AccessUserIdentity`，未获得权限时返回全零 ID。

原先可以通过编译的调用如果报出 `error CS1061: 'Player' does not contain a definition for 'Username'` 之类的错误，先查找该名称对应的方法（`GetUsername()`），再查看[类型参考](/wasm/api/types/)中的类型页面，或把脚本粘贴到[脚本验证器](validator.mdx)中。验证器会列出现有成员并建议最接近的名称。

## 相关页面 [#related]

[CVR API](api/cvr-bindings.md)列出了所有 CVR 调用及其使用规则，[编写 WASM 脚本](authoring.md)介绍脚本类的编写规则，[权限与访问控制](permissions.md)解释调用可能抛出异常的原因。
