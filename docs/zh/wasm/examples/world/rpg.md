---
title: 角色扮演游戏（单人）
description: 在世界中运行的单人 RPG，包含生命值、经验值、等级、金币和升级曲线，并通过 FileStorage 存档。
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "170fd737bfe1"
---

本示例提供了一个可供扩展的简易 RPG 框架，设有 Attack、Heal、Rest 三个操作按钮和 HP、Level、XP、Gold 四个属性标签。经验值达到阈值时会自动升级，存档通过 `FileStorage` 保存。存储空间按世界划分，文件内容则各自保存在本地客户端，因此每位玩家都有独立的存档。可以在现有状态的基础上加入遇敌、物品栏和任务等玩法。本示例需要 `FileStorage`，因此只能在世界中运行，在道具中调用存档接口没有效果。

## 场景设置 [#scene-setup]

在世界中创建 Canvas，添加四个 TMP 文本标签（`hpLabel`、`levelLabel`、`xpLabel`、`goldLabel`），另设 `statusLabel` 显示操作反馈。

添加 Attack、Heal 和 Rest 三个操作按钮，分别绑定到 `OnAttackClicked`、`OnHealClicked` 和 `OnRestClicked`，再添加一个绑定到 `OnResetClicked` 的 Reset 按钮。这四个方法均为 `public`，并带有 `[ExternallyVisible]` 特性。

在世界中的一个 GameObject 上添加 `RpgGame` 组件，将各标签拖入对应字段，并设置 `Save File Name`（默认值为 `rpg-save.bin`）。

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

每份存档占 25 字节。数据通过 `BufferWriter` 写入，以 `w.Span` 的形式传给 `FileStorage.WriteFile`，读回的数据通过 `new BufferReader(file.Bytes)` 解析，因此保存和加载各只需调用一次 `FileStorage`。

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

每次升级都会将生命值上限提高 10 点，将生命值回满，并将升到下一级所需的经验值提高 50 点。可根据玩法调整这些数值。如果一次获得的经验值跨越多个阈值，`while` 循环会逐级应用各次升级带来的变化。

## 实现要点与常见错误 [#tips-and-common-mistakes]

本示例每次按下按钮都会保存，因为开销很小（每次点击写入 25 字节）。通常只应在有值得记录的状态变化时保存，切勿在 `Update` 中读写文件。每帧保存意味着每帧都要写入磁盘，会占用帧时间并消耗脚本的时间预算。配额只计算文件大小，因此反复重写同一个小文件不会耗尽配额。也无需每次保存都调用 `FileStorage.GetTotalSize()` 检查配额。超出配额的写入会失败，由 `catch` 报告错误。

`StorageReady()` 会检查 `FileStorageApiAllowed` 和 `FileStorageReadRawFiles`，缺少任一项就会发起权限请求，因为当前游戏版本必须同时具备这两项权限才能创建存档文件（见[文件存储](../../file-storage.md#differences-in-the-current-game-build)）。

如果存档损坏、不存在或版本不符，就从初始状态开始。玩家虽会失去进度，但游戏仍然可以正常游玩。

用基本类型保存状态。`int` 和 `byte` 可通过 `BufferWriter` 紧凑地打包，因此只有自定义可序列化类确实能简化内容制作时才使用这类类型。用整数代替 `float` 记录生命值，可避免精度问题并节省空间。存档应只保留状态快照，避免使用会无限增长的格式（例如每次操作都追加一条记录），历史记录可通过事件或单独的日志获取。这里不宜使用 `Newtonsoft.Json` 等基于反射的序列化器，因为只有勾选 `CCK Wasm Project Descriptor` 上的 Enable Reflection 才会启用反射。通常使用 `BufferWriter` 和 `BufferReader` 读写数据。

生成随机数时，使用带有完整命名空间的 `UnityEngine.Random.Range(...)`，因为 `using System;` 也会将 `System.Random` 引入作用域。

## 测试 [#test-it]

1. 在 CCK 的构建窗口中使用 Build & Test，在权限提示中启用 File Storage 和 Read User Files 并确认。
2. 多次按下 Attack 直至升级，随后按下 Heal 和 Rest。
3. 重新加入世界，确认等级、经验值和金币已从存档恢复。
4. 按下 Reset 重新开始。要再次看到权限提示，按[05：文件存储记事本](../05-file-storage-notepad.md#where-the-note-is-saved)中的说明删除该世界的 `WasmPermissions.json`。

## 脚本验证 [#validator]

将 `RpgGame.cs` 粘贴到[脚本验证器](../../validator.mdx)中，选择 **World** 上下文。选择 **Avatar** 或 **Prop** 时，验证器会指出 `FileStorage` 和 `WorldPermissions` 仅供世界脚本使用。

## 玩法扩展 [#extending-it]

| 扩展方向 | 实现方式 |
| --- | --- |
| 物品栏 | 使用 `int[] itemIds` 或 `byte[] itemCounts` 数组，序列化时先写入数组长度，再写入数据字节。 |
| 敌人 | 采用类似 `TurnBasedGame` 的权威端处理流程，由世界充当「所有者」，由 NPC 逻辑充当「敌人」。 |
| 任务 | 使用 `byte[] questFlags` 数组，在拾取物品或到访指定地点时翻转对应的标志位。 |
| 多人玩法 | [联网角色扮演游戏](networked-rpg.md)展示了如何将本示例扩展为多名玩家在同一世界中游玩的 RPG。 |

## 完整源码 [#full-source]

也可直接下载 [/assets/examples/world/RpgGame.cs](/assets/examples/world/RpgGame.cs)。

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

存档 API 见[文件存储](../../file-storage.md)，二进制数据打包见 [BufferReader 与 BufferWriter](../../api/buffer-reader-writer.md)。[放置游戏](idle.md)采用类似的保存与加载方式，进度则依赖时间累积。
