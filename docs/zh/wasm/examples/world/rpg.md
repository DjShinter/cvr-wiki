---
title: 角色扮演游戏（单人）
description: 在世界中运行的单人 RPG，记录生命值、经验值、等级和金币，设有升级曲线，并通过 FileStorage 保存进度。
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

这个示例提供了一个便于扩展的 RPG 基础框架，设有 Attack、Heal、Rest 三个操作按钮，并用 HP、Level、XP、Gold 四个标签显示玩家属性。玩家的经验值达到阈值时会自动升级，进度通过 `FileStorage` 保存。存储空间按世界划分，但文件内容由各客户端保存在本地，因此每位玩家都有独立的存档。在脚本已经记录的状态基础上，还可以加入遇敌、物品栏和任务等玩法。这个示例在世界中运行，主要是为了使用 `FileStorage`。

## 场景设置 [#scene-setup]

创建一个世界空间的 Canvas，添加四个用于显示属性的 TMP 文本标签（`hpLabel`、`levelLabel`、`xpLabel`、`goldLabel`），另设 `statusLabel` 显示操作反馈。

添加 Attack、Heal 和 Rest 三个操作按钮，分别绑定到 `OnAttackClicked`、`OnHealClicked` 和 `OnRestClicked`，再添加一个绑定到 `OnResetClicked` 的 Reset 按钮。这四个方法均声明为 `public`，并带有 `[ExternallyVisible]` 特性。

在世界根对象上添加 `RpgGame` 组件，将各文本标签指定给对应的字段，然后设置 `saveFileName`（默认值为 `rpg-save.bin`）。

## 存档格式 [#save-format]

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

保存时，脚本用 `BufferWriter` 将数据写成 25 字节，再将 `w.Span` 传给 `FileStorage.WriteFile`。加载时，脚本用 `new BufferReader(file.Bytes)` 解析读回的数据，因此保存和加载各只需一次 `FileStorage` 宿主调用。

## 升级曲线 [#level-up-curve]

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

每次升级都会将生命值上限提高 10 点，把当前生命值恢复到新上限，并将升到下一级所需的经验值提高 50 点。这些数值可按玩法调整。如果一次获得的经验值足以连升多级，`while` 循环会逐级应用这些变化。

## 实现要点与常见错误 [#tips-and-common-mistakes]

本示例在每次按下按钮时保存一次，因为每次只写 25 字节，开销很小。通常应在状态出现值得记录的变化时才保存，并且不要在 `Update` 中读写文件。逐帧保存没有实际作用，还会很快超出存储配额。也无需每次保存都调用 `FileStorage.GetTotalSize()` 查询配额，超出配额的写入会失败，并由 `catch` 报告错误。

`StorageReady()` 会同时检查 `FileStorageApiAllowed` 和 `FileStorageReadRawFiles`，缺少任一项就会发起权限请求，因为在当前游戏版本中，只有同时具备这两项权限才能创建存档文件。具体差异见[文件存储](../../file-storage.md#differences-in-the-current-game-build)。

如果存档损坏、缺失或版本不匹配，游戏就从初始状态开始，玩家虽会失去已有进度，但仍可游玩。

用 `int`、`byte` 等基本类型保存状态，便于 `BufferWriter` 紧凑地打包数据。只有自定义可序列化类确实能简化内容制作时，才有必要引入这类类型。生命值用整数保存，既能避免 `float` 带来的精度问题，也能节省空间。存档只需保留当前状态的快照，避免采用会让文件无限增长的格式，例如每次操作都追加一条记录。历史记录可从事件或单独的日志获取。模块默认禁用反射，无法使用 `Newtonsoft.Json` 这类基于反射的序列化器，通常用 `BufferWriter` 和 `BufferReader` 读写数据。

生成随机数时，使用带完整命名空间的 `UnityEngine.Random.Range(...)`，因为 `using System;` 也会将 `System.Random` 引入作用域。

## 验证器 [#validator]

在[验证器](../../validator.mdx)中粘贴 `RpgGame.cs`，并选择 **World** 上下文。如果选择 **Avatar** 或 **Prop**，验证器会将 `FileStorage` 和 `WorldPermissions` 标记为仅供世界脚本使用。

## 扩展思路 [#extending-it]

| 扩展方向 | 做法 |
| --- | --- |
| 物品栏 | 将物品数据存入 `int[] itemIds` 或 `byte[] itemCounts` 数组，序列化时先写数组长度，再写数据字节。 |
| 敌人 | 采用与 `TurnBasedGame` 类似的权威端处理流程，由世界充当「所有者」，由 NPC 逻辑控制「敌人」。 |
| 任务 | 用 `byte[] questFlags` 数组记录任务状态，玩家拾取物品或到访相应地点时，翻转对应的标志位。 |
| 多人玩法 | [联网角色扮演游戏](networked-rpg.md)展示了如何扩展这个示例，让多名玩家在同一个世界中一起游玩。 |

## 完整源码 [#full-source]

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

## 相关文档 [#related]

存档 API 的用法见[文件存储](../../file-storage.md)，二进制数据的打包方式见 [BufferReader 与 BufferWriter](../../api/buffer-reader-writer.md)。[放置游戏](idle.md)采用类似的方式保存和加载随时间累积的进度。
