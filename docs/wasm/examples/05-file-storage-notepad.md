---
title: "05: File-Storage Notepad"
description: A world notepad that saves text to disk with FileStorage, asks for world permissions and takes input through UI events.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
---

This world-only notepad keeps text on disk between sessions. A `TMP_InputField` sends `onValueChanged(string)` into `OnTextChanged(string)` through persistent-call rewiring, and Save, Load and Clear buttons round-trip the text to a `FileStorage` file and write loaded text back into the input field. On first run the script requests `FileStorageApiAllowed` with a 64 KB quota, and it keeps working (with a status message) if the user says no.

## Scene setup (World context)

1. A world-space `Canvas`.
2. A `TMP_InputField` child for text entry. Multi-line is optional.
3. A `TextMeshProUGUI` child that echoes the loaded text (optional).
4. A `TextMeshProUGUI` child for status messages.
5. Three `Button` children: `SaveBtn`, `LoadBtn`, `ClearBtn`.
6. A GameObject with the `Notepad` script. Set `Input Field` to the `TMP_InputField`, `Display Label` to the echo TMP (or leave it empty) and `Status Label` to the status TMP. `File Name` defaults to `"notepad.txt"`.
7. `TMP_InputField` wiring: in its `On Value Changed (String)` list, add a call that targets `Notepad` and pick the dynamic `OnTextChanged` entry, so the current text is passed on every keystroke.
8. Button wiring: each `Button.OnClick ()` calls `OnSaveClicked`, `OnLoadClicked` or `OnClearClicked`.
9. `CCKWasmProjectDescriptor` on the world root.

## Code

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

Source file: `examples/05_Notepad.cs`.

`TMP_InputField` is part of the bound TMPro surface, including `text` and `SetTextWithoutNotify`. The script uses `SetTextWithoutNotify` when it loads or clears so that writing the field does not fire `onValueChanged` back into `OnTextChanged`. Both writes need the field inside your own content (scope `Self`).

## Permission flow

1. On first run, `Start` calls `WorldPermissions.Request(...)`. The permissions page opens and the user approves, adjusts the quota or denies. The request includes `FileStorageReadRawFiles` because in the current game build the first save of a new file throws without it (see [File Storage](../file-storage.md#differences-in-the-current-game-build)); the `try`/`catch` around the save reports that case in the status line.
2. The host fires the `OnWorldPermissionsChanged` game event. The method is found by name, so it needs no attribute. The script re-reads `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` and updates its status line.
3. In later sessions the saved permissions are loaded from `WasmPermissions.json` before the script runs, so `FileStorageApiAllowed` is already true. `permissionsRequested` only stops a second prompt within one session.

The user can change permissions at any time from the CVR UI, and the script receives `OnWorldPermissionsChanged` again when they do. [World Permissions](../world-permissions.md) shows what the user sees during the prompt.

## File layout on disk

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Each data file starts with `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, followed by the XOR-encrypted contents. Writes go to a `.part.wasmdata` file first, which replaces the old file once the write completes. [File Storage](../file-storage.md) has the full API and format.

## Permission model

`FileStorage.*`, `WorldPermissions.Request` and `WorldSettings.*` are only bound on the world linker. In a prop or avatar module the host fills those imports with empty stubs, so the calls do nothing and return default values. On a world, every `FileStorage` call also checks `FileStorageApiAllowed` and the quota. Text handling and `Encoding.UTF8.GetBytes` / `GetString` are plain guest C# with no binding involved.

## When permission is denied

Every handler re-checks `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` before touching the file API and wraps the call in `try`/`catch`. If the user denies or later revokes permission, the UI keeps working and save, load and clear report what went wrong in the status line.

## Extending it

| Extension | How |
| --- | --- |
| Multiple notes | Add a `public`, `[ExternallyVisible]` `void SetFileName(string)` and drive it from a `TMP_Dropdown`. |
| Auto-save | Set a dirty flag in `OnTextChanged` and save from `Update` after one second without typing. |
| Quota display | Read `FileStorage.GetTotalSize()` and `FileStorage.GetTotalCapacity()` every few seconds and show `"Used: 12.3 KB of 64.0 KB"`. |
| Binary formats | Build the save with `WasmScripting.BufferWriter` and pass `writer.Span` to `FileStorage.WriteFile`, then read it back with `new BufferReader(file.Bytes)`. The [Idle game](world/idle.md) does this. |

For how the string from the input field reaches `OnTextChanged`, see [Unity Events Rewiring](../unity-events-rewiring.md).
