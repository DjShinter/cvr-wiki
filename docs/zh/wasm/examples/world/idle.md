---
title: 放置游戏
description: 适用于世界的放置游戏，玩家离开期间资源仍会累积，游戏状态通过 FileStorage 保存。
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "0eeb88ef122b"
---

在这个放置游戏中，资源每秒增加 `perSecond`，即使玩家不在世界中也会持续累积。玩家返回时，脚本根据存档中的 Unix 毫秒时间戳补算离线进度。脚本借助 `BufferWriter` 和 `BufferReader` 将状态打包为紧凑的二进制存档，再用 `FileStorage` 保存，因此需要 `FileStorageApiAllowed` 世界权限，当前游戏版本还需要 `FileStorageReadRawFiles`。由于 `FileStorage` 和 `WorldPermissions` 仅供世界脚本使用，本示例只能在世界中运行，在道具中调用这些接口没有效果。

## 场景设置 [#scene-setup]

1. 创建一个世界空间的 Canvas，添加两个 `TextMeshProUGUI` 文本标签，分别显示资源量和状态消息。
2. 添加 Save、Load 和 Reset 三个按钮，将各自的 On Click () 事件分别绑定到 `OnSaveClicked`、`OnLoadClicked` 和 `OnResetClicked`。
3. 在世界中的一个 GameObject 上添加 `Idle` 组件，将两个标签拖入 `Resource Label` 和 `Status Label`，按需要设置 `Per Second`，并固定使用同一个 `Save File Name`（默认值为 `idle-save.bin`）。日后改名会创建新的存档。

## 存档格式 [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

每份存档占 17 字节。数据打包在脚本内完成，因此保存时只需调用一次 `FileStorage.WriteFile(saveFileName, w.Span)`，加载时只需调用一次 `FileStorage.ReadFile`。

## 离线进度 [#offline-progress]

保存资源量时，同时记录时间，即将 `(resources, lastTickUnixMs)` 一并存入文件。加载时，脚本按以下步骤处理：

1. 读取存档中的 `(resources, lastTickUnixMs)`。
2. 计算 `offlineSeconds = (now - lastTickUnixMs) / 1000`。
3. 使用 `resources += offlineSeconds * perSecond` 补上离线期间的资源。
4. 设置 `lastTickUnixMs = now`。

此后，实时运行的 `Update` 循环只需处理玩家在线期间的进度，从上次更新时间起实时累积资源。

## 实现要点与常见错误 [#tips-and-common-mistakes]

需要获取实际时间时，使用 `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`，脚本中可以通过它获取真实的 UTC 时间。`Time.time` 从游戏启动时开始计时，无法反映玩家离开期间经过的时间，因此不适合此用途。

在点击按钮、购买升级等独立事件发生时保存，切勿每帧保存。`FileStorage.WriteFile` 会重写整个文件，文件大小计入存储配额。脚本不会收到 `OnApplicationQuit` 事件，因此设置保存按钮或每隔几分钟保存一次更可靠。

在存档开头留一个字节表示版本。日后修改存档结构时，借助这个字节便可自动迁移旧存档，避免进度丢失。这里无需使用 JSON，基于反射的序列化器需要反射支持，而只有勾选 `CCK Wasm Project Descriptor` 上的 Enable Reflection 才会启用反射，而且处理 17 字节的二进制数据比解析文本的开销小得多。用 `double` 或整数类型记录资源量，因为数值超过约 1600 万时，`float` 就会丢失精度。

每次访问文件前都通过 `StorageReady()` 检查是否同时获得 `FileStorageApiAllowed` 和 `FileStorageReadRawFiles`，这样首次加载世界或玩家拒绝授权时游戏也能正常运行。还要处理文件不存在的情况。首次游玩的玩家没有存档，因此先用 `FileExists` 检查文件是否存在，必要时从初始状态开始。在当前游戏版本中，对不存在的文件调用 `ReadFile` 会抛出异常，而不会返回空的 `CVRFile`。当前版本必须同时具备这两项权限才能创建存档文件，因此缺少任一项都要发起权限请求（见[文件存储](../../file-storage.md#differences-in-the-current-game-build)）。

## 测试 [#test-it]

1. 在 CCK 的构建窗口中使用 Build & Test。在权限提示中启用 File Storage 和 Read User Files 并确认，观察资源量持续增加。
2. 按下 Save，离开世界，等待一分钟后返回。资源量应包含离开期间的收益。
3. 按下 Reset 删除存档。要再次看到权限提示，按[05：文件存储记事本](../05-file-storage-notepad.md#where-the-note-is-saved)中的说明删除该世界的 `WasmPermissions.json`。

## 脚本验证 [#validator]

将 `Idle.cs` 粘贴到[脚本验证器](../../validator.mdx)中，选择 **World** 上下文。选择 **Avatar** 或 **Prop** 时，验证器会指出 `FileStorage` 和 `WorldPermissions` 仅供世界脚本使用。

## 玩法扩展 [#extending-it]

| 扩展功能 | 实现方式 |
| --- | --- |
| 多种资源 | 先写入一个字节表示资源种类数，再按种类逐一写入 `(tag, value)`。 |
| 点击获取资源 | 结合[点击游戏](clicker.md)，由 `OnClicked` 一次性增加一笔资源，`Update` 继续自动累积资源。 |
| 按倍率提高 `perSecond` 的升级 | 将已购买的等级存为 `int[]`，加载时重新计算资源累积速率。 |
| 排行榜 | 不时广播 `resources`，使用 `Networking.SendMessage` 发送，并用发送者的 `GetUsername()` 标记各条记录。 |

## 完整源码 [#full-source]

也可直接下载 [/assets/examples/world/Idle.cs](/assets/examples/world/Idle.cs)。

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

存档 API 见[文件存储](../../file-storage.md)，权限提示流程见[世界权限](../../world-permissions.md)，二进制数据打包见 [BufferReader 与 BufferWriter](../../api/buffer-reader-writer.md)。
