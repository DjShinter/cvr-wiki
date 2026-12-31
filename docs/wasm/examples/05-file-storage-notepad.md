---
title: "05: File-Storage Notepad"
description: A world notepad that saves text to disk with FileStorage, asks for world permissions and takes input through UI events.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
---

This world notepad keeps text on the player's computer between visits. The player types into a `TMP_InputField`, and Save, Load and Clear buttons write the text to a `FileStorage` file, read it back and delete it. On first load the script asks the player for file storage permission with a 64 KB quota, and it keeps working, with a status message, if the player says no. File storage only exists in worlds.

## Scene setup

1. Create a world-space `Canvas` in your world.
2. Add a `TMP_InputField` child for typing. Multi-line is optional.
3. Add a `TextMeshProUGUI` child for status messages, and optionally a second one that echoes the loaded text.
4. Add three `Button` children: `SaveBtn`, `LoadBtn` and `ClearBtn`.
5. Create a GameObject with the `Notepad` component. Set `Input Field` to the input field, `Status Label` to the status label and `Display Label` to the echo label (or leave it empty). `File Name` defaults to `notepad.txt`.
6. In the input field's On Value Changed (String) list, add an entry that targets `Notepad` and pick `OnTextChanged` from the dynamic section at the top, so the current text is passed on every keystroke.
7. In each button's On Click () list, pick `OnSaveClicked`, `OnLoadClicked` or `OnClearClicked`.

## Code

This script is for a world.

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

You can also download it as [/assets/examples/05_Notepad.cs](/assets/examples/05_Notepad.cs).

`TMP_InputField` is available to scripts, including `text` and `SetTextWithoutNotify`. The script uses `SetTextWithoutNotify` when it loads or clears, so writing the field does not fire On Value Changed back into `OnTextChanged`. Like any write, it only works on an input field that is part of your world.

## What the player sees

`WorldPermissions.Request(...)` in `Start` opens the Quick Menu with a "World Requesting Permissions" prompt that asks whether the player wants to review the permissions, with Review and Ignore buttons. Review opens the Configure World Permissions page with the requested toggles preset: File Storage, Read User Files and a storage limit slider showing "File Storage Limit: 64 KB". The player can change any of them and presses Apply.

The game shows the prompt at most once per world load, and only when what you ask for differs from what the player saved for this world before. Every field counts, including the storage limit, so if the player moved the slider to another value, your next request after a rejoin counts as different and prompts again.

## Permission flow

1. When the world loads, the game reads the choices the player saved for this world and your `OnWorldPermissionsChanged` runs with them. The method is found by name, so it needs no attribute. On a first visit nothing is allowed yet.
2. `Start` sends the request. The request includes `FileStorageReadRawFiles` because in the current game build the first save of a new file throws without it (see [File Storage](../file-storage.md#differences-in-the-current-game-build)); the `try`/`catch` around the save shows that case in the status line.
3. When the player presses Apply, the game saves their choices and `OnWorldPermissionsChanged` runs again. The script re-reads `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` and loads the note.
4. On later visits the saved choices arrive the same way, so the note loads without a prompt. `permissionsRequested` only keeps the script from asking twice in one session.

The player can reopen the permissions page for the world later from the game's menu, and the script receives `OnWorldPermissionsChanged` again when they apply a change. [World Permissions](../world-permissions.md) covers the prompt in detail.

## When permission is denied

Every `FileStorage` call except `GetTotalCapacity()` throws while File Storage is off. The message is `File Storage API is currently not permitted.` followed on a second line by `You must request permissions from the user and the user must accept.` That is why Save and Load check `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` first, and every handler wraps the file calls in `try`/`catch` (Clear relies on the catch alone). If the player denies or later turns the permission off, the UI keeps working and Save, Load and Clear report what went wrong in the status line.

Other errors you can hit are the quota (a write that would go over the limit throws `The directory size limit was reach...`), the 1000-file limit, and names: characters that are not allowed in file names are removed, names are cut to about 100 characters, and a name ending in `.wasmdata` is refused. In the current game build `ReadFile` throws for a file that doesn't exist, so the script checks `FileExists` first.

## Where the note is saved

The game keeps each world's data under `%LOCALAPPDATA%\ChilloutVR\WorldData\`, in a folder named after the world's ID. Files your script writes go into its `LocalStorage` folder, stored encrypted, and the player's permission choices into `WasmPermissions.json` next to it. The Open Storage Folder button on the permissions page opens the `LocalStorage` folder.

Build & Test gives the world its own ID, separate from the uploaded world's, so a Build & Test session has its own folder, its own saved note and its own saved choices, and the uploaded world shows the prompt again. The permissions page (press Review on the prompt) shows the world's ID under its title, and its Open Storage Folder button opens that world's `LocalStorage` folder.

To start over while testing, delete `WasmPermissions.json` to get the prompt again, or the whole folder to also remove the saved note.

## Where it works

`FileStorage`, `WorldPermissions` and `OnWorldPermissionsChanged` are for worlds. In a prop the calls compile but do nothing: `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` stays `false`, so this script just shows "Waiting for storage permission..." forever. On an avatar even the status label write throws in the current game build, so nothing shows at all. The wearer's own copy of an avatar does receive the world's `OnWorldPermissionsChanged`, but its `FileStorage` calls still do nothing ([World Permissions](../world-permissions.md#props-and-avatars)). The text handling and `Encoding.UTF8` work everywhere.

`FileStorage` is per player and per world: every player has their own `notepad.txt` on their own computer, and nobody else can read it.

## Test it

1. Use Build & Test in the CCK's builder. The permission prompt appears when the world loads; press Review, check that File Storage and Read User Files are on, and press Apply. The status line shows "No saved note." (the script sets "Permission granted." first, but loading replaces it in the same frame).
2. Type something and press Save. The status line shows how many bytes were saved.
3. Rejoin the world and press Load (or just wait, since the script loads on start). Your text comes back.
4. Delete `WasmPermissions.json` as described above, rejoin, and press Ignore this time. Save, Load and Clear now report that the permission is missing instead of failing silently.

## Extending it

| Extension | How |
| --- | --- |
| Multiple notes | Add a `public`, `[ExternallyVisible]` `void SetFileName(string)` and drive it from a `TMP_Dropdown`. |
| Auto-save | Set a dirty flag in `OnTextChanged` and save from `Update` after one second without typing. |
| Quota display | Read `FileStorage.GetTotalSize()` and `FileStorage.GetTotalCapacity()` every few seconds and show `"Used: 12.3 KB of 64.0 KB"`. |
| Binary formats | Build the save with `WasmScripting.BufferWriter` and pass `writer.Span` to `FileStorage.WriteFile`, then read it back with `new BufferReader(file.Bytes)`. The [Idle game](world/idle.md) does this. |

For how the text from the input field reaches `OnTextChanged`, see [Unity Events Rewiring](../unity-events-rewiring.md).
