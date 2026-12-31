---
title: RPG Game (single-player)
description: A single-player world RPG with HP, XP, levels and gold, a level-up curve and FileStorage saves.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
---

This is a minimal RPG shell to build on. It has three action buttons (Attack, Heal, Rest), four stat labels (HP, Level, XP, Gold), automatic level-up when XP crosses a threshold, and saves backed by `FileStorage`. World storage is per world but the file contents are per local client, so each player has their own save. Enemy encounters, inventory and quests can go around the state it already tracks. It only works in a world, because it needs `FileStorage`; in a prop the save calls do nothing.

## Scene setup

Create a world Canvas with four TMP labels (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) and a `statusLabel` for action feedback.

Add three gameplay buttons (Attack, Heal and Rest) wired to `OnAttackClicked`, `OnHealClicked` and `OnRestClicked`, plus a Reset button wired to `OnResetClicked`. All four methods are `public` and `[ExternallyVisible]`.

Put the `RpgGame` component on a GameObject in the world, drag in all the labels and set `Save File Name` (default `rpg-save.bin`).

## Save format

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

The save is 25 bytes. It is written with a `BufferWriter`, passed as `w.Span` to `FileStorage.WriteFile` and read back with `new BufferReader(file.Bytes)`, so each save and each load is one `FileStorage` call.

## Level-up curve

```csharp
private void AddXp(int amount)
{
    xp += amount;
    while (xp >= xpForNext)
    {
        xp -= xpForNext;
        level++;
        maxHp += 10;
        hp = maxHp;
        xpForNext = 100 + (level - 1) * 50;
    }
}
```

Each level-up grants +10 max HP, refills HP and raises the next-level cost by 50. Change the numbers to suit your game. The `while` loop matters when a large XP bonus crosses several thresholds in one call, since every level gets applied.

## Tips and common mistakes

Here every button press triggers a save, because the cost is trivial (25 bytes once per click). In general, save on meaningful state changes only, and never read or write on `Update`: a save per frame writes to disk on every frame, which costs frame time and uses up your script's time allowance. The quota only counts file sizes, so rewriting the same small file never fills it. Don't call `FileStorage.GetTotalSize()` on every save to check the quota either. A write that would exceed it fails, and the `catch` reports it.

`StorageReady()` checks both `FileStorageApiAllowed` and `FileStorageReadRawFiles`, and the request goes out when either is missing, because the current game build cannot create the save file without both (see [File Storage](../../file-storage.md#differences-in-the-current-game-build)).

If the save is corrupt, missing or has a different version, start fresh. The user's progress is lost, but the game stays playable.

Keep state in primitives. `int` and `byte` pack densely with `BufferWriter`, so avoid serializable custom classes unless they really help authoring, and store HP as an integer rather than a `float` to avoid precision bugs and save bytes. Keep the save a snapshot instead of a format that grows without bound (for example "append every action"), and derive history from events or separate logs. Reflection-based serializers such as `Newtonsoft.Json` are out, because reflection is off unless you tick Enable Reflection on a `CCK Wasm Project Descriptor`; `BufferWriter` and `BufferReader` are the usual path.

For random rolls use `UnityEngine.Random.Range(...)` with the namespace written out, because `using System;` also brings in `System.Random`.

## Test it

1. Use Build & Test in the CCK's builder and accept the permission prompt with File Storage and Read User Files on.
2. Press Attack a few times until you level up, then Heal and Rest.
3. Rejoin the world. Your level, XP and gold come back from the save.
4. Press Reset to start over. To see the permission prompt again, delete the world's `WasmPermissions.json` as described in [05: File Storage Notepad](../05-file-storage-notepad.md#where-the-note-is-saved).

## Validator

Paste `RpgGame.cs` into the [validator](../../validator.mdx) with the **World** context. Under **Avatar** or **Prop** it flags `FileStorage` and `WorldPermissions` as world-only.

## Extending it

| Extension | How |
| --- | --- |
| Inventory | An `int[] itemIds` or a `byte[] itemCounts` array. Serialize the length followed by the bytes. |
| Enemies | A `TurnBasedGame`-style authority loop where the "owner" is the world and the "enemy" is NPC logic. |
| Quests | A `byte[] questFlags` array where specific bits flip on item pickup or location visit. |
| Multiplayer | [Networked RPG](networked-rpg.md) shows how to extend this into a shared-world multiplayer RPG. |

## Full source

You can also download it as [/assets/examples/world/RpgGame.cs](/assets/examples/world/RpgGame.cs).

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class RpgGame : WasmBehaviour
{
    public TextMeshProUGUI hpLabel;
    public TextMeshProUGUI levelLabel;
    public TextMeshProUGUI xpLabel;
    public TextMeshProUGUI goldLabel;
    public TextMeshProUGUI statusLabel;
    public string saveFileName = "rpg-save.bin";

    [WasmSerialized] private int  maxHp = 100;
    [WasmSerialized] private int  hp;
    [WasmSerialized] private int  level = 1;
    [WasmSerialized] private int  xp;
    [WasmSerialized] private int  gold;
    [WasmSerialized] private int  xpForNext = 100;
    [WasmSerialized] private bool loaded;
    [WasmSerialized] private bool permissionRequested;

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
            InitializeFresh();
            Refresh();
            return;
        }
        Load();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady() && !loaded)
        {
            Load();
            Refresh();
        }
    }

    // --- gameplay buttons ---

    [ExternallyVisible]
    public void OnAttackClicked()
    {
        int roll = UnityEngine.Random.Range(1, 11); // 1..10 damage
        int xpGain = UnityEngine.Random.Range(10, 26);
        int goldGain = UnityEngine.Random.Range(0, 8);
        AddXp(xpGain);
        gold += goldGain;
        SetStatus($"hit for {roll}. +{xpGain} xp, +{goldGain} gp");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnHealClicked()
    {
        int cost = 10;
        if (gold < cost) { SetStatus("not enough gold"); return; }
        gold -= cost;
        hp = Mathf.Min(maxHp, hp + 30);
        SetStatus($"healed (-{cost} gp)");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnRestClicked()
    {
        hp = maxHp;
        SetStatus("fully rested");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        InitializeFresh();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); }
        Refresh();
        SetStatus("reset");
    }

    // --- state math ---

    private void InitializeFresh()
    {
        maxHp = 100; hp = maxHp;
        level = 1; xp = 0; gold = 0; xpForNext = 100;
        loaded = true;
    }

    private void AddXp(int amount)
    {
        xp += amount;
        while (xp >= xpForNext)
        {
            xp -= xpForNext;
            level++;
            maxHp += 10;
            hp = maxHp;
            xpForNext = 100 + (level - 1) * 50;
        }
    }

    // --- persistence ---

    private void Save()
    {
        if (!StorageReady()) return;
        try
        {
            using var w = new BufferWriter(48);
            w.Write(SAVE_VERSION);
            w.Write(maxHp);
            w.Write(hp);
            w.Write(level);
            w.Write(xp);
            w.Write(gold);
            w.Write(xpForNext);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName)) { InitializeFresh(); return; }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 25) { InitializeFresh(); return; }
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) { InitializeFresh(); return; }
            r.Read(out int mHp);
            r.Read(out int curHp);
            r.Read(out int lvl);
            r.Read(out int x);
            r.Read(out int g);
            r.Read(out int xNext);
            maxHp = mHp; hp = curHp; level = lvl; xp = x; gold = g; xpForNext = xNext;
            loaded = true;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); InitializeFresh(); }
    }

    // --- UI ---

    private void Refresh()
    {
        if (hpLabel != null)    hpLabel.text    = $"HP {hp} / {maxHp}";
        if (levelLabel != null) levelLabel.text = $"Lvl {level}";
        if (xpLabel != null)    xpLabel.text    = $"XP {xp} / {xpForNext}";
        if (goldLabel != null)  goldLabel.text  = $"GP {gold}";
    }

    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Related

[File Storage](../../file-storage.md) documents the save API and [Buffer Reader and Writer](../../api/buffer-reader-writer.md) covers binary packing. [Idle](idle.md) uses a similar save and load pattern built around time.
