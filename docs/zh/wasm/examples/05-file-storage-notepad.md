---
title: "05：文件存储记事本"
description: 用于世界的记事本，通过 FileStorage 把文本保存到磁盘，申请世界权限，并通过 UI 事件接收输入。
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

这个记事本只能在世界中使用，会把文本保存在磁盘上，下次进入时还能读取。持久化调用经过重新绑定后，`TMP_InputField` 的 `onValueChanged(string)` 会把文本传给 `OnTextChanged(string)`。Save、Load 和 Clear 按钮负责通过 `FileStorage` 保存、读取或清空文件，并把读出的文本写回输入框。首次运行时，脚本会请求 `FileStorageApiAllowed` 权限和 64 KB 的存储配额。即使你拒绝授权，界面仍可使用，并会显示状态消息。

## 场景设置（世界上下文）

1. 创建一个世界空间的 `Canvas`。
2. 添加一个 `TMP_InputField` 子对象供你输入文本。你可以按需启用多行输入。
3. 如果需要单独显示读出的文本，就添加一个 `TextMeshProUGUI` 子对象。
4. 添加一个 `TextMeshProUGUI` 子对象来显示状态消息。
5. 添加三个 `Button` 子对象，分别命名为 `SaveBtn`、`LoadBtn` 和 `ClearBtn`。
6. 创建一个挂有 `Notepad` 脚本的 GameObject。将 `Input Field` 设为 `TMP_InputField`，将 `Display Label` 设为显示已读取文本的 TMP 对象（也可以留空），将 `Status Label` 设为显示状态的 TMP 对象。`File Name` 默认为 `"notepad.txt"`。
7. 绑定 `TMP_InputField`。在它的 `On Value Changed (String)` 列表中添加一项调用，目标设为 `Notepad`，并选择动态的 `OnTextChanged` 条目。这样每次按键都会传入当前文本。
8. 绑定按钮。让三个按钮的 `Button.OnClick ()` 分别调用 `OnSaveClicked`、`OnLoadClicked` 和 `OnClearClicked`。
9. 在世界根对象上添加 `CCKWasmProjectDescriptor`。

## 代码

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

源文件为 `examples/05_Notepad.cs`。

`TMP_InputField` 在 TMPro 的绑定范围内，`text` 和 `SetTextWithoutNotify` 也已绑定。脚本在加载或清空时会调用 `SetTextWithoutNotify`，这样写入输入框就不会触发 `onValueChanged` 并再次调用 `OnTextChanged`。这两种写入都要求输入框位于你自己的内容中（作用域为 `Self`）。

## 权限申请流程

1. 首次运行时，`Start` 会调用 `WorldPermissions.Request(...)`。权限页面会打开，你可以授权、调整存储配额或拒绝。请求中包含 `FileStorageReadRawFiles`，因为在当前游戏构建版本中，缺少这项权限时首次保存新文件会抛出异常。详见[文件存储](../file-storage.md#differences-in-the-current-game-build)。保存操作外的 `try`/`catch` 会在状态栏提示这一情况。
2. 宿主触发 `OnWorldPermissionsChanged` 游戏事件。这个方法按名称检测，无需添加特性。脚本重新读取 `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` 并更新状态栏。
3. 下次进入时，脚本会在启动前从 `WasmPermissions.json` 读取已保存的权限。如果你已授权，`FileStorageApiAllowed` 一开始就是 true。`permissionsRequested` 只负责防止同一次会话中重复弹出权限请求。

你随时可以在 CVR 界面中修改权限，修改后脚本会再次收到 `OnWorldPermissionsChanged`。[世界权限](../world-permissions.md)展示了你会看到的权限提示。

## 磁盘上的文件布局

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

每个数据文件都以 `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]` 开头，后面是经过 XOR 加密的内容。写入时先生成 `.part.wasmdata` 文件，写完后再用它替换旧文件。完整的 API 和格式见[文件存储](../file-storage.md)。

## 权限模型

`FileStorage.*`、`WorldPermissions.Request` 和 `WorldSettings.*` 只在世界链接器中绑定。对于道具或角色的模块，宿主会用空存根填充这些导入项，调用时只会返回默认值，不会执行实际操作。在世界中，每次调用 `FileStorage` 也会检查 `FileStorageApiAllowed` 和存储配额。文本处理以及 `Encoding.UTF8.GetBytes` 和 `GetString` 都在 WASM 模块内用普通 C# 执行，无需绑定。

## 权限被拒绝时

每个处理方法都会在调用文件 API 前重新检查 `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`，并用 `try`/`catch` 捕获调用中的异常。如果你拒绝授权或之后撤销权限，界面仍可使用，保存、读取和清空操作会在状态栏说明失败原因。

## 扩展示例

| 功能 | 实现方法 |
| --- | --- |
| 多条笔记 | 添加 `public`、带有 `[ExternallyVisible]` 特性的 `void SetFileName(string)`，通过 `TMP_Dropdown` 调用它来切换笔记。 |
| 自动保存 | 在 `OnTextChanged` 中设置未保存标志，停止输入一秒后，在 `Update` 中执行保存。 |
| 显示存储配额 | 每隔几秒读取 `FileStorage.GetTotalSize()` 和 `FileStorage.GetTotalCapacity()`，显示类似 `"Used: 12.3 KB of 64.0 KB"` 的提示。 |
| 二进制格式 | 用 `WasmScripting.BufferWriter` 组织要保存的数据，再把 `writer.Span` 传给 `FileStorage.WriteFile`。读取时使用 `new BufferReader(file.Bytes)`。[放置游戏](world/idle.md)用的就是这种方法。 |

输入框中的字符串如何传到 `OnTextChanged`，见[Unity 事件重新绑定](../unity-events-rewiring.md)。
