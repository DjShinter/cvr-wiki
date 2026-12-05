---
title: 放置游戏
description: 一个在世界中运行的放置游戏，玩家离开后仍能积累资源，并通过 FileStorage 保存状态。
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

在这个放置游戏里，即使玩家离开世界，资源也会按每秒 `perSecond` 的速率积累。玩家回来时，脚本根据存档中的 Unix 毫秒时间戳补算离线进度。脚本用 `BufferWriter` 和 `BufferReader` 打包和读取紧凑的二进制存档，并通过 `FileStorage` 保存，因此需要 `FileStorageApiAllowed` 世界权限，当前游戏版本还需要 `FileStorageReadRawFiles`。`FileStorage` 和 `WorldPermissions` 只为世界绑定，所以这个脚本只能在世界中运行。

## 场景配置

在世界场景中创建一个 Canvas，添加 `resourceLabel` 和 `statusLabel` 两个 TMP 文本组件，以及「保存」「读取」「重置」三个按钮，分别接到标注了 `[ExternallyVisible]` 的 `OnSaveClicked`、`OnLoadClicked` 和 `OnResetClicked` 方法。

把 `Idle` 组件挂到世界根对象上，为 TMP 字段赋值，把 `perSecond` 设为所需的资源生成速率，并将 `saveFileName` 设为固定路径（默认为 `idle-save.bin`）。

## 存档格式

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

每个存档占 17 字节。数据打包完全在模块内完成，只有实际读写文件时才调用宿主：保存时调用一次 `FileStorage.WriteFile(saveFileName, w.Span)`，读取时调用一次 `FileStorage.ReadFile`。

## 离线进度

将资源总量和上次更新时间一起保存为 `(resources, lastTickUnixMs)`。加载存档时按以下步骤计算。

1. 读取存档中的 `(resources, lastTickUnixMs)`。
2. 计算 `offlineSeconds = (now - lastTickUnixMs) / 1000`。
3. 用 `resources += offlineSeconds * perSecond` 加上离线期间获得的资源。
4. 设置 `lastTickUnixMs = now`。

之后，`Update` 循环只需处理在线进度，以上次更新时间为起点实时累积资源。

## 实用技巧与常见错误

要读取实际时间，使用 `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`。模块通过 WASI 读取时钟，因此在沙箱里也能获取正确的 UTC 时间。`Time.time` 会在场景重新加载时重置，玩家离开时也不会继续计时。

在按下按钮、升级或退出等离散事件发生时保存，别每帧都写。`FileStorage.WriteFile` 是会重写整个文件的宿主调用，并受存储配额限制。

在存档开头写入一个版本字节。以后变更数据格式时，凭这一个字节就能自动迁移旧存档，避免丢失进度。这里可以省去 JSON：模块默认关闭反射，依赖反射的序列化器需要额外启用它，读写 17 字节的二进制数据也比解析文本省得多。用 `double` 或整数类型保存资源量，因为数值超过约 1600 万后，`float` 会开始丢失精度。

每次访问文件前，都用 `StorageReady()` 检查 `FileStorageApiAllowed` 和 `FileStorageReadRawFiles`，这样新世界里还没授权或用户拒绝授权时，游戏仍能运行。也要处理文件不存在的情况。首次游玩的玩家没有存档，先用 `FileExists` 检查，没有文件就从初始状态开始。当前游戏版本对不存在的文件调用 `ReadFile` 会抛出异常，不会返回空的 `CVRFile`。缺少任一权限标志时就发起请求，因为当前游戏版本必须同时具备这两个权限才能创建存档文件，详见[文件存储](../../file-storage.md#differences-in-the-current-game-build)。

## 验证器

将 `Idle.cs` 粘贴到[验证器](../../validator.mdx)中，选择 **World** 上下文。选择 **Avatar** 或 **Prop** 时，验证器会指出 `FileStorage` 和 `WorldPermissions` 仅限世界使用。

## 扩展玩法

| 扩展 | 做法 |
| --- | --- |
| 多种资源 | 先用一个字节记录资源种类数，再为每种资源依次写入一组 `(tag, value)`。 |
| 手动点击获取资源 | 结合[点击游戏](clicker.md)。`OnClicked` 一次增加一笔资源，`Update` 则照常随时间累积资源。 |
| 让升级按倍率提高 `perSecond` | 用 `int[]` 记录已购买的等级，加载存档时重新计算速率。 |
| 排行榜 | 偶尔广播一次 `resources`，通过 `Networking.SendMessage` 发送，再用发送者的 `GetUsername()` 给各条记录标注玩家名。 |

## 完整源码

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

## 相关文档

[文件存储](../../file-storage.md)介绍了存档 API，[世界权限](../../world-permissions.md)说明了如何发起授权请求，[BufferReader 与 BufferWriter](../../api/buffer-reader-writer.md)介绍了二进制数据的读写。
