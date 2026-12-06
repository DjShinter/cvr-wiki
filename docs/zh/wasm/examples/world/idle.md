---
title: 放置游戏
description: 适用于世界的放置游戏。玩家离开世界期间仍可获得资源，游戏状态通过 FileStorage 存档。
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

这个放置游戏的资源每秒增加 `perSecond`，玩家离开世界期间也会获得资源。玩家重新进入世界时，脚本会根据存档中的 Unix 毫秒时间戳补算离线进度。脚本用 `BufferWriter` 和 `BufferReader` 编解码紧凑的二进制存档，并通过 `FileStorage` 保存，因此需要 `FileStorageApiAllowed` 世界权限，当前游戏版本还需要 `FileStorageReadRawFiles`。由于 `FileStorage` 和 `WorldPermissions` 仅对世界脚本提供绑定，此示例只能在世界中运行。

## 场景配置 [#scene-setup]

在世界场景中创建 Canvas，添加供 `resourceLabel` 和 `statusLabel` 引用的两个 TMP 文本组件，再添加「保存」「加载」「重置」三个按钮，依次绑定到带有 `[ExternallyVisible]` 特性的 `OnSaveClicked`、`OnLoadClicked` 和 `OnResetClicked` 方法。

将 `Idle` 组件添加到世界根对象，给两个 TMP 字段指定对应的文本组件，再将 `perSecond` 设为所需的资源累积速率，并为 `saveFileName` 指定固定路径（默认为 `idle-save.bin`）。

## 存档格式 [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

每份存档共占 17 字节，数据打包在模块内完成，因此实际读写存档数据各需一次宿主调用，保存时调用 `FileStorage.WriteFile(saveFileName, w.Span)`，加载时调用 `FileStorage.ReadFile`。

## 离线进度 [#offline-progress]

保存时将资源总量与上次更新时间一并记为 `(resources, lastTickUnixMs)`，这样加载存档时就有时间基准来补算离线收益。补算步骤如下。

1. 从存档读出 `(resources, lastTickUnixMs)`。
2. 按 `offlineSeconds = (now - lastTickUnixMs) / 1000` 算出离线时长（秒）。
3. 执行 `resources += offlineSeconds * perSecond`，将离线期间的收益计入资源总量。
4. 执行 `lastTickUnixMs = now`，将计时基准更新为当前时间。

补算完成后，`Update` 循环只需处理在线进度，按距上次更新的时间实时累积资源。

## 实现要点与常见错误 [#tips-and-common-mistakes]

取实际时间时，使用 `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`。模块通过 WASI 访问时钟，因此即使在沙箱中也能读到正确的 UTC 时间。`Time.time` 在重新加载场景时会重置，玩家离开世界期间也不会继续计时，因此不适用于补算离线进度。

在按下按钮、升级或退出等离散事件发生时保存即可。宿主调用 `FileStorage.WriteFile` 每次都会重写整个文件，且受存储配额限制，因此不要每帧写入。

在存档开头留一个字节记录格式版本，日后调整存档结构时，就能在不打扰玩家的情况下迁移旧存档，避免丢失进度。这里适合直接使用二进制存档，因为依赖反射的 JSON 序列化器要求启用模块默认关闭的反射功能，而处理 17 字节的二进制数据也比解析文本开销小得多。资源总量应使用 `double` 或整数类型保存，因为数值超过约 1600 万时，`float` 就会丢失精度。

每次访问文件前，先用 `StorageReady()` 确认 `FileStorageApiAllowed` 和 `FileStorageReadRawFiles` 均已获准，这样即使是尚未授权的新世界，或玩家拒绝了授权，游戏也能正常运行。首次游玩的玩家还没有存档，因此应先用 `FileExists` 检查文件是否存在，没有文件就从初始状态开始。当前游戏版本对不存在的文件调用 `ReadFile` 时会抛出异常，而不会返回空的 `CVRFile`。由于当前版本必须同时具备这两项权限才能创建存档文件，缺少其中任何一项都要发起权限请求。具体差异见[文件存储](../../file-storage.md#differences-in-the-current-game-build)。

## 脚本验证 [#validator]

将 `Idle.cs` 粘贴到[脚本验证器](../../validator.mdx)中，并选择 **World** 上下文。如果改选 **Avatar** 或 **Prop**，验证器会将 `FileStorage` 和 `WorldPermissions` 标记为仅限世界的接口。

## 玩法扩展 [#extending-it]

| 扩展功能 | 实现方式 |
| --- | --- |
| 多种资源 | 用一个字节记录资源种类数，随后按种类各写入一组 `(tag, value)`。 |
| 点击获取资源 | 结合[点击游戏](clicker.md)的写法，由 `OnClicked` 在每次点击时增加一笔资源，`Update` 仍按时间自动累积资源。 |
| 按倍率提高 `perSecond` 的升级 | 将已购买的等级存为 `int[]`，加载存档时据此重新计算资源累积速率。 |
| 排行榜 | 适时广播 `resources`，用 `Networking.SendMessage` 发送资源量，并通过发送者的 `GetUsername()` 为每条记录标注玩家名。 |

## 完整源码 [#full-source]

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

## 相关文档 [#related]

存档 API 见[文件存储](../../file-storage.md)，权限请求流程见[世界权限](../../world-permissions.md)，二进制数据的打包和读取见[BufferReader 与 BufferWriter](../../api/buffer-reader-writer.md)。
