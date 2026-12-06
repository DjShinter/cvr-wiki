---
title: 社区脚本示例
description: CVR 创作者分享的 WASM 项目，涵盖各项目的示例功能以及适配当前 CCK 所需的修改。
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

本页收录创作者在 CVR 测试社区分享的 WASM 项目，介绍各项目展示的功能，并指出使用当前 CCK（4.0.3-Preview.2-WASM）构建时须更新的调用。多数旧脚本的兼容问题集中在几处 API 变更。原先通过属性提供的值改用方法读取，例如 `Player.Username` 改为 `GetUsername()`。`BufferReaderWriter` 拆分为 `BufferWriter` 和 `BufferReader`，控制本地玩家移动的接口则迁至 `LocalPlayer.CharacterController`。

## 新旧 API 对照 [#api-moves-to-check]

| 旧版写法 | 当前写法 |
| --- | --- |
| `player.Username`、`player.UserId` | `player.GetUsername()`、`player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write`，再调用 `Networking.SendMessage(w, ...)` 或使用 `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()`、`GetRotation()` | `LocalPlayer.CharacterController.GetPosition()`、`GetRotation()` |
| `LocalPlayer.SetPosition(p)`、`SetVelocity`、`SetImmobilized`、`SignalDiscontinuity` | `LocalPlayer.CharacterController` 的同名方法，其中 `SetPosition` 接收 `updateGround` 标志 |

`LocalPlayer.PlayerObject`、`GetPlaySpaceScale()`、`GetPlaySpaceOffset()`、`SetHeadHiddenCamera()` 和 `Respawn()` 仍由 `LocalPlayer` 提供。

## GB Emulator [#gb-emulator]

| 项目 | 内容 |
| --- | --- |
| 世界 ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| 源代码 | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM 文件夹 | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| 操作方式 | 将 `.gb` 文件放入上述文件夹，然后在游戏中按 `Insert` 循环切换。每按一次，就会切换到检测到的下一个 ROM。 |

GB Emulator 是一套在 WASM 脚本中运行的完整 Game Boy 模拟器，涵盖 CPU 模拟、PPU 渲染、MBC3 内存映射控制器和手柄按键映射，可用来了解 WASM 运行时能够承担多复杂的任务。

模拟器通过 `FileStorage.GetFiles()` 查找 ROM，随后读取原始文件内容。只有世界脚本可以这样读取，而且须取得 `FileStorageReadRawFiles` 权限。模拟器每帧在 `Update` 中模拟 CPU，将耗时控制在单次调用的 epoch 时间预算内（当前游戏版本中，世界虚拟机的单次调用预算为 50 毫秒），并将 LCD 画面绘制到 `Texture2D` 上。

模拟器用 `System.Diagnostics.Stopwatch` 计时。由于其中包含 `Process`，脚本验证器会将整个 `System.Diagnostics` 命名空间标记为禁用。`Stopwatch` 只用于计时，因此如果只使用 Stopwatch，可以将这条警告视为误报。

构建前先根据本页的 API 对照表核对调用。世界须申请并获准使用 `FileStorageApiAllowed` 和 `FileStorageReadRawFiles`。仓库中的 `Assets/test_UdonProgramSources/` 沿用了早期的文件夹名，因为这些脚本改编自更早的 Udon（VRChat）移植版。

## Optime GBA [#optime-gba]

源代码位于 https://github.com/Exterrata/CVROptimeGBA

这是 Optime GBA 模拟器的移植版。项目自带 `Proxies/` 目录，其中包含手写的 `WasmBehaviour`、`ExternallyVisibleAttribute` 和类型适配层（`Avatar`、`AvatarPoint`、`BufferReadWriter`、`FileStorage`、`LocalPlayer`、`Networking`、`Player`、`Prop` 和 `World`）。这些实现都早于 CCK 自带的存根。

项目中的 `Proxies/WasmBehaviour.cs` 依靠运行时反射分发 `TriggerScriptEvent`，因此必须设置 `CCKWasmProjectDescriptor.enableReflection = true`，这会显著增大编译生成的 `.wasm` 文件。

迁移到当前 CCK 时，删除 `Proxies/`，由 CCK 的源代码生成器和存根负责分发事件，既能缩小模块，也可继续关闭反射。改用 `BufferWriter` 和 `BufferReader`，替换原有的 `BufferReadWriter` 适配层，并将模拟器中读取属性的写法（例如 `player.Username`）改为调用 `Get*()` 方法。

这里收录的是较早的版本，完成上述重构后才能用当前 CCK 正常构建。

## Example Gimmicks World [#example-gimmicks-world]

| 项目 | 内容 |
| --- | --- |
| 世界 ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| 源代码包 | `WasmExamplesWorld.unitypackage`（依赖 ProBuilder、TextMeshPro 和最新的 WASM CCK） |

这个世界会将玩家的 `join`、`leave` 和 `respawn` 事件写入日志，并提供联网文字聊天。道具销毁区会先让道具升起、旋转并缩小，再调用 `Prop.Destroy()`。玩家分身像镜子一样呈现本地玩家，微缩世界则是嵌在当前世界中的一个缩小版世界，配有摄像机补偿比例变化。项目还演示了几种简单的日志记录方法。

安装包内有七个脚本，其中四个须稍作调整才能用当前 CCK 构建。

### 安装包内的脚本 [#scripts-in-the-package]

| 脚本 | 兼容性 | 说明 |
| --- | --- | --- |
| `CameraDepthHelper.cs` | 可用 | 这是仅用于标记的空脚本行为，不受接口变更影响。 |
| `NetworkManager.cs` | 需修改 | 将 `sender.Username` 改为 `sender.GetUsername()`，读取用户名无需权限。只有 `GetUserId()` 需要 `AccessUserIdentity`。 |
| `PlayerClone.cs` | 需修改 | `LocalPlayer.GetPosition()` 和 `GetRotation()` 已迁至 `LocalPlayer.CharacterController`，`GetPlaySpaceScale()` 仍按原有方式调用。 |
| `PropDestroyer.cs` | 需修改 | 将 `prop.RootTransform` 改为调用 `prop.GetRootTransform()`。 |
| `SimpleLogger.cs` | 基本可用 | `System.IO.Path.GetFileNameWithoutExtension(filePath)` 只处理字符串，不访问文件系统，但脚本验证器仍会将 `System.IO.Path` 标记为禁用。用 `LastIndexOf` 实现一个简单的辅助方法即可消除警告。 |
| `SmallWorld.cs` | 可用 | 脚本已调用 `GetPlaySpaceScale()`，可以沿用现有写法。 |
| `TextWall.cs` | 需修改 | 将四处 `player.Username`（位于 `AddGlobalUserText`、`AddPlayerJoinedMessage`、`AddPlayerLeftMessage` 和 `AddPlayerRespawnedMessage`）均改为 `player.GetUsername()`。 |

### 当前 CCK 所需的代码修改 [#required-edits-for-current-cck]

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

`PlayerClone.cs` 的片段示范了调用方式，实际安装包中的变量名可能不同。如果脚本还用 `BufferReaderWriter` 封装网络消息，按本页开头的对照表更新缓冲区相关调用。

### 沙箱验证器结果 [#cross-reference-against-the-sandbox-validator]

将未修改的 `TextWall.cs` 粘贴到[脚本验证器](validator.mdx)，会出现 4 处 `` `Player.Username` not found ``，最接近的匹配项为 `GetUsername`，并会看到事件检测提示 `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`。修改后只会保留这条事件提示。

## 白名单示例 [#simple-whitelist]

这个示例通过用户 ID 列表决定是否启用游戏对象或执行回调，可用于发放奖励装备、限制管理界面的可见范围，或仅向开发者显示调试面板。

### 初版代码片段（已过时） [#original-snippet-outdated]

最初发布的代码使用旧属性 `Player.UserId`，因此无法用当前 CCK 编译。

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

原先的属性已改为 `GetUserId()` 方法，调用仍受世界权限 `AccessUserIdentity` 限制。未获授权时，游戏只返回全零 GUID（`00000000-0000-0000-0000-000000000000`），因此世界必须先申请权限，才能读取实际的用户 ID。

### 当前 CCK 适用的修正版 [#fixed-version-current-cck]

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

旧版的 `UserId` 改用 `GetUserId()` 方法读取。调用一次 `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` 即可申请权限，获准后 `GetUserId()` 就会返回实际 ID。玩家在权限提示框中同意后，`OnWorldPermissionsChanged()` 会重新检查白名单。如果玩家拒绝授权，脚本将其视为未列入白名单，不另行提示。遇到空引用、空列表、空字符串或全零 GUID 时会提前返回，避免反复写入日志。

### 其他脚本中的用法 [#consuming-from-another-script]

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

`Whitelist.IsWhitelisted` 会缓存首次检查的结果，其他脚本可直接读取，省去每帧调用绑定的开销。

## 用户身份权限 [#permissions-reminder]

在以上读取用户名和用户 ID 的示例中，只有白名单示例需要申请权限。Example Gimmicks World 的 `NetworkManager` 和 `TextWall` 调用 `GetUsername()`，无需取得权限。白名单用 `GetUserId()` 读取用户 ID，须取得 `AccessUserIdentity`。如果没有授权，游戏只会返回全零 GUID，因此世界必须先申请这项权限。完整的申请与授权流程见[世界权限](world-permissions.md)。

## 相关页面 [#related]

将上述任一脚本粘贴到[脚本验证器](validator.mdx)，即可查看它在当前 CCK 下会报出哪些错误。[API 约定](api-conventions.md)解释了为何将属性改为 `Get*()` 方法，[CCK 更新日志](changelog/index.md)记录了各项接口变更的时间，[事件](events.md)则介绍示例中用到的玩家、道具和网络事件。
