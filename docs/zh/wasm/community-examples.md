---
title: 社区脚本示例
description: CVR 创作者分享的 WASM 项目、各项目展示的功能，以及使用当前 CCK 构建所需的修改。
tags: [wasm, examples, community]
sourceHash: "452207720110"
---

这里收录了 CVR 测试社区中创作者分享的 WASM 项目，并介绍各项目的功能以及适配当前 CCK（4.0.3-Preview.2-WASM）时需要更新的调用。大多数旧脚本遇到的兼容性问题都源于相同的 API 变更。原先以属性形式提供的成员改成了方法（如 `Player.Username` 现为 `GetUsername()`），`BufferReaderWriter` 拆分为 `BufferWriter` 和 `BufferReader`，本地玩家的移动接口则迁至 `LocalPlayer.CharacterController`。

## 新旧 API 对照 [#api-moves-to-check]

| 旧版写法 | 当前写法 |
| --- | --- |
| `player.Username`、`player.UserId` | `player.GetUsername()`、`player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write`，再调用 `Networking.SendMessage(w, ...)` 或使用 `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`、`SetVelocity`、`SetImmobilized`、`SignalDiscontinuity` | `LocalPlayer.CharacterController` 上的同名方法（`SetPosition` 接收 `updateGround` 标志） |

`LocalPlayer.PlayerObject`、`GetPlaySpaceScale()`、`GetPlaySpaceOffset()`、`SetHeadHiddenCamera()` 和 `Respawn()` 仍由 `LocalPlayer` 提供。

## GB Emulator [#gb-emulator]

| 项目 | 内容 |
| --- | --- |
| 世界 ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| 源代码 | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM 文件夹 | 当前游戏版本使用 `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\`。在世界的权限页面中点击 Open Storage Folder 按钮即可打开该文件夹。 |
| 操作方式 | 将 `.gb` 文件放入上述文件夹。在游戏中按 `Insert`，即可循环切换至检测到的下一个 ROM。 |

这是一套在 WASM 脚本内运行的完整 Game Boy 模拟器，具备 CPU 模拟、PPU 渲染、MBC3 内存映射控制器和手柄按键映射功能，展示了运行时能够承担的复杂任务。

模拟器用 `FileStorage.GetFiles()` 查找 ROM，再将其作为玩家自己的文件读取。这种读取方式仅适用于世界，且需要 Read User Files 权限（`FileStorageReadRawFiles`）。模拟器每帧在 `Update` 中模拟 CPU，遵守世界脚本的时间限制，即单次调用最多 200 毫秒、每秒约 200 毫秒（参见[限制](limits.md#compute-budget)），并将 LCD 画面绘制到 `Texture2D` 中。

模拟器通过 `System.Diagnostics.Stopwatch` 计时，该类型可以在脚本中正常构建和运行。不过，脚本验证器仍会对 `using System.Diagnostics;` 报出错误 `CVR0002`，导致验证失败。直接写出完整类型名 `System.Diagnostics.Stopwatch`，并省略 `using`，验证器便不会再就此报错。

构建前按上方的新旧 API 对照表检查调用。世界需要申请并获得 `FileStorageApiAllowed` 和 `FileStorageReadRawFiles` 权限。仓库中的 `Assets/test_UdonProgramSources/` 文件夹名是历史遗留，因为这些脚本改编自早期的 Udon（VRChat）移植版。

## Optime GBA [#optime-gba]

源代码见 https://github.com/Exterrata/CVROptimeGBA

Optime GBA 模拟器的移植版自带 `Proxies/` 目录，其中包含手写的 `WasmBehaviour`、`ExternallyVisibleAttribute` 及类型适配层（`Avatar`、`AvatarPoint`、`BufferReadWriter`、`FileStorage`、`LocalPlayer`、`Networking`、`Player`、`Prop`、`World`）。这些代码都编写于 CCK 提供自己的存根之前。

项目自带的 `Proxies/WasmBehaviour.cs` 通过运行时反射分发 `TriggerScriptEvent`，需要设置 `CCKWasmProjectDescriptor.enableReflection = true`，因此编译生成的 `.wasm` 会大得多。

迁移到当前 CCK 时，删除 `Proxies/` 并交由 CCK 的源代码生成器和存根处理分发，即可缩小模块体积并保持反射关闭。将 `BufferReadWriter` 适配层替换为 `BufferWriter` 和 `BufferReader`，再将模拟器代码中使用属性的调用（如 `player.Username`）改为调用 `Get*()` 方法。

这里收录的是较早的版本，需要完成上述重构后才能使用当前 CCK 正常构建。

## Example Gimmicks World [#example-gimmicks-world]

| 项目 | 内容 |
| --- | --- |
| 世界 ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| 源代码包 | `WasmExamplesWorld.unitypackage`（需要 ProBuilder、TextMeshPro 和最新的 WASM CCK） |

该世界会记录玩家的 `join`、`leave` 和 `respawn` 事件，并提供联网文字聊天功能。道具销毁区会将道具抬起、旋转并缩小，再调用 `Prop.Destroy()`。玩家分身像镜子一样呈现本地玩家。微缩世界则是在世界中放置的缩放版世界，配有补偿缩放比例的摄像机。此外还演示了几种简单的日志记录技巧。

安装包中共有七个脚本，其中四个需要稍加修改才能适配当前 CCK。

### 安装包内的脚本 [#scripts-in-the-package]

| 脚本 | 兼容性 | 说明 |
| --- | --- | --- |
| `CameraDepthHelper.cs` | 可用 | 仅用作标记的空脚本行为，不受变更影响。 |
| `NetworkManager.cs` | 需修改 | 将 `sender.Username` 改为 `sender.GetUsername()`，该调用无需权限。只有 `GetUserId()` 需要 `AccessUserIdentity`。 |
| `PlayerClone.cs` | 需修改 | `LocalPlayer.GetPosition()` 和 `GetRotation()` 已移至 `LocalPlayer.CharacterController`。`GetPlaySpaceScale()` 的用法不变。 |
| `PropDestroyer.cs` | 需修改 | 将 `prop.RootTransform` 改为 `prop.GetRootTransform()`。 |
| `SimpleLogger.cs` | 基本可用 | `System.IO.Path.GetFileNameWithoutExtension(filePath)` 只操作字符串，可以正常构建，但验证器会对 `System.IO.Path` 报出错误 `CVR0003`。改用基于 `LastIndexOf` 的简单辅助方法即可消除该错误。 |
| `SmallWorld.cs` | 可用 | 已使用 `GetPlaySpaceScale()`。 |
| `TextWall.cs` | 需修改 | `player.Username` 共出现四次（位于 `AddGlobalUserText`、`AddPlayerJoinedMessage`、`AddPlayerLeftMessage`、`AddPlayerRespawnedMessage`），均需改为 `player.GetUsername()`。 |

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

`PlayerClone.cs` 的代码片段演示了新的调用形式，安装包中的变量名可能有所不同。如果脚本还通过 `BufferReaderWriter` 打包网络消息，按本页开头表格中与缓冲区有关的条目进行修改。

### 沙箱验证器结果 [#cross-reference-against-the-sandbox-validator]

将未经修改的 `TextWall.cs` 粘贴到[脚本验证器](validator.mdx)，四处调用都会报出编译错误 `CS1061`（'Player' does not contain a definition for 'Username'），同时显示提示 `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`。修正后只会显示这条事件检测提示。

## 白名单示例 [#simple-whitelist]

这个简单的示例根据用户 ID 列表控制游戏对象的启用或回调的执行，可用于奖励装备、管理界面或仅向开发者显示的调试面板等。

### 初版代码片段（已过时） [#original-snippet-outdated]

最初发布的代码片段用了旧属性 `Player.UserId`，无法使用当前 CCK 编译。

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

该属性现已改为 `GetUserId()`，仍需要世界权限 `AccessUserIdentity`。未获得该权限时，游戏仅返回全零 GUID（`00000000-0000-0000-0000-000000000000`），因此世界须先申请权限才能取得实际 ID。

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
    private bool _checkNextFrame;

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
        // Right after the player presses Apply, GetUserId() still answers with the
        // previous choice, so run the check on the next frame.
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) _checkNextFrame = true;
    }

    private void Update()
    {
        if (!_checkNextFrame) return;
        _checkNextFrame = false;
        WhitelistCheck();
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

与初版相比，`UserId` 改为方法 `GetUserId()`。通过一次 `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` 申请并获准使用权限后，`GetUserId()` 便会返回实际 ID，而非全零 GUID。玩家同意权限申请后，`OnWorldPermissionsChanged()` 会安排在下一帧检查白名单，因为在该回调中调用 `GetUserId()` 仍会按玩家此前的选择返回结果。如果玩家拒绝授权，脚本会将该玩家视为未列入白名单，无额外提示。遇到空引用、空列表、空字符串或全零 GUID 时会提前返回，避免反复写入日志。

### 其他脚本中的用法 [#consuming-from-another-script]

```csharp
using UnityEngine;
using WasmScripting;

// World script. Shows the admin UI once the Whitelist has confirmed the local player.
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;
    public GameObject adminUi;

    private bool _shown;

    private void Update()
    {
        // The answer can arrive well after Start (the player may still be looking at
        // the permission prompt), so keep checking the cached flag until it is true.
        if (_shown || whitelist == null || !whitelist.IsWhitelisted) return;
        _shown = true;
        if (adminUi != null) adminUi.SetActive(true);
    }
}
```

`Whitelist.IsWhitelisted` 会缓存检查结果，因此其他脚本可以每帧以很低的开销检查该值，直到收到结果。

## 用户身份权限 [#permissions-reminder]

以上示例中，只有白名单需要权限。Example Gimmicks World 中的 `NetworkManager` 和 `TextWall` 调用 `GetUsername()`，无需申请权限。白名单调用 `GetUserId()`，须取得 `AccessUserIdentity`，否则只会得到全零 GUID，因此世界必须申请该权限。[世界权限](world-permissions.md)介绍玩家看到的提示、部分授权的处理情况以及如何重新测试权限提示。

## 相关页面 [#related]

将上述任一脚本粘贴到[脚本验证器](validator.mdx)，即可查看使用当前 CCK 时会产生哪些错误。[API 约定](api-conventions.md)解释了属性改为 `Get*()` 方法的原因，[CCK 更新日志](changelog/index.md)记录了各项 API 变更的时间，[事件](events.md)介绍了以上示例用到的玩家、道具及网络事件。
