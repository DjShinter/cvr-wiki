---
title: Idle Game
description: An idle game for worlds that keeps earning while the player is away and saves its state with FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
---

In this idle game, resources accumulate at `perSecond` per second, even while the player isn't in the world. When they come back, offline progress is calculated from a saved Unix-ms timestamp. The state is packed into a compact binary save with `BufferWriter` and `BufferReader` and stored with `FileStorage`, so the script needs the `FileStorageApiAllowed` world permission, and in the current game build `FileStorageReadRawFiles` as well. It only works in a world, because `FileStorage` and `WorldPermissions` are world-only; in a prop the calls do nothing.

## Scene setup

1. Build a world-space Canvas with two `TextMeshProUGUI` labels, one for the resources and one for status messages.
2. Add three buttons, Save, Load and Reset, and wire their On Click () to `OnSaveClicked`, `OnLoadClicked` and `OnResetClicked`.
3. Add an `Idle` component to a GameObject in the world, drag the labels into `Resource Label` and `Status Label`, set `Per Second` to the rate you want and keep `Save File Name` stable (default `idle-save.bin`), since changing it later starts a new save.

## Save format

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

That is 17 bytes per save. The packing happens in your script, so the only file operations are one `FileStorage.WriteFile(saveFileName, w.Span)` on save and one `FileStorage.ReadFile` on load.

## Offline progress

The trick is to save `(resources, lastTickUnixMs)` together, instead of saving the current resources on their own with no record of when. On load the script does this:

1. Read the saved `(resources, lastTickUnixMs)`.
2. Compute `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Add it with `resources += offlineSeconds * perSecond`.
4. Set `lastTickUnixMs = now`.

After that the live `Update` loop only has to handle progress while the player is online, accumulating in real time from the last tick.

## Tips and common mistakes

For wall-clock time use `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`, which gives real UTC time inside scripts. `Time.time` is the wrong clock here: it counts from when the game started and knows nothing about the time the player was away.

Save on discrete events such as a button press or an upgrade, never every frame. `FileStorage.WriteFile` rewrites the whole file and counts against the quota. Scripts never receive `OnApplicationQuit`, so a save button or a save every few minutes is the safe choice.

Put a version byte at the start of the save. That single byte lets you migrate old saves silently when you change the schema instead of losing them. Skip JSON: reflection-based serializers need reflection, which is off unless you tick Enable Reflection on a `CCK Wasm Project Descriptor`, and a 17-byte binary blob is far cheaper than parsing text. Keep resources in a `double` or an integer type, because a `float` loses precision once the value passes about 16 million.

Gate every file access on `StorageReady()`, which checks both `FileStorageApiAllowed` and `FileStorageReadRawFiles`, so a fresh world or a user who said no still gets a working game. Handle a missing file too. A first-run player has no save, so check `FileExists` and start cleanly, because in the current game build `ReadFile` on a missing file throws instead of returning an empty `CVRFile`. The request goes out when either flag is missing, since the current game build cannot create the save file without both (see [File Storage](../../file-storage.md#differences-in-the-current-game-build)).

## Test it

1. Use Build & Test in the CCK's builder. Accept the permission prompt with File Storage and Read User Files on, and watch the resources count up.
2. Press Save, leave the world, wait a minute and come back. The resources include the time you were away.
3. Press Reset to delete the save. To see the permission prompt again, delete the world's `WasmPermissions.json` as described in [05: File Storage Notepad](../05-file-storage-notepad.md#where-the-note-is-saved).

## Validator

Paste `Idle.cs` into the [validator](../../validator.mdx) with the **World** context. Under **Avatar** or **Prop** it flags `FileStorage` and `WorldPermissions` as world-only.

## Extending it

| Extension | How |
| --- | --- |
| Multiple resource types | Pack one byte of type count followed by `(tag, value)` pairs, one per type. |
| Manual clicks contribute | Combine with [Clicker](clicker.md). `OnClicked` adds a lump sum while `Update` keeps the passive drip going. |
| Upgrades that multiply `perSecond` | Store them as an `int[]` of purchased levels and recompute the rate on load. |
| Leaderboard | Broadcast `resources` occasionally with `Networking.SendMessage` and label each entry with the sender's `GetUsername()`. |

## Full source

You can also download it as [/assets/examples/world/Idle.cs](/assets/examples/world/Idle.cs).

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Idle : WasmBehaviour
{
    public TextMeshProUGUI resourceLabel;
    public TextMeshProUGUI statusLabel;
    public float perSecond = 1.0f;
    public string saveFileName = "idle-save.bin";

    [WasmSerialized] private double resources;
    [WasmSerialized] private long  lastTickUnixMs;
    [WasmSerialized] private bool  permissionRequested;

    private const byte SAVE_VERSION = 1;

    // The current game build needs both flags before it can create the save file.
    static bool StorageReady() => WorldPermissions.CurrentPermissions.FileStorageApiAllowed
        && WorldPermissions.CurrentPermissions.FileStorageReadRawFiles;

    void Start()
    {
        if (!StorageReady())
        {
            if (!permissionRequested)
            {
                WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, FileStorageReadRawFiles = true });
                permissionRequested = true;
            }
            SetStatus("waiting for storage permission...");
            return;
        }

        Load();
        ApplyOfflineProgress();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady())
        {
            Load();
            ApplyOfflineProgress();
            Refresh();
        }
    }

    void Update()
    {
        if (!StorageReady()) return;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double delta = (now - lastTickUnixMs) / 1000.0;
        if (delta <= 0.0) return;
        lastTickUnixMs = now;
        resources += delta * perSecond;
        Refresh();
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        Save();
        SetStatus("saved");
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        Load();
        ApplyOfflineProgress();
        Refresh();
        SetStatus("loaded");
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        resources = 0.0;
        lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); return; }
        Refresh();
        SetStatus("reset");
    }

    private void ApplyOfflineProgress()
    {
        if (lastTickUnixMs <= 0L) { lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); return; }
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double offlineSeconds = (now - lastTickUnixMs) / 1000.0;
        if (offlineSeconds < 0.0) offlineSeconds = 0.0;
        resources += offlineSeconds * perSecond;
        lastTickUnixMs = now;
    }

    private void Save()
    {
        try
        {
            using var w = new BufferWriter(32);
            w.Write(SAVE_VERSION);
            w.Write(resources);
            w.Write(lastTickUnixMs);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName))
            {
                resources = 0.0;
                lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                return;
            }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 17) return;
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) return;
            r.Read(out double loadedResources);
            r.Read(out long loadedTick);
            resources = loadedResources;
            lastTickUnixMs = loadedTick;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); }
    }

    private void Refresh()
    {
        if (resourceLabel != null) resourceLabel.text = $"{resources:N0}";
    }
    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Related

[File Storage](../../file-storage.md) covers the save API, [World Permissions](../../world-permissions.md) the prompt flow, and [Buffer Reader and Writer](../../api/buffer-reader-writer.md) binary packing.
