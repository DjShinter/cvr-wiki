---
title: 社区示例
description: 介绍 CVR 创作者分享的 WASM 项目、各项目展示的功能，以及用当前 CCK 构建时需要做的修改。
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

这里收录了创作者在 CVR 测试社区分享的 WASM 项目，说明每个项目展示了什么，以及要用当前 CCK（4.0.3-Preview.2-WASM）构建时需要更新哪些调用。旧脚本大多在同几处遇到兼容问题。原来以属性提供的成员改成了方法（`Player.Username` 现在是 `GetUsername()`），`BufferReaderWriter` 被拆分为 `BufferWriter` 和 `BufferReader`，本地玩家的移动接口则移到了 `LocalPlayer.CharacterController`。

## 需要检查的 API 变更

| 旧版 | 当前版本 |
| --- | --- |
| `player.Username`、`player.UserId` | `player.GetUsername()`、`player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` 或 `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()`／`GetRotation()` | `LocalPlayer.CharacterController.GetPosition()`／`GetRotation()` |
| `LocalPlayer.SetPosition(p)`、`SetVelocity`、`SetImmobilized`、`SignalDiscontinuity` | 调用 `LocalPlayer.CharacterController` 上的同名方法（`SetPosition` 接收 `updateGround` 标志） |

`LocalPlayer.PlayerObject`、`GetPlaySpaceScale()`、`GetPlaySpaceOffset()`、`SetHeadHiddenCamera()` 和 `Respawn()` 仍在 `LocalPlayer` 上。

## GB Emulator

| 字段 | 值 |
| --- | --- |
| 世界 ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| 源代码 | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM 文件夹 | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| 用法 | 把 `.gb` 文件放进上面的文件夹。在游戏里按 `Insert`，就能切换到检测到的下一个 ROM。 |

这是一个完全在 WASM 脚本中运行的 Game Boy 模拟器，包含 CPU 模拟、PPU 渲染、MBC3 内存映射控制器和手柄按键映射。你可以用它了解 WASM 运行时能承担多复杂的工作。

模拟器用 `FileStorage.GetFiles()` 查找 ROM，再读取文件的原始内容。这种读取方式仅供世界使用，需要 `FileStorageReadRawFiles` 权限。CPU 模拟在每帧的 `Update` 中执行，控制在单次调用的 epoch 时间预算内（当前游戏构建版本给世界虚拟机的预算是 50 毫秒）。LCD 画面绘制到 `Texture2D` 上。

计时使用 `System.Diagnostics.Stopwatch`。由于该命名空间中有 `Process`，验证器会把 `System.Diagnostics` 标为禁用。`Stopwatch` 只负责计时。如果你只用 Stopwatch，可以把这条警告视为误报。

构建前，按上面的表核对 API 调用。世界需要申请并获得 `FileStorageApiAllowed` 和 `FileStorageReadRawFiles` 权限。仓库中的 `Assets/test_UdonProgramSources/` 文件夹沿用了早期的名字，因为这些脚本是从更早的 Udon（VRChat）移植版改写的。

## Optime GBA

源代码见 https://github.com/Exterrata/CVROptimeGBA

这是 Optime GBA 模拟器的移植版。项目自带 `Proxies/` 目录，里面有手写的 `WasmBehaviour`、`ExternallyVisibleAttribute` 以及各类型的适配层（`Avatar`、`AvatarPoint`、`BufferReadWriter`、`FileStorage`、`LocalPlayer`、`Networking`、`Player`、`Prop` 和 `World`）。这些代码写于 CCK 提供自己的存根之前。

项目里的 `Proxies/WasmBehaviour.cs` 通过运行时反射分发 `TriggerScriptEvent`，需要启用 `CCKWasmProjectDescriptor.enableReflection = true`，编译出来的 `.wasm` 会大很多。

如果你要把项目迁移到当前 CCK，删除 `Proxies/`，交给 CCK 的源代码生成器和存根处理事件分发。这样可以缩小模块，也可以继续关闭反射。用 `BufferWriter` 和 `BufferReader` 取代 `BufferReadWriter` 适配层，并把模拟器中按属性读取值的写法（例如 `player.Username`）改为调用 `Get*()` 方法。

这里收录的是较早的版本。用当前 CCK 构建前，需要先完成上述修改。

## Example Gimmicks World

| 字段 | 值 |
| --- | --- |
| 世界 ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| 源码包 | `WasmExamplesWorld.unitypackage`（需要 ProBuilder、TextMeshPro 和最新的 WASM CCK） |

这个世界会记录玩家的 `join`、`leave` 和 `respawn` 事件，并提供联网文字聊天。世界里还有一个销毁道具的区域，先让道具升起、旋转和缩小，再调用 `Prop.Destroy()`。玩家分身会像镜子一样呈现本地玩家的样子。迷你世界则在世界中放入了按比例缩小的场景，并用摄像机补偿缩放。示例还展示了几种简单的日志写法。

包里有七个脚本，其中四个需要稍作修改才能配合当前 CCK 使用。

### 包内脚本

| 脚本 | 状态 | 说明 |
| --- | --- | --- |
| `CameraDepthHelper.cs` | 可用 | 仅作标记的空行为组件。 |
| `NetworkManager.cs` | 需要修改 | 把 `sender.Username` 改为 `sender.GetUsername()`，调用时无需权限。只有 `GetUserId()` 需要 `AccessUserIdentity`。 |
| `PlayerClone.cs` | 需要修改 | `LocalPlayer.GetPosition()` 和 `GetRotation()` 已移到 `LocalPlayer.CharacterController`。`GetPlaySpaceScale()` 的用法不变。 |
| `PropDestroyer.cs` | 需要修改 | 把 `prop.RootTransform` 改为 `prop.GetRootTransform()`。 |
| `SimpleLogger.cs` | 基本可用 | `System.IO.Path.GetFileNameWithoutExtension(filePath)` 只处理字符串，但验证器会把 `System.IO.Path` 标为禁用。用 `LastIndexOf` 写个小函数替换这次调用，就能消除警告。 |
| `SmallWorld.cs` | 可用 | 已经使用 `GetPlaySpaceScale()`。 |
| `TextWall.cs` | 需要修改 | `player.Username` 出现了四次（`AddGlobalUserText`、`AddPlayerJoinedMessage`、`AddPlayerLeftMessage` 和 `AddPlayerRespawnedMessage`），都要改为 `player.GetUsername()`。 |

### 使用当前 CCK 所需的修改

```csharp
// NetworkManager.cs
-  SimpleLogger.Info($"Received message from {sender.Username}: {message.Length} bytes");
+  SimpleLogger.Info($"Received message from {sender.GetUsername()}: {message.Length} bytes");
```

```csharp
// PropDestroyer.cs
-  Transform rootTransform = prop.RootTransform;
+  Transform rootTransform = prop.GetRootTransform();
```

```csharp
// TextWall.cs — apply to every Username reference
-  InternalAddMessage($"\n<color=#4ECDC4><b>{player.Username}</b></color> {text}");
+  InternalAddMessage($"\n<color=#4ECDC4><b>{player.GetUsername()}</b></color> {text}");
```

```csharp
// PlayerClone.cs
-  Vector3 position = LocalPlayer.GetPosition();
-  Quaternion rotation = LocalPlayer.GetRotation();
+  Vector3 position = LocalPlayer.CharacterController.GetPosition();
+  Quaternion rotation = LocalPlayer.CharacterController.GetRotation();
```

`PlayerClone.cs` 的片段展示了调用方式，包里的变量名可能不同。如果脚本还用 `BufferReaderWriter` 打包网络消息，请按本页开头表格中的缓冲区条目修改。

### 用沙箱验证器核对

把原版 `TextWall.cs` 粘贴到[脚本验证器](validator.mdx)，会看到 4 处 `` `Player.Username` not found ``，最接近的匹配提示为 `GetUsername`。验证器还会显示提示信息 `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`。修改后只会显示那条事件提示。

## 简单白名单

你可以按用户 ID 列表决定是否启用 GameObject 或执行回调。这个写法适合发放奖励装备、控制管理界面的可见性，或只给开发者显示调试面板。

### 原版代码片段（已过时）

发布时的代码用的是旧属性 `Player.UserId`，在当前 CCK 下无法编译。

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

该属性现在改成了 `GetUserId()` 方法，仍然需要世界权限 `AccessUserIdentity`。缺少这项权限时，游戏返回全零 GUID（`00000000-0000-0000-0000-000000000000`），所以世界需要先申请权限才能读取实际的用户 ID。

### 修正版（当前 CCK）

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Whitelist : WasmBehaviour
{
    [SerializeField] private string[] _whitelist;
    [SerializeField] private GameObject _rewardObject;

    public bool IsWhitelisted { get; private set; }

    private Player _localPlayer;
    private bool _permissionRequested;

    private void Start()
    {
        _localPlayer = LocalPlayer.PlayerObject;

        // GetUserId() requires AccessUserIdentity. Request it once, then re-check on change.
        if (!WorldPermissions.CurrentPermissions.AccessUserIdentity && !_permissionRequested)
        {
            WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
            _permissionRequested = true;
            return;
        }

        WhitelistCheck();
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) WhitelistCheck();
    }

    private void WhitelistCheck()
    {
        if (_localPlayer == null) { Debug.LogError("Whitelist: _localPlayer null"); return; }
        if (_whitelist == null || _whitelist.Length == 0) return;

        // Without AccessUserIdentity the game returns an all-zero GUID.
        string userId = _localPlayer.GetUserId();
        if (string.IsNullOrEmpty(userId) || userId == "00000000-0000-0000-0000-000000000000") return;

        foreach (string entry in _whitelist)
        {
            if (entry == userId)
            {
                IsWhitelisted = true;
                RewardPlayer();
                return;
            }
        }
        IsWhitelisted = false;
    }

    private void RewardPlayer()
    {
        if (_rewardObject != null) _rewardObject.SetActive(true);
    }
}
```

原来的 `UserId` 已改为 `GetUserId()` 方法。调用一次 `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` 即可申请权限，获准后 `GetUserId()` 就能返回实际 ID。用户在提示框中同意授权后，`OnWorldPermissionsChanged()` 会重新执行检查。如果用户拒绝授权，示例会按未列入白名单处理。遇到空引用、空值或全零 GUID 时会提前返回，避免刷屏。

### 在其他脚本中使用

```csharp
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;

    private void Start()
    {
        if (whitelist != null && whitelist.IsWhitelisted)
            ShowAdminUi();
    }
}
```

`Whitelist.IsWhitelisted` 会缓存首次检查的结果，其他脚本可以直接读取，无需每帧调用绑定。

## 权限提醒

白名单示例需要单独申请用户身份权限。Gimmicks 世界中的 `NetworkManager` 和 `TextWall` 调用 `GetUsername()`，无需这项权限。白名单使用 `GetUserId()`，需要 `AccessUserIdentity`。没有这项权限时只能读到全零 GUID，因此世界要先申请它。完整的申请与授权流程见[世界权限](world-permissions.md)。

## 相关页面

你可以把上面的脚本粘贴到[脚本验证器](validator.mdx)，看看在当前 CCK 下会报哪些错。[API 约定](api-conventions.md)说明属性为什么要改为 `Get*()` 方法，[CCK 更新日志](changelog/index.md)记录各 API 的迁移时间，[事件](events.md)介绍示例中用到的玩家、道具和网络事件。
