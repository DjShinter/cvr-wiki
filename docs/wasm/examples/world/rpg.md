---
title: RPG Game (single-player)
description: Single-player RPG with HP / XP / level / gold, level-up curve, and FileStorage persistence. World context.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
---

TL;DR: A minimal RPG shell: three action buttons (Attack / Heal / Rest), four stat labels (HP / Level / XP / Gold), automatic level-up on XP threshold, and `FileStorage`-backed saves. Each player has their own save because world storage is per-world but the file contents are per-local-client. Designed to be a starting scaffold; drop in enemy encounters, inventory, and quests around the state already tracked.

**Context**: World. `FileStorage` is the main reason.

## Scene setup

Create a world Canvas with four TMP labels (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) and a `statusLabel` for action feedback.

Add three gameplay buttons: Attack, Heal and Rest, wired to `OnAttackClicked`, `OnHealClicked` and `OnRestClicked`, plus a Reset button wired to `OnResetClicked`. All four are `public` and `[ExternallyVisible]`.

Put the `RpgGame` component on the world root with all labels wired and `saveFileName` set (default `rpg-save.bin`).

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

25 bytes, written with a `BufferWriter` and passed as `w.Span` to `FileStorage.WriteFile`, read back with `new BufferReader(file.Bytes)`. Each save and load is one `FileStorage` host call.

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

Each level-up grants +10 max HP, refills HP, and bumps the next-level cost by 50. Tune to taste.

## Dos

**Save on meaningful state changes only.** Here, every button press triggers a save because the cost is trivial (25 bytes once per click).

**Handle level-ups in a `while` loop** to absorb large XP bonuses that would cross multiple thresholds in one call.

**Initialize fresh on corrupt/missing/version-mismatched save.** The user's progress is lost but the game stays playable.

**Keep state in primitives.** `int` and `byte` pack densely with `BufferWriter`; avoid serializable custom classes unless they give a real authoring benefit.

**Use `UnityEngine.Random.Range(...)`** for random rolls. Write the namespace out, because `using System;` also brings in `System.Random`.

## Don'ts

**Don't store HP as a `float`.** Integer math avoids precision bugs and serializes in fewer bytes.

**Don't call `FileStorage.GetTotalSize()` every save** to check the quota. A write that would exceed it fails, and the `catch` reports it.

**Don't design a save format that grows unbounded** (e.g. "append every action"). Keep the save as a snapshot; derive history from events or separate logs.

**Don't read/write on `Update`.** A save per frame exceeds quota quickly and does nothing useful.

**Don't reach for reflection-based serializers** such as `Newtonsoft.Json`. The module disables reflection by default; `BufferWriter` and `BufferReader` are the idiomatic path.

## Validator

Paste `RpgGame.cs` into the [validator](../../validator.mdx) with the **World** context. Under **Avatar** or **Prop** it flags `FileStorage` and `WorldPermissions` as world-only.

## Extensions

| Extension | How |
| --- | --- |
| **Inventory** | An `int[] itemIds` or a `byte[] itemCounts` array. Serialize length + bytes. |
| **Enemies** | A `TurnBasedGame`-style authority loop where the "owner" is the world and the "enemy" is NPC logic. |
| **Quests** | A `byte[] questFlags` array; specific bits flip on item pickup / location visit. |
| **Multiplayer** | See [Networked RPG](networked-rpg.md) for how to extend this into a shared-world multiplayer RPG. |

## Full source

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
            InitializeFresh();
            Refresh();
            return;
        }
        Load();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed && !loaded)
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
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed) return;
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

[File Storage](../../file-storage.md) documents the save API and [Buffer Reader and Writer](../../api/buffer-reader-writer.md) covers binary packing. [Idle](idle.md) uses a similar save/load pattern, time-focused, and [Networked RPG](networked-rpg.md) is the multiplayer version.
