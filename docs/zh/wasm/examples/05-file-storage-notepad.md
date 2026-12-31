---
title: "05：文件存储记事本"
description: 用于世界的记事本，通过 UI 事件接收输入，申请世界权限并用 FileStorage 将文本保存到磁盘。
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "0defd506ec88"
---

这个世界记事本将文本保存在玩家的电脑上，下次进入世界时仍可读取。玩家在 `TMP_InputField` 中输入文本，Save、Load 和 Clear 按钮分别用于将文本写入 `FileStorage` 文件、读取文件和删除文件。首次加载时，脚本会向玩家申请文件存储权限，配额为 64 KB。即使玩家拒绝授权，记事本仍可操作，并会显示状态消息。文件存储仅限世界使用。

## 场景配置 [#scene-setup]

1. 在世界中创建一个世界空间的 `Canvas`。
2. 添加一个 `TMP_InputField` 子对象作为输入框，可按需启用多行输入。
3. 添加一个 `TextMeshProUGUI` 子对象显示状态消息，也可再添加一个用于显示读出的文本。
4. 添加三个 `Button` 子对象，分别命名为 `SaveBtn`、`LoadBtn` 和 `ClearBtn`。
5. 创建一个带有 `Notepad` 组件的 GameObject。将 `Input Field` 指向输入框，`Status Label` 指向状态栏，`Display Label` 指向显示读出文本的标签（也可留空）。`File Name` 默认为 `notepad.txt`。
6. 在输入框的 On Value Changed (String) 列表中添加一项调用，将目标设为 `Notepad`，并从顶部的动态调用区域选择 `OnTextChanged`，使每次按键都能传入当前文本。
7. 在各按钮的 On Click () 列表中分别选择 `OnSaveClicked`、`OnLoadClicked` 或 `OnClearClicked`。

## 代码 [#code]

此脚本用于世界。

```csharp
using System;
using System.Text;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Notepad : WasmBehaviour
{
    public TMP_InputField inputField;
    public TextMeshProUGUI displayLabel;
    public TextMeshProUGUI statusLabel;
    public string fileName = "notepad.txt";

    [WasmSerialized] private string pendingText = string.Empty;
    [WasmSerialized] private bool permissionsRequested;

    void Start()
    {
        if (!permissionsRequested)
        {
            WorldPermissions.Request(new WorldPermissions
            {
                FileStorageApiAllowed = true,
                // The current game build cannot create a file without this.
                FileStorageReadRawFiles = true,
                FileStorageStorageLimit = 64 * 1024,
            });
            permissionsRequested = true;
        }
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnTextChanged(string text)
    {
        pendingText = text ?? string.Empty;
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("FileStorage permission not granted.");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(pendingText);
            FileStorage.WriteFile(fileName, bytes.AsSpan());
            SetStatus($"Saved {bytes.Length} bytes.");
        }
        catch (Exception ex)
        {
            SetStatus($"Save failed: {ex.Message}");
        }
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnClearClicked()
    {
        try
        {
            if (FileStorage.FileExists(fileName))
                FileStorage.DeleteFile(fileName);
            pendingText = string.Empty;
            if (inputField != null) inputField.SetTextWithoutNotify(string.Empty);
            if (displayLabel != null) displayLabel.text = string.Empty;
            SetStatus("Cleared.");
        }
        catch (Exception ex)
        {
            SetStatus($"Clear failed: {ex.Message}");
        }
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Permission granted.");
            LoadFromDisk();
        }
        else
        {
            SetStatus("Permission denied.");
        }
    }

    private void LoadFromDisk()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Waiting for storage permission...");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            if (!FileStorage.FileExists(fileName))
            {
                SetStatus("No saved note.");
                return;
            }

            CVRFile file = FileStorage.ReadFile(fileName);
            string text = (file != null && file.Length > 0)
                ? Encoding.UTF8.GetString(file.Bytes)
                : string.Empty;

            pendingText = text;
            if (inputField != null) inputField.SetTextWithoutNotify(text);
            if (displayLabel != null) displayLabel.text = text;
            SetStatus($"Loaded {text.Length} chars.");
        }
        catch (Exception ex)
        {
            SetStatus($"Load failed: {ex.Message}");
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }
}
```

也可以直接下载 [/assets/examples/05_Notepad.cs](/assets/examples/05_Notepad.cs)。

脚本可以使用 `TMP_InputField`，包括其 `text` 和 `SetTextWithoutNotify`。加载或清空笔记时，脚本通过 `SetTextWithoutNotify` 写入输入框，避免触发 On Value Changed 再次调用 `OnTextChanged`。与其他写入操作一样，这只对脚本所在世界中的输入框有效。

## 玩家看到的界面 [#what-the-player-sees]

`Start` 中的 `WorldPermissions.Request(...)` 会打开 Quick Menu，显示「World Requesting Permissions」提示，询问玩家是否要查看权限，提供 Review 和 Ignore 两个按钮。点击 Review 会打开 Configure World Permissions 页面，并根据申请的权限预设开关 File Storage 和 Read User Files，以及显示「File Storage Limit: 64 KB」的存储配额滑动条。玩家可修改其中任意一项，再点击 Apply。

每次加载世界时，游戏最多显示一次提示，且只有申请的权限与玩家此前为该世界保存的选择不同时才会显示。游戏会比较每个字段，包括存储配额。因此，如果玩家调整了滑动条，再次进入世界后脚本发出的同一请求仍会被视为不同的请求，游戏会再次显示提示。

## 权限申请流程 [#permission-flow]

1. 世界加载时，游戏读取玩家为该世界保存的权限选择，并以这些权限调用脚本中的 `OnWorldPermissionsChanged`。游戏按方法名识别该方法，因此无需添加特性。首次进入世界时，尚未授予任何权限。
2. `Start` 发出请求。请求包含 `FileStorageReadRawFiles`，因为当前游戏版本在缺少这项权限时，首次保存新文件会抛出异常（见[文件存储](../file-storage.md#differences-in-the-current-game-build)）。保存操作外层的 `try`/`catch` 会将这种情况显示在状态栏中。
3. 玩家点击 Apply 后，游戏保存其选择，并再次调用 `OnWorldPermissionsChanged`。脚本重新读取 `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` 并加载笔记。
4. 后续进入世界时，游戏以相同方式传入已保存的权限选择，因此无需再次提示即可加载笔记。`permissionsRequested` 只用于防止脚本在同一次会话中重复申请。

玩家之后可以通过游戏菜单重新打开该世界的权限页面。应用修改时，脚本会再次收到 `OnWorldPermissionsChanged` 事件。[世界权限](../world-permissions.md) 详细介绍了权限提示。

## 权限遭拒的情况 [#when-permission-is-denied]

File Storage 关闭时，除 `GetTotalCapacity()` 外，每次调用 `FileStorage` 都会抛出异常。异常消息的第一行为 `File Storage API is currently not permitted.`，第二行为 `You must request permissions from the user and the user must accept.`。因此，Save 和 Load 会先检查 `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`，所有处理方法也都将文件调用放在 `try`/`catch` 中（Clear 仅依赖异常捕获）。如果玩家拒绝授权或随后关闭权限，界面仍可操作，Save、Load 和 Clear 会在状态栏中说明失败原因。

其他可能遇到的问题包括存储配额（超出上限的写入会抛出 `The directory size limit was reach...` 异常）、1000 个文件的数量上限，以及文件名限制。文件名中的非法字符会被移除，长度会截断至约 100 个字符，以 `.wasmdata` 结尾的文件名会被拒绝。当前游戏版本中，对不存在的文件调用 `ReadFile` 会抛出异常，因此脚本先检查 `FileExists`。

## 笔记的保存位置 [#where-the-note-is-saved]

游戏将每个世界的数据保存在 `%LOCALAPPDATA%\ChilloutVR\WorldData\` 下以世界 ID 命名的文件夹中。脚本写入的文件加密存放在其中的 `LocalStorage` 文件夹内，玩家的权限选择则保存在与该文件夹同级的 `WasmPermissions.json` 中。权限页面上的 Open Storage Folder 按钮可以打开 `LocalStorage` 文件夹。

Build & Test 使用独立于已上传世界的 ID，因此测试会话有专属文件夹、已保存的笔记和权限选择，进入已上传的世界时会再次显示提示。权限页面（在提示中点击 Review）会在标题下方显示世界 ID，页面上的 Open Storage Folder 按钮可以打开该世界的 `LocalStorage` 文件夹。

测试时如需从头开始，可以删除 `WasmPermissions.json` 以再次显示提示，也可以删除整个文件夹，同时清除已保存的笔记。

## 适用范围 [#where-it-works]

`FileStorage`、`WorldPermissions` 和 `OnWorldPermissionsChanged` 用于世界。在道具中，这些调用可以编译，但没有效果。`WorldPermissions.CurrentPermissions.FileStorageApiAllowed` 始终为 `false`，因此此脚本会一直显示「Waiting for storage permission...」。在当前游戏版本的 avatar 中，甚至写入状态栏也会抛出异常，因此完全没有显示。佩戴者本地的 avatar 副本确实会收到世界的 `OnWorldPermissionsChanged` 事件，但其中的 `FileStorage` 调用仍无效果（见[世界权限](../world-permissions.md#props-and-avatars)）。文本处理和 `Encoding.UTF8` 在各种内容类型中均可用。

`FileStorage` 按玩家和世界分别存储数据。每位玩家的 `notepad.txt` 都保存在各自的电脑上，其他玩家无法读取。

## 测试 [#test-it]

1. 在 CCK 的构建界面使用 Build & Test。世界加载时会显示权限提示，点击 Review，确认已开启 File Storage 和 Read User Files，再点击 Apply。状态栏会显示「No saved note.」（脚本先写入「Permission granted.」，但加载操作会在同一帧将其替换）。
2. 输入一些文本并点击 Save。状态栏会显示保存的字节数。
3. 重新进入世界并点击 Load（也可以直接等待，因为脚本在启动时会加载笔记）。此前输入的文本会再次显示。
4. 按上文说明删除 `WasmPermissions.json`，重新进入世界，这次点击 Ignore。此时 Save、Load 和 Clear 都会报告权限缺失，而不会无提示地失败。

## 扩展示例 [#extending-it]

| 扩展功能 | 实现方法 |
| --- | --- |
| 多条笔记 | 添加一个 `public` 且带有 `[ExternallyVisible]` 特性的 `void SetFileName(string)`，通过 `TMP_Dropdown` 调用。 |
| 自动保存 | 在 `OnTextChanged` 中设置标志，记录尚未保存的改动，停止输入满一秒后由 `Update` 保存。 |
| 存储配额显示 | 每隔几秒读取 `FileStorage.GetTotalSize()` 和 `FileStorage.GetTotalCapacity()`，并显示 `"Used: 12.3 KB of 64.0 KB"`。 |
| 二进制格式 | 用 `WasmScripting.BufferWriter` 生成要保存的数据，将 `writer.Span` 传给 `FileStorage.WriteFile`，读回时使用 `new BufferReader(file.Bytes)`。[放置游戏](world/idle.md) 采用了这种做法。 |

输入框中的文本如何传给 `OnTextChanged`，见 [Unity 事件重新绑定](../unity-events-rewiring.md)。
