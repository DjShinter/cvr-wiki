---
title: Idle Game
description: Idle / incremental game with offline progress and FileStorage persistence. World context.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
---

TL;DR: Resources accumulate at `perSecond` per second, even while the player isn't in the world. When they return, offline progress is calculated from a persisted Unix-ms timestamp. Uses `BufferWriter` and `BufferReader` to pack state into a compact binary save and `FileStorage` to persist it. Requires the `FileStorageApiAllowed` world permission.

**Context**: World. `FileStorage` and `WorldPermissions` are only bound for worlds.

## Scene setup

You need a world Canvas with `resourceLabel` (TMP) and `statusLabel` (TMP), and three buttons (Save, Load and Reset) wired to the `[ExternallyVisible]` methods `OnSaveClicked`, `OnLoadClicked` and `OnResetClicked`.

Add an `Idle` component on the world root with the TMP fields wired, `perSecond` set to your desired rate, and `saveFileName` set to a stable path (default `idle-save.bin`).

## Save format

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

17 bytes per save. The packing is plain guest code; the only host calls are one `FileStorage.WriteFile(saveFileName, w.Span)` on save and one `FileStorage.ReadFile` on load.

## Offline progress

The key trick: instead of saving "current resources" and decoupling time, save `(resources, lastTickUnixMs)` together. On load:

1. Read persisted `(resources, lastTickUnixMs)`.
2. Compute `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. `resources += offlineSeconds * perSecond`.
4. Set `lastTickUnixMs = now`.

Now the live `Update` loop only needs to handle *online* progress: accumulate in real time from the last tick.

## Dos

**Use `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`** for wall-clock time. The module reads the clock through WASI, so UTC time is correct inside the sandbox.

**Save on discrete events** (button press, upgrade, quit). Don't save every frame.

**Version your save format.** A single byte lets you migrate silently without losing saves when you change the schema.

**Gate every access** on `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`. Fresh worlds or denial-by-user should degrade gracefully.

**Handle a missing file.** A first-run player has no save; check `FileExists` and initialize cleanly. `ReadFile` on a missing file returns an empty `CVRFile`, which the length check also catches.

## Don'ts

**Don't use `Time.time` for wall-clock.** It resets across scene loads and doesn't tick while the player is away. Wall-clock belongs to the OS clock.

**Don't write the entire state every frame.** `FileStorage.WriteFile` is a full-rewrite host call with a quota.

**Don't use JSON.** Reflection-based serializers need reflection, which the module disables by default, and a 17-byte binary blob is far cheaper than parsing text.

**Don't keep resources in a `float`.** Use `double` or an integer type; `float` loses precision once the value passes about 16 million.

## Validator

Paste `Idle.cs` into the [validator](../../validator.mdx) with the **World** context. Under **Avatar** or **Prop** it flags `FileStorage` and `WorldPermissions` as world-only.

## Extensions

| Extension | How |
| --- | --- |
| Multiple resource types | Pack one byte of type count + per-type `(tag, value)` pairs. |
| Manual clicks contribute | Combine with [Clicker](clicker.md): `OnClicked` adds a lump sum; `Update` continues the passive drip. |
| Upgrades that multiply `perSecond` | Store as an `int[]` of purchased levels and recompute rate on load. |
| Leaderboard | Broadcast `resources` occasionally with `Networking.SendMessage` and label each entry with the sender's `GetUsername()`. |

## Full source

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

    void Start()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            if (!permissionRequested)
            {
                WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true });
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
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            Load();
            ApplyOfflineProgress();
            Refresh();
        }
    }

    void Update()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed) return;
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

[File Storage](../../file-storage.md) covers the save API and [World Permissions](../../world-permissions.md) the prompt flow. See [Buffer Reader and Writer](../../api/buffer-reader-writer.md) for binary packing.
