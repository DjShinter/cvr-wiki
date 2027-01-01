---
title: 文件存储
description: "通过 ChilloutVR 世界脚本保存下次访问时可读取的数据：API、存储配额及用尽时的行为、文件命名规则和测试文件位置。"
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "3670f716b4bc"
---

`FileStorage` 允许世界脚本在玩家电脑上保存文件，下次访问世界时再读取，可用于保存游戏存档、设置或最高分。这项功能仅限世界脚本使用，须经玩家授权，并受玩家选择的存储配额限制。每位玩家的文件都保存在各自的电脑上，文件不会共享或同步，因此其他玩家需要的数据应通过[网络通信](networking.md)发送。

## 使用条件 [#before-you-can-use-it]

脚本必须是世界脚本。在道具或 avatar 脚本中，所有 `FileStorage` 调用都能通过编译，但运行时不会产生实际效果：`FileExists` 返回 `false`，`ReadFile` 返回空文件，`GetFiles` 返回空数组，查询大小时返回 0，写入操作则会被丢弃，这些调用均不会抛出异常。

玩家还必须允许 File Storage（文件存储）。在获得授权前，除 `GetTotalCapacity()` 外的所有调用都会抛出异常，消息以 `File Storage API is currently not permitted.` 开头。通过 `WorldPermissions.Request` 申请权限，在 `OnWorldPermissionsChanged` 报告已获准 `FileStorageApiAllowed` 后开始使用存储。[世界权限](world-permissions.md)介绍了授权提示、部分授权的处理方式及测试方法。

在当前游戏版本中，还需一并申请 `FileStorageReadRawFiles`。缺少这项权限时无法创建尚不存在的文件，首次对新文件名调用 `WriteFile` 会抛出 `ArgumentNullException`。读取和覆盖已有文件则只需 `FileStorageApiAllowed`。详见[当前游戏版本的行为差异](#differences-in-the-current-game-build)。

## API [#api]

`WasmScripting.FileStorage` 的所有成员均为静态成员。文件名使用字符串，文件内容采用字节数据，格式由脚本自行决定。

| 成员 | 当前游戏版本中的行为 |
| --- | --- |
| `CVRFile ReadFile(string fileName)` | 读取整个文件。如果文件名没有对应的文件，则抛出异常，因此应先调用 `FileExists`。 |
| `CVRFile ReadFile(string fileName, int offset, int length)` | 读取 `length` 个字节，起始位置为 `offset`。如果读取范围超出文件末尾，或 `length` 为 0 且 `offset` 大于 0，则返回空文件。 |
| `void WriteFile(string fileName, Span<byte> bytes)` | 用 `bytes` 替换文件内容，或创建文件。 |
| `void WriteFile(string fileName, Span<byte> bytes, int offset)` | 用于从指定偏移量写入。当 `offset` 为 0 时覆盖文件开头并保留其余内容。当 `offset` 大于 0 时，无论具体值是多少，都会将 `bytes` 追加到末尾。如果文件尚不存在，则抛出异常。 |
| `void DeleteFile(string fileName)` | 用于删除文件。在当前游戏版本中，如果要删除脚本保存的文件，游戏会抛出 `IOException`（“The process cannot access the file ... because it is being used by another process”，因为游戏查找文件名时打开了文件，尚未关闭），文件仍然保留。获得 Read User Files 权限后，则确实会删除玩家自行放入文件夹的文件。 |
| `void RenameFile(string oldFileName, string newFileName)` | 旧文件名没有对应文件时无效果。新文件名已被占用时，抛出 `IOException`，消息为“Target file already exists.”。对脚本保存的文件操作时，会以新文件名写入副本（当前版本需要 Read User Files 权限），随后在删除旧文件时抛出 `IOException`，因此两个文件名对应的文件都会保留。 |
| `bool FileExists(string fileName)` | 文件名没有对应文件时返回 `false`，因此应在调用 `ReadFile`、`GetFileSize` 或 `DeleteFile` 前先调用此方法。对于不符合[文件命名规则](#file-names)的名称（以 `.wasmdata` 结尾，或移除字符后为空），仍会抛出异常。 |
| `string[] GetFiles()` | 返回所有已保存文件的名称，以及玩家自行放入文件夹的所有文件名。 |
| `int GetFileSize(string fileName)` | 返回磁盘上的大小，包括数据、129 字节的文件头和文件名。 |
| `long GetTotalSize()` | 按存储配额的计算方式返回世界已使用的字节数。在其他调用创建世界的存储文件夹之前，会抛出 `DirectoryNotFoundException`。调用任意一次 `FileExists` 即可创建该文件夹。 |
| `long GetTotalCapacity()` | 返回以字节为单位的存储配额。无需授权即可调用，玩家从未回应过该世界的授权申请时返回 0。 |

`CVRFile` 有两个成员，分别为 `Bytes` 和 `int Length`。在游戏中，`Bytes` 是一个 `Span<byte>`，指向属于 `CVRFile` 的内存，该对象被垃圾回收后，内存也会释放。如果读取后还要继续使用数据，用 `file.Bytes.ToArray()` 复制一份。Unity 编译脚本时使用的 CCK 版本将 `Bytes` 声明为 `byte[]`，因此需添加 `using System.Linq;`，使上述代码在两种环境下均可编译。

本页所列异常类型是游戏日志中显示的类型。脚本应以 `Exception` 捕获异常，并通过 `e.GetBaseException().Message` 获取游戏的异常消息（原因见[编译错误与调试](errors-and-debugging.md#exceptions-in-your-script)），因此应将存储操作放在 `try`/`catch` 中。

## 存储配额 [#the-quota]

存储配额为玩家针对该世界保存的 `FileStorageStorageLimit`，即回应授权申请时滑动条上的数值。如果玩家保留申请中的默认值，配额为 4 MB，如果从未回应，则为 0。`GetTotalCapacity()` 返回配额，`GetTotalSize()` 返回已用空间。

每个已保存文件都按实际磁盘占用计入配额，包括数据、129 字节和文件名长度。文件夹内还有一个 `index.wasmdata`，每当调用找到已有文件时，游戏都会自行写入这个文件。游戏不会用它查找文件，但它同样占用配额。玩家自行放入文件夹的文件不占用配额。

| 限制 | 达到限制时的行为 |
| --- | --- |
| 存储配额 | 如果写入会导致总用量超出配额，游戏会在写入任何数据前抛出异常，旧文件保持原样。异常消息为“The directory size limit was reach. Writing of files that crosses this limit is not allowed. Delete or overwrite files to write more”。覆盖文件时只计算大小差值，而配额检查只计入写入的字节，不计新文件的文件头，因此文件夹的总大小可能超出配额一个文件头的大小。 |
| 1000 个文件 | 文件夹中已有 1000 个已保存文件时，再创建文件会抛出异常，消息为“The max file limit was reached. Creating more files are not allowed. Delete other files to create more”。游戏的索引文件也是这 1000 个文件之一。当前游戏版本中，`DeleteFile` 无法删除脚本保存的文件，因此应复用已有文件名，避免不断新建文件。 |
| 调低配额 | 如果玩家将配额调至低于当前用量，文件仍会保留且可以读取，但只有写入后的总用量不超过配额，写入才会成功。由于当前游戏版本中 `DeleteFile` 无法删除脚本保存的文件，脚本只能通过用较少的数据覆盖文件来降低用量，而且一次写入就必须使总用量降到配额以内（覆盖时只计算大小差值）。 |

需要更多空间时，可以增大 `FileStorageStorageLimit`（选择滑动条中的一档）并重新申请，或引导玩家在主菜单中打开该世界的 Permissions 页面，自行提高配额。

## 文件命名规则 [#file-names]

脚本按名称访问文件，游戏根据每个名称的哈希值为磁盘上的文件命名。所有文件名都处于同一层级，不支持子文件夹，因此可将分组信息写入文件名，例如 `slot1-progress.bin`。

| 规则 | 效果 |
| --- | --- |
| 移除 Windows 文件名不允许使用的字符（`\ / : * ? " < > \|` 及控制字符），并去除首尾空格 | `saves/slot1.bin` 和 `savesslot1.bin` 指向同一个文件。如果处理后名称为空，则抛出 `ArgumentException`，消息为“Given file name is not valid”。 |
| 禁止使用以 `.wasmdata` 结尾的名称 | 抛出 `UnauthorizedAccessException`，消息为“Accessing raw contents of internal files is not allowed.”。 |
| 仅使用 ASCII 字符 | 在当前游戏版本中，含有其他字符的文件名可以保存，但此后无法再找到对应文件。`FileExists` 返回 `false`，文件仍占用配额，且 `GetFiles` 返回的名称会出现乱码。 |
| 名称长度不超过 100 个字符 | 更长的名称会被截断至 101 个字符。一旦存在名称长达 101 个字符的文件，`GetFiles` 就会抛出异常。 |
| 名称区分大小写 | `Save.bin` 和 `save.bin` 是两个文件。 |

## 读取玩家自行放入的文件 [#reading-the-players-own-files]

获得 `FileStorageReadRawFiles`（授权提示中的 Read User Files）后，`ReadFile` 也能按文件名查找玩家复制到世界的 `LocalStorage` 文件夹中的文件，并返回磁盘上的原始内容。这些文件不占用配额。世界可借此加载玩家提供的内容，比如模拟器所需的 ROM。如果脚本保存的文件与玩家放入的文件同名，则优先读取前者。

无论玩家是否允许 Read User Files，`GetFiles` 都会列出玩家的文件，只有读取时才需要此权限。授权提示告知玩家世界无法修改这些文件，但在当前游戏版本中，获得 Read User Files 权限后，对这类文件名调用 `DeleteFile` 会删除玩家的文件，因此应避免操作这些文件。对其调用 `RenameFile` 会以新名称保存一份副本，随后抛出异常，玩家的原文件仍会保留。以同名调用 `WriteFile` 会创建一个脚本保存的文件，此后它将遮蔽玩家放入的原文件。

## 当前游戏版本的行为差异 [#differences-in-the-current-game-build]

public-scripting 构建 27823568 中的文件存储实现早于 CCK 4.0.3-Preview.2-WASM 中的实现。Unity 编辑器的测试模式使用 CCK 中的实现，因此即使脚本在编辑器中可以正常保存，进入游戏后仍可能失败。编写脚本时应以表格中的游戏行为为准。

| 调用条件 | 当前游戏版本 | 编辑器中的 CCK 4.0.3-Preview.2-WASM |
| --- | --- | --- |
| 对尚无对应文件的名称调用 `WriteFile(name, bytes)` 或将文件 `RenameFile` 到该名称 | 抛出 `ArgumentNullException`，除非已获准 `FileStorageReadRawFiles` | 创建文件 |
| 对尚无对应文件的名称调用 `WriteFile(name, bytes, offset)` | 无论是否获准读取原始文件，均抛出异常（`ArgumentNullException` 或 `FileNotFoundException`） | 创建文件 |
| 对尚无对应文件的名称调用 `ReadFile(name)` 或 `GetFileSize(name)` | 抛出异常（未获准读取原始文件时为 `ArgumentNullException`，获准时为 `FileNotFoundException`） | 返回空文件或 `0` |
| 对尚无对应文件的名称调用 `DeleteFile(name)` | 未获准读取原始文件时抛出 `ArgumentNullException` | 无效果 |
| 对脚本保存的文件调用 `DeleteFile` | 抛出 `IOException`，文件仍保留 | 删除文件 |
| 对脚本保存的文件调用 `RenameFile` | 以新名称写入文件，随后抛出 `IOException`，两个文件均保留 | 重命名文件 |
| 调用 `WriteFile(name, bytes, offset)`，其中 `offset` 大于 0 | 无论偏移量是多少，均保留全部原有内容，并将 `bytes` 追加到末尾 | 先复制文件开头的 `offset` 个字节（超出末尾的部分补零），再写入 `bytes`，最后保留原文件剩余的内容 |
| 调用 `ReadFile(name, offset, 0)`，其中 `offset` 大于 0 | 返回空文件 | 从 `offset` 读取至文件末尾 |
| `GetFileSize(name)` | 磁盘占用大小，包括 129 字节的文件头和文件名 | 仅返回数据长度 |
| `GetFiles()` | 无论是否获准读取原始文件，均额外列出玩家自行放入文件夹的所有文件 | 仅在获准读取原始文件时列出玩家放入的文件 |
| 在其他调用创建文件夹之前调用 `GetTotalSize()` | 抛出 `DirectoryNotFoundException` | 返回 `0` |
| 对玩家放入的文件调用 `DeleteFile` | 删除文件 | 抛出 `UnauthorizedAccessException` |
| 对玩家放入的文件调用 `RenameFile` | 以新名称保存副本，随后抛出 `IOException`，玩家放入的原文件仍保留 | 抛出 `UnauthorizedAccessException` |
| `offset` 或 `length` 为负值 | 不检查负值 | 抛出 `ArgumentOutOfRangeException` |
| 名称包含非 ASCII 字符 | 可以保存，但此后无法再找到文件 | 可正常使用 |
| `index.wasmdata` | 游戏不会用它查找文件，但调用找到已有文件时会写入索引，且索引占用配额 | 不使用 |

在游戏采用新版实现之前，一并申请 `FileStorageReadRawFiles` 和 `FileStorageApiAllowed`，使用较短且仅含 ASCII 字符的文件名，先调用 `FileExists`，再调用 `ReadFile`、`GetFileSize` 或 `DeleteFile`（调用一次 `FileExists` 还会创建 `GetTotalSize` 所需的文件夹），创建文件前检查两项权限标志，并使用 `WriteFile(name, bytes)` 重写整个文件，避免按偏移量修改文件。需要追加数据时，先用 `WriteFile(name, bytes)` 创建文件，待文件存在后再调用 `WriteFile(name, bytes, GetFileSize(name))`。当前游戏版本会将偏移量大于 0 的写入作为追加操作处理，因此这种方法可以生效。

## 安全保存数据 [#saving-safely]

整文件写入会先将数据写入临时文件，再用它替换旧文件。在当前游戏版本中，游戏会先删除旧文件，即使写入中途失败（例如磁盘已满），也会继续替换文件，因此写入失败后可能只剩下一个数据不完整的文件。配额检查失败时则会在改动任何文件前抛出异常。如果丢失存档的代价较高，可参照下方示例保留两份副本并交替写入，同时在数据中存入版本号，以便识别损坏或过时的文件。

游戏使用存放在文件内部的随机密钥混淆该文件的数据。授权提示将这一处理称为加密，但它只能防止随手查看文件时直接看出数据内容，任何玩家都能读取或编辑自己的存档。避免在文件存储中保存机密信息，并检查读出的每个值，因为玩家可能修改这些值。

## 示例 [#example]

下面的世界脚本保留两个存档槽位，交替写入，并加载最新且可正常读取的一份存档。将 `Save` 绑定到按钮，或在数据发生变化后通过脚本调用。

```csharp
using System;
using System.Linq;
using UnityEngine;
using WasmScripting;

// World script. Keeps two save slots and writes them in turn, so a write that fails
// partway can only damage the older copy. Loads the newest slot that reads back cleanly.
public partial class TwoSlotSave : WasmBehaviour
{
    const uint Magic = 0x31564153; // "SAV1"
    static readonly string[] Slots = { "save-a.bin", "save-b.bin" };

    public int coins;
    public int level = 1;

    uint sequence;  // goes up by one with every save
    bool canRead;   // FileStorageApiAllowed
    bool canCreate; // FileStorageReadRawFiles as well, needed to create files in this game build
    bool loaded;

    void Start()
    {
        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions p)
    {
        try
        {
            canRead = p.FileStorageApiAllowed;
            canCreate = canRead && p.FileStorageReadRawFiles;
            if (canRead && !loaded)
            {
                loaded = true;
                LoadNewest();
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[Save] " + e.GetBaseException().Message);
        }
    }

    [ExternallyVisible]
    public void Save()
    {
        if (!canRead) return;
        string slot = Slots[(int)((sequence + 1) % 2)];
        try
        {
            if (!canCreate && !FileStorage.FileExists(slot)) return;
            using var w = new BufferWriter(16);
            w.Write(Magic);
            w.Write(sequence + 1);
            w.Write(coins);
            w.Write(level);
            FileStorage.WriteFile(slot, w.Span);
            sequence++;
        }
        catch (Exception e)
        {
            // The quota or the file limit was reached, or storage was just turned off.
            Debug.LogWarning("[Save] could not save " + slot + ": " + e.GetBaseException().Message);
        }
    }

    void LoadNewest()
    {
        bool found = false;
        foreach (string slot in Slots)
        {
            if (!TryRead(slot, out uint seq, out int savedCoins, out int savedLevel)) continue;
            if (found && seq <= sequence) continue;
            found = true;
            sequence = seq;
            coins = savedCoins;
            level = savedLevel;
        }
    }

    static bool TryRead(string slot, out uint seq, out int coins, out int level)
    {
        seq = 0;
        coins = 0;
        level = 1;
        try
        {
            if (!FileStorage.FileExists(slot)) return false;
            // Copy the bytes out: in the game, CVRFile.Bytes points at memory the
            // CVRFile frees later. (System.Linq makes this line compile in Unity too.)
            byte[] data = FileStorage.ReadFile(slot).Bytes.ToArray();
            var r = new BufferReader(data);
            if (r.Remaining != 16) return false;
            r.Read(out uint magic);
            r.Read(out seq);
            r.Read(out coins);
            r.Read(out level);
            // Players can edit or damage their files, so check every value.
            return magic == Magic && coins >= 0 && level >= 1 && level <= 100;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] could not read " + slot + ": " + e.GetBaseException().Message);
            return false;
        }
    }
}
```

可以像本例一样使用 [BufferWriter 和 BufferReader](api/buffer-reader-writer.md) 方便地封装字节数据。[文件存储记事本](examples/05-file-storage-notepad.md)示例演示了文本保存，[世界权限](world-permissions.md#complete-example)则提供了一个保存设置的示例，即使玩家拒绝存储权限也能继续运行。

## 文件位置 [#where-the-files-are]

每个世界都有单独的文件夹，各自拥有独立的存储配额和文件命名空间。

| 系统 | 文件夹 |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` |
| 使用 Proton 的 Linux | 游戏所在 Steam 库中的 `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/LocalStorage/` |

世界权限页面上的 Open Storage Folder 按钮可打开该文件夹。脚本保存的文件名采用 `<hash>.wasmdata` 的形式，因此无法通过磁盘上的文件名区分对应数据，而玩家自行放入的文件会保留原名。Build & Test 会话使用单独的世界 ID，与已发布的世界分开。测试时若要清空数据，先离开世界，删除 `LocalStorage` 文件夹，再重新加载世界。如需再次显示授权提示，再删除与该文件夹同级的 `WasmPermissions.json`。

## 相关页面 [#related]

[世界权限](world-permissions.md)介绍存储权限的申请和配额，[限制](limits.md)汇总各项限制，[脚本的访问范围](permissions.md)说明脚本在文件存储之外可访问的内容。
