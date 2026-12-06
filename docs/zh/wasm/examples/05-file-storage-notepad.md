---
title: "05：文件存储记事本"
description: 用于世界的记事本，通过 UI 事件接收文本，申请世界权限后用 FileStorage 将文本保存到磁盘。
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

这个记事本仅限在世界中使用，可将文本写入磁盘，供后续会话读取。重新绑定持久化调用后，`TMP_InputField` 会通过 `onValueChanged(string)` 将当前文本传给 `OnTextChanged(string)`。Save、Load 和 Clear 按钮通过 `FileStorage` 保存、读取或清除已保存的笔记，读出的文本会写回输入框。首次运行时，脚本会申请 `FileStorageApiAllowed` 权限和 64 KB 的存储配额。如果玩家拒绝授权，界面仍可操作，同时会显示状态消息。

## 场景配置（世界上下文） [#scene-setup-world-context]

1. 创建一个采用世界空间渲染的 `Canvas`。
2. 添加一个 `TMP_InputField` 子对象作为输入框，可按需启用多行输入。
3. 添加一个 `TextMeshProUGUI` 子对象以单独显示读出的文本，此项可选。
4. 添加一个 `TextMeshProUGUI` 子对象作为状态栏。
5. 添加三个 `Button` 子对象，将它们依次命名为 `SaveBtn`、`LoadBtn` 和 `ClearBtn`。
6. 创建一个 GameObject 并挂上 `Notepad` 脚本。将 `Input Field` 指向 `TMP_InputField`，将 `Display Label` 指向显示读出文本的 TMP 对象（也可留空），再将 `Status Label` 指向作为状态栏的 TMP 对象。`File Name` 的默认值为 `"notepad.txt"`。
7. 在 `TMP_InputField` 的 `On Value Changed (String)` 列表中添加一项调用，目标设为 `Notepad`，并选择动态调用选项下的 `OnTextChanged`，这样每次按键都会传入当前文本。
8. 在三个按钮的 `Button.OnClick ()` 中分别指定要调用的 `OnSaveClicked`、`OnLoadClicked` 和 `OnClearClicked`。
9. 为世界根对象添加 `CCKWasmProjectDescriptor`。

## 代码 [#code]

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

脚本源文件为 `examples/05_Notepad.cs`。

TMPro 的绑定范围包括 `TMP_InputField` 的 `text` 和 `SetTextWithoutNotify`。读取或清空笔记时，脚本调用 `SetTextWithoutNotify` 写入输入框，以免触发 `onValueChanged`，再次调用 `OnTextChanged`。这两种写入都要求输入框位于脚本所在的内容中（作用域为 `Self`）。

## 权限申请流程 [#permission-flow]

1. 第一次运行脚本时，`Start` 调用 `WorldPermissions.Request(...)`，打开权限页面。玩家可在该页面同意授权、调整存储配额或拒绝授权。请求中包含 `FileStorageReadRawFiles`，因为当前游戏版本在缺少这项权限时，首次保存新文件会抛出异常，详见[文件存储](../file-storage.md#differences-in-the-current-game-build)。保存时通过 `try`/`catch` 捕获这一异常，并在状态栏中报告。
2. 宿主触发 `OnWorldPermissionsChanged` 游戏事件。构建时按方法名识别它，无需添加特性。脚本收到事件后重新读取 `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`，并据此更新状态栏。
3. 后续会话中，游戏在脚本运行前从 `WasmPermissions.json` 加载已保存的权限。若此前已授权，`FileStorageApiAllowed` 从一开始就是 true。`permissionsRequested` 只防止在同一次会话中重复弹出请求。

玩家可随时在 CVR 界面中修改权限，每次修改后，脚本都会再次收到 `OnWorldPermissionsChanged`。权限提示的界面见[世界权限](../world-permissions.md)。

## 文件的磁盘布局 [#file-layout-on-disk]

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

每个数据文件都以 `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]` 开头，随后是经过 XOR 混淆的内容。系统先写入 `.part.wasmdata` 临时文件，写完后才用它替换旧文件。完整的 API 和文件格式见[文件存储](../file-storage.md)。

## 权限模型 [#permission-model]

`FileStorage.*`、`WorldPermissions.Request` 和 `WorldSettings.*` 仅在世界链接器中绑定。道具或 avatar 的模块由宿主用空存根提供这些导入项，因此调用时不会执行对应操作，只会返回默认值。在世界中，每次调用 `FileStorage` 还会检查 `FileStorageApiAllowed` 和存储配额。文本处理以及 `Encoding.UTF8.GetBytes` 和 `GetString` 都由模块内的 C# 代码直接完成，无需绑定。

## 权限拒绝与撤销 [#when-permission-is-denied]

各处理方法在访问文件 API 前都会重新检查 `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`，并通过 `try`/`catch` 处理调用中的异常。即使玩家拒绝授权或随后撤销权限，界面仍可操作，保存、读取和清空失败时会在状态栏说明原因。

## 扩展示例 [#extending-it]

| 扩展功能 | 实现方法 |
| --- | --- |
| 多条笔记 | 添加 `public` 且带有 `[ExternallyVisible]` 特性的 `void SetFileName(string)`，再通过 `TMP_Dropdown` 调用该方法切换笔记。 |
| 自动保存 | 在 `OnTextChanged` 中标记文本有尚未保存的改动，停止输入满一秒后，由 `Update` 保存。 |
| 存储配额显示 | 每隔几秒读取 `FileStorage.GetTotalSize()` 和 `FileStorage.GetTotalCapacity()`，并显示类似 `"Used: 12.3 KB of 64.0 KB"` 的用量信息。 |
| 二进制格式 | 用 `WasmScripting.BufferWriter` 生成要保存的数据，将 `writer.Span` 传给 `FileStorage.WriteFile`，读回时使用 `new BufferReader(file.Bytes)`。[放置游戏](world/idle.md)采用的就是这种做法。 |

输入框中的字符串传给 `OnTextChanged` 的过程见 [Unity 事件重新绑定](../unity-events-rewiring.md)。
