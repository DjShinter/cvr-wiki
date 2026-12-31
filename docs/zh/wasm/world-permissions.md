---
title: 世界权限
description: "世界脚本向玩家申请可选权限（真实用户 ID、文件存储、玩家自己的文件）的方法、玩家看到的内容和授权结果的处理方式。"
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "6c3a99053c37"
---

世界脚本可以向玩家申请几项可选权限，包括获取玩家的真实用户 ID、使用指定配额的文件存储，以及读取玩家放入世界存储文件夹的文件。脚本通过 `WorldPermissions.Request` 提出请求，玩家在 Quick Menu 的权限页面作出选择，脚本随后通过 `OnWorldPermissionsChanged` 得知结果。只有世界脚本可以申请这些权限，玩家拒绝授权时，世界也应能继续正常使用。

## 各项权限的用途 [#what-each-permission-unlocks]

权限以 `WasmScripting.WorldPermissions` 类的字段表示。下表中的默认值是创建 `new WorldPermissions()` 后、尚未设置任何字段时的值。

| 字段 | 类型 | 默认值 | 授权后的功能 | 未授权时的行为 |
| --- | --- | --- | --- | --- |
| `AccessUserIdentity` | `bool` | `false` | `Player.GetUserId()` 返回每位玩家的真实用户 ID。 | 对所有玩家调用 `GetUserId()` 均返回 `00000000-0000-0000-0000-000000000000`。`GetUsername()` 不受此权限限制。 |
| `FileStorageApiAllowed` | `bool` | `false` | 使用[文件存储](file-storage.md) API。 | 所有 `FileStorage` 调用都会抛出异常（`GetTotalCapacity()` 除外），消息以 `File Storage API is currently not permitted.` 开头。 |
| `FileStorageReadRawFiles` | `bool` | `false` | 读取玩家复制到世界存储文件夹中的文件。当前游戏版本中，`WriteFile` 创建尚不存在的文件也需要此权限。 | 读取或删除某个名称对应的文件时，如果没有已保存的文件，就会抛出 `ArgumentNullException`，首次写入新文件时也是如此。 |
| `FileStorageStorageLimit` | `long` | `4194304`（4 MB） | 世界写入的所有数据可用的总配额，以字节为单位。 | 玩家从未对该世界的权限请求作出选择时，配额为 0。 |
| `HttpApiAllowed` | `bool` | `false` | 暂无功能。当前游戏版本未向脚本提供 HTTP API，仅保存玩家的选择。 | |
| `HttpAllowedDomains` | `string[]` | `null` | 暂无功能。域名会显示给玩家，并随玩家的选择一起保存。每项都必须以 `https://` 开头。 | |

用户 ID 权限也会影响世界以外的脚本。`Player.GetUserId()` 会根据当前所在世界的授权设置返回结果，因此玩家允许该世界获取真实用户 ID 后，同一客户端上的道具也能获取真实 ID。

## 权限申请 [#asking]

```csharp
public static void Request(WorldPermissions permissions);
public static WorldPermissions CurrentPermissions { get; }
```

在 `WorldPermissions` 对象中填写世界需要的权限，再将对象传给 `Request`。未设置的字段保留默认值，因此申请文件存储时也会同时申请 4 MB 的配额。

```csharp
using UnityEngine;
using WasmScripting;

public partial class AskForIdentity : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
    }

    void OnWorldPermissionsChanged()
    {
        Debug.Log("[Ask] user IDs allowed: " + WorldPermissions.CurrentPermissions.AccessUserIdentity);
    }
}
```

`Request` 会立即返回，不会直接告知授权结果。结果随后通过 `OnWorldPermissionsChanged` 传达，如果玩家忽略提示，则不会收到结果。以下规则决定玩家是否会看到权限提示。

| 规则 | 对脚本的影响 |
| --- | --- |
| 每次加载世界最多提示一次 | 第一次打开权限提示的请求会用完本次加载的提示机会。本次停留期间，后续的 `Request` 均无效果，即使申请的权限不同。重新加入世界会开始一次新的加载。 |
| 设置相同时不提示 | 如果请求与玩家为此世界保存的设置完全一致（包括所有开关、配额和域名列表），就不会打开提示。任何差异都会触发提示，包括减少所申请的权限。 |
| 按世界记住玩家的选择 | 授权结果按世界保存，以后每次进入此世界时都会读取，即使重启游戏也是如此。 |
| 在 `Start` 或之后提出申请 | 游戏要等世界加载完成后才会重置每次加载只提示一次的限制，并读取已保存的选择。如果上一个世界已显示过提示，那么在 `Awake` 或世界加载期间收到的 `OnWorldPermissionsChanged` 调用中发出的请求可能被丢弃。 |
| 申请滑动条上已有的配额 | 权限提示中的滑动条只有固定档位，玩家的选择会保存为最接近申请值的档位。如果申请值并非某一档位，保存的选择将始终与请求不符，玩家每次进入世界都会再次收到提示。 |
| 域名必须以 `https://` 开头 | 如果列表中有空项或使用其他协议，`Request` 会抛出异常，消息为 `only https protocol is allowed in http api`，且不会显示提示。由于尚未显示提示，可以修正列表后在本次停留期间重新申请。 |

配额档位为 1、2、3、4、6、8、12、16、24、32、48、64、96、128、192、256、384、512 和 768 KB，MB 档位使用相同的一组数值，之后还有 1、2、3、4、6、8、12 和 16 GB，其中 1 KB 为 1024 字节。默认的 4 MB 和 `64 * 1024` 都属于这些档位。

玩家只批准部分权限时，游戏也会原样保存其选择。如果玩家关闭了某项权限，下次进入世界时，已保存的设置就会与请求不同，因此每次进入时都会再次提示一次。通常这正是所需的行为。如果只希望申请一次，可以在玩家已经作出选择时跳过请求。

```csharp
using WasmScripting;

public partial class AskOnce : WasmBehaviour
{
    bool heardSavedChoices;

    void OnWorldPermissionsChanged()
    {
        heardSavedChoices = true;
    }

    void Start()
    {
        // Every saved answer has a quota of at least 1 KB (the slider's lowest step).
        // A world this player has never answered reports 0.
        bool answeredBefore = heardSavedChoices
            && WorldPermissions.CurrentPermissions.FileStorageStorageLimit > 0;
        if (answeredBefore) return;

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }
}
```

## 玩家看到的权限界面 [#what-the-player-sees]

提出请求后，游戏会打开 Quick Menu，并显示标题为「World Requesting Permissions」的对话框，内容为「This World is requesting certain permissions to function fully. Would you like to review and approve the requested permissions?」，即该世界需要一些权限才能完整运行，询问玩家是否愿意查看并批准这些权限。对话框有 Review 和 Ignore 两个按钮。

点击 Ignore 会关闭菜单，不会保存任何设置，也不会通知脚本，因此本次停留期间应将未响应视为拒绝授权。点击 Review 会打开「Configure World Permissions」页面，标题下方会显示世界 ID，并说明各开关的初始状态采用世界推荐的设置。

| 控件 | 作用 |
| --- | --- |
| User Identity | 设置 `AccessUserIdentity`。工具提示中提到用户名，但实际只有用户 ID 受此权限限制。 |
| File Storage | 设置 `FileStorageApiAllowed`。 |
| Read User Files | 设置 `FileStorageReadRawFiles`。File Storage 关闭时，此控件呈灰色且不可用。 |
| Open Storage Folder | 在文件资源管理器中打开该世界的 `LocalStorage` 文件夹（使用 Proton 时，在 Wine 自带的文件浏览器中打开）。 |
| File Storage Limit | 在配额档位之间选择的滑动条，以「4 MB」等文本显示数值。File Storage 关闭时，此控件呈灰色且不可用。 |
| HTTPS Requests | 设置 `HttpApiAllowed`，请求中的域名列表会显示在下方。 |
| Apply | 保存此世界的授权设置，并将结果传给脚本。 |

各开关的初始状态均来自脚本的请求，但玩家可以在点击 Apply 前切换任意开关，并调高或调低配额。玩家可能批准全部权限、只批准部分权限（例如允许文件存储但关闭 Read User Files，或选择低于申请值的配额），也可能全部拒绝。脚本需要处理每一种情况。

## 脚本接收授权结果的时机 [#when-your-script-learns-the-answer]

在世界中的任意 `WasmBehaviour` 上定义以下任一形式的事件方法。

```csharp
void OnWorldPermissionsChanged();
void OnWorldPermissionsChanged(WorldPermissions granted);
```

加载世界时，该事件会执行一次，传入这位玩家为世界保存的选择（如果从未作出选择，则所有开关关闭，配额为 0）。之后，每次玩家在权限提示页面或菜单中为此世界点击 Apply 时，事件都会再次执行。所有定义了此事件的脚本行为都会收到通知，包括非活动对象上的脚本行为。事件执行前，`WorldPermissions.CurrentPermissions` 已更新，如有使用事件参数，传入的也是同一个对象。在首次收到事件调用之前，`CurrentPermissions` 保存的是第一个表格中的类默认值。

在事件内部，新授权设置已经适用于 `FileStorage`，因此可以直接读取存档。`Player.GetUserId()` 是个例外。如果事件由玩家点击 Apply 触发，那么在事件返回之前，`GetUserId()` 仍会按照之前的设置返回结果。应在下一帧读取用户 ID，例如在事件中设置标志，再交由 `Update` 处理。

在此事件内部捕获脚本抛出的异常。大多数事件会捕获脚本未处理的异常并写入日志，但此事件不会。如果异常未被捕获，事件调用会在出错的脚本处停止，尚未轮到的脚本将错过此次通知（此时 `WorldPermissions.CurrentPermissions` 已保存新的选择），日志中只会显示 `TrapException`，不会显示脚本抛出的异常及其消息。脚本仍会继续运行，也会收到后续事件，但如果这一情况发生在玩家点击 Apply 之后，`Player.GetUserId()` 将继续按照之前的设置返回结果，直到重新加载世界。

## 后续修改或撤销授权 [#changing-or-revoking-a-choice-later]

玩家可以随时修改授权设置。在主菜单中打开世界详情页，点击 Permissions。游戏会打开同一权限页面，显示已经保存的选择。修改任意设置后，Apply 按钮即可使用。如果修改的是玩家当前所在世界的权限，脚本会立即收到 `OnWorldPermissionsChanged`。

玩家也可以撤销权限。关闭 File Storage 后，所有 `FileStorage` 调用从这一刻起都会再次抛出异常，因此应在事件中停止保存，避免等到下一次保存失败才处理。

## 道具和 avatar [#props-and-avatars]

道具和 avatar 中也有这套 API，但基本不起作用。`Request` 可以编译，调用后直接返回，不会提示或抛出异常。道具始终收不到 `OnWorldPermissionsChanged`，因此其 `CurrentPermissions` 会保留类默认值。其他玩家客户端上的 avatar 副本也是如此。对于 avatar 佩戴者自己的客户端，当前游戏版本会将世界的 `OnWorldPermissionsChanged` 发送给 avatar，因此此处的 `CurrentPermissions` 会反映世界的授权设置，但 avatar 仍然不能申请权限或使用 `FileStorage`。多个内容类型共用代码时，用 `#if CVR_SCRIPTING_CONTEXT_WORLD` 包裹权限相关的部分。

## 测试 [#testing]

游戏将授权结果保存在世界文件夹中的 `WasmPermissions.json` 文件内，与文件存储所使用的 `LocalStorage` 文件夹处于同一级。

| 系统 | 文件夹 |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\` |
| 使用 Proton 的 Linux | 安装游戏的 Steam 库中的 `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/` |

世界 ID 就是权限页面标题下方显示的 ID。Build & Test 会话使用的并非已发布世界的 ID，CCK 会为测试构建分配独立的 ID，因此测试会话有自己的授权设置和文件。

1. 使用 Build & Test 测试世界，并在权限提示中作出选择。
2. 离开世界，删除 `WasmPermissions.json`（如需同时清除存档，也可删除整个世界文件夹），再重新加载世界。游戏在加载世界时读取此文件，因此在世界内删除它要到下次加载时才会生效。
3. 分别测试以下选择：打开所有开关后点击 Apply，打开 File Storage 但关闭 Read User Files 后点击 Apply，关闭所有开关后点击 Apply，选择低于申请值的配额，以及点击 Ignore。
4. 进入已发布的世界，在停留期间通过该世界的详情页修改授权设置，并确认脚本随之调整行为。

将事件传来的结果写入日志，例如 `Debug.Log("[Save] storage=" + p.FileStorageApiAllowed + " raw=" + p.FileStorageReadRawFiles + " limit=" + p.FileStorageStorageLimit)`，因为游戏本身不会在日志中记录任何有关权限提示的信息。[编译错误与调试](errors-and-debugging.md#where-the-log-is)说明了日志的位置。

## 完整示例 [#complete-example]

此世界脚本可以在多次进入世界之间记住音乐音量。没有存储权限时，音量控制仍可使用，只是下次进入世界时会重置，文本标签会向玩家说明原因。如果允许文件存储但关闭 Read User Files，在当前游戏版本中只能更新已有存档，无法新建存档，标签也会说明这一情况。玩家在允许存储前选择的音量会保留下来，取得权限后再保存。如果写入失败（配额设得过小，或刚刚关闭了存储权限），脚本会将错误写入日志，滑动条仍可正常使用。

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

// World script. Remembers the music volume between visits when the player allows
// file storage, and keeps it for the current visit only when they don't.
public partial class MusicVolumeSave : WasmBehaviour
{
    public AudioSource music;
    public TMP_Text status;

    const string FileName = "settings.bin";
    const byte FormatVersion = 1;

    float volume = 0.5f;
    bool changedThisVisit; // the player moved the slider before storage was allowed
    bool storage;          // FileStorage calls are allowed
    bool canCreate;        // the save file may be created (see UsePermissions)
    bool hasFile;          // the save file exists
    bool loaded;

    void Start()
    {
        ApplyVolume();
        UsePermissions(WorldPermissions.CurrentPermissions);

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 64 * 1024, // a step on the quota slider
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions granted)
    {
        try
        {
            UsePermissions(granted);
        }
        catch (Exception e)
        {
            Debug.LogError("[MusicVolumeSave] " + e.GetBaseException().Message);
        }
    }

    // Wired to a UI Slider's On Value Changed (dynamic float).
    [ExternallyVisible]
    public void SetVolume(float value)
    {
        volume = Mathf.Clamp01(value);
        changedThisVisit = true;
        ApplyVolume();
        Save();
    }

    void UsePermissions(WorldPermissions p)
    {
        storage = p.FileStorageApiAllowed;
        // In the current game build, creating a file that does not exist yet
        // also needs FileStorageReadRawFiles. An existing file can be read and
        // overwritten with FileStorageApiAllowed alone.
        canCreate = storage && p.FileStorageReadRawFiles;

        if (storage && !loaded)
        {
            loaded = true;
            Load(apply: !changedThisVisit);
            if (changedThisVisit) Save(); // keep what the player chose this visit
        }
        ShowStatus();
    }

    void Load(bool apply)
    {
        try
        {
            hasFile = FileStorage.FileExists(FileName);
            if (!hasFile || !apply) return;
            CVRFile file = FileStorage.ReadFile(FileName);
            var reader = new BufferReader(file.Bytes);
            if (reader.Remaining < 5) return;
            reader.Read(out byte version);
            reader.Read(out float saved);
            if (version != FormatVersion || float.IsNaN(saved)) return;
            volume = Mathf.Clamp01(saved);
            ApplyVolume();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[MusicVolumeSave] could not read the save: " + e.GetBaseException().Message);
        }
    }

    void Save()
    {
        if (!storage || (!canCreate && !hasFile)) return;
        try
        {
            using var writer = new BufferWriter(8);
            writer.Write(FormatVersion);
            writer.Write(volume);
            FileStorage.WriteFile(FileName, writer.Span);
            hasFile = true;
        }
        catch (Exception e)
        {
            // Quota reached, or storage was turned off a moment ago.
            Debug.LogWarning("[MusicVolumeSave] could not save: " + e.GetBaseException().Message);
        }
        ShowStatus();
    }

    void ApplyVolume()
    {
        if (music != null) music.volume = volume;
    }

    void ShowStatus()
    {
        if (status == null) return;
        if (!storage)
            status.text = "Your volume is kept for this visit only. Allow File Storage in this world's permissions to keep it.";
        else if (canCreate || hasFile)
            status.text = "Your volume is saved for your next visit.";
        else
            status.text = "Saving also needs Read User Files in this game build.";
    }
}
```

将 UI Slider 的 On Value Changed 事件连接到 `SetVolume`，并在 Inspector 中指定音乐音源和文本标签。然后按上面的测试步骤逐项检查。无论玩家如何授权，滑动条都应正常工作，只有完整批准请求后，下次进入世界时才能恢复音量。

## 相关文档 [#related]

[文件存储](file-storage.md)介绍这些权限开放的 API、存储配额以及当前游戏版本中的特殊情况。[脚本的访问范围](permissions.md)介绍所有脚本都必须通过的检查，无论玩家授予哪些权限。[网络通信](networking.md)则无需申请权限。
