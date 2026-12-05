---
title: 角色扮演游戏（单人）
description: 一个可放在世界里的单人 RPG，包含生命值、经验值、等级和金币，以及升级曲线和基于 FileStorage 的存档。
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

这是一个可以继续扩展的 RPG 基础框架。它有三个操作按钮（Attack、Heal、Rest）和四个属性标签（HP、Level、XP、Gold）。经验值达到阈值时会自动升级，存档由 `FileStorage` 保存。存储按世界划分，文件内容保存在各自的本地客户端，因此每位玩家都有自己的存档。你可以在现有状态的基础上加入遇敌、物品栏和任务。这个示例放在世界中运行，主要是因为它需要 `FileStorage`。

## 场景设置

创建一个世界空间的 Canvas，放入四个 TMP 文本标签（`hpLabel`、`levelLabel`、`xpLabel`、`goldLabel`），再添加用于显示操作反馈的 `statusLabel`。

添加 Attack、Heal 和 Rest 三个玩法按钮，分别接到 `OnAttackClicked`、`OnHealClicked` 和 `OnRestClicked`，再添加一个 Reset 按钮，接到 `OnResetClicked`。四个方法都是 `public`，并带有 `[ExternallyVisible]` 特性。

在世界根对象上挂载 `RpgGame` 组件，为所有标签字段指定对应的对象，再设置 `saveFileName`（默认值为 `rpg-save.bin`）。

## 存档格式

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

存档占 25 字节。先用 `BufferWriter` 写入数据，再将 `w.Span` 传给 `FileStorage.WriteFile`，读取时用 `new BufferReader(file.Bytes)` 解析文件内容。每次保存或加载都只需要一次 `FileStorage` 宿主调用。

## 升级曲线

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

每升一级，生命值上限增加 10 点，同时回满生命值，下一级所需的经验值再增加 50 点。你可以按玩法调整这些数值。`while` 循环能在一次获得大量经验值、跨过多个阈值时逐级应用升级效果。

## 使用技巧与常见错误

示例中每次按按钮都会保存，因为每次点击只写 25 字节，开销很小。通常只在有意义的状态变化发生时保存。不要在 `Update` 中读写文件。每帧都存一次没有实际作用，还会很快超过存储配额。也不必每次保存都调用 `FileStorage.GetTotalSize()` 检查配额。超出配额的写入会失败，`catch` 会报告错误。

`StorageReady()` 会检查 `FileStorageApiAllowed` 和 `FileStorageReadRawFiles`，缺少任一权限就会发起请求。当前游戏版本必须同时具备这两个权限才能创建存档文件，详见[文件存储](../../file-storage.md#differences-in-the-current-game-build)。

如果存档损坏、不存在或版本不同，就从初始状态开始。玩家会失去原有进度，但仍然可以游玩。

状态用 `int` 和 `byte` 等基本类型表示时，`BufferWriter` 能把数据写得很紧凑。只有在确实能简化制作时，才引入可序列化的自定义类。生命值用整数保存，避免 `float` 带来的精度问题，也能节省字节。只把当前状态的快照存进文件，避免采用不断增长的格式，例如每次操作都追加一条记录。需要查看历史时，从事件或单独的日志获取。模块默认禁用反射，无法使用 `Newtonsoft.Json` 这类依赖反射的序列化工具。一般使用 `BufferWriter` 和 `BufferReader`。

需要随机取值时，写出命名空间，调用 `UnityEngine.Random.Range(...)`，因为 `using System;` 也会引入 `System.Random`。

## 验证器

将 `RpgGame.cs` 粘贴到[验证器](../../validator.mdx)中，选择 **World** 上下文。选择 **Avatar** 或 **Prop** 时，验证器会指出 `FileStorage` 和 `WorldPermissions` 仅限世界使用。

## 扩展玩法

| 扩展 | 做法 |
| --- | --- |
| 物品栏 | 用 `int[] itemIds` 或 `byte[] itemCounts` 数组。序列化时先写长度，再写数据字节。 |
| 敌人 | 采用类似 `TurnBasedGame` 的权威端处理流程，由世界充当「所有者」，由 NPC 逻辑控制「敌人」。 |
| 任务 | 使用 `byte[] questFlags` 数组，在玩家拾取物品或到达指定地点时翻转对应的标志位。 |
| 多人玩法 | [联网角色扮演游戏](networked-rpg.md)演示了如何将这个示例扩展为同一世界中的多人 RPG。 |

## 完整源码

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

## 相关文档

[文件存储](../../file-storage.md)介绍了存档 API，[BufferReader 与 BufferWriter](../../api/buffer-reader-writer.md)介绍了二进制数据的打包方式。[放置游戏](idle.md)也采用类似的存读档方式来处理随时间累积的进度。
