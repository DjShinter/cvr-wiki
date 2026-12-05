---
title: 文件存储
description: 介绍 CVR 世界脚本如何跨会话保存文件、文件在磁盘上的存放方式、用户批准的存储配额，以及当前游戏版本的已知问题。
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1c1571744847"
---

只有世界脚本能保存跨会话的数据，道具和角色脚本都没有这个功能。每个世界都有自己的文件夹，位于本地应用数据文件夹下的 `ChilloutVR/WorldData/{worldId}/LocalStorage/`。每个文件都用随机生成的 128 字节密钥做异或混淆。脚本按名称访问文件，磁盘上则以哈希值命名，用起来就像键值存储。存储配额由世界权限决定，默认是 4 MB，你可以申请更大的配额。

## 准备工作

脚本必须是世界脚本。`FileStorage` 函数只在世界链接器中提供，在道具或角色中调用时只会执行返回默认值的空存根。

用户还必须授予世界权限 `FileStorageApiAllowed`。授权前，每次调用都会抛出 `WasmAccessDeniedException`，错误消息为 “File Storage API is currently not permitted.”（见[世界权限](world-permissions.md)）。写入的所有数据都必须在获批的 `FileStorageStorageLimit` 以内。

在当前游戏版本中，创建文件还需要 `FileStorageReadRawFiles`。没有这项权限时，查询尚无对应文件的名称会得到空结果，首次对该名称调用 `WriteFile` 就会抛出 `ArgumentNullException`。详见[当前游戏版本的差异](#differences-in-the-current-game-build)。

## 权限申请

当前 CCK 存根中的 `WasmScripting.FileStorage` 只负责将调用直接转发给 `FileStorageManager`。它没有提供 `CanUseFileStorage` 或 `RequestUseFileStorage` 辅助方法，所以你要自行调用 `WorldPermissions.Request`。同时申请原始文件读取权限，这样才能在当前游戏版本中创建文件。

```csharp
var granted = WorldPermissions.CurrentPermissions;
if (!granted.FileStorageApiAllowed || !granted.FileStorageReadRawFiles)
{
    WorldPermissions.Request(new WorldPermissions
    {
        FileStorageApiAllowed = true,
        FileStorageReadRawFiles = true,
        FileStorageStorageLimit = 4_194_304,
    });
    return;
}

byte[] save = FileStorage.FileExists("save.dat")
    ? FileStorage.ReadFile("save.dat").Bytes
    : null; // no save yet, start from the initial state
```

接着处理 `OnWorldPermissionsChanged`，在用户授权后继续。用户可以允许存储但拒绝读取原始文件，所以要检查这两个标志。

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## API 范围

`FileStorageBindings`（CCK 中的对应类型是 `WasmScripting.FileStorageBindings`）在 `CVR` 导入模块中定义了 11 个宿主函数，仅绑定到世界链接器。每个函数先用 `(Any, Any, Any)` 做访问检查，然后调用 `FileStorageManager.CheckAPIAccess`。

| 模块端 API（`WasmScripting.FileStorage`） | 宿主导入项 | 说明 |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | 读取整个文件，宿主在模块内存中为结果分配空间 |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | 读取指定范围，范围超出文件末尾时返回空结果 |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | 替换整个文件，受存储配额限制 |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | 原本用于从指定偏移量写入，当前游戏版本会将数据追加到末尾（见下文） |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | 只能在同一个世界内重命名，目标文件已存在时抛出 `IOException` |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | 返回所有文件名 |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | 当前游戏版本返回磁盘上的字节数，包含文件头 |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | 当前世界已占用的字节数 |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | 当前存储配额 |

文件名在模块和宿主之间以 UTF-8 编码传递（`WasmBindingUtils.ReadString`）。

## 磁盘布局

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` 按以下格式写入每个 `.wasmdata` 文件。

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

写入时先写到 `{hash}.part.wasmdata`。写完后，游戏删除旧的 `{hash}.wasmdata`，再把临时文件移到原位。即使写到一半抛出异常，也会执行这两步，所以写入失败可能只留下一份不完整的文件。

`index.wasmdata` 和其他 `.wasmdata` 文件一样，占用存储配额，也计入 1000 个文件的上限。当前游戏版本始终无法通过索引找到文件。遇到匹配的记录时，它会结束查找，却没有找到文件，随后改为扫描文件夹。如果扫描找到了文件，游戏就会在索引上次停止读取的位置再写入一条记录，大小为（32 + 文件名长度）× 2 + 2 字节。索引较小时，这个位置在文件末尾，索引就会变大。索引大于读取缓冲区后，或者查找因较早遇到匹配记录而停止时，新记录也可能覆盖已有字节。索引无法可靠地记录文件名与哈希值的对应关系，而且它占用的空间都会计入你的存储配额。

## 文件寻址

你传入的是逻辑名称，比如 `"player_stats.bin"` 或 `"session/last-run.json"`。文件名会经过哈希处理，所以斜杠不会创建子目录，磁盘上的文件始终用单个哈希值命名。所有文件都在同一个扁平命名空间里，你可以在名称中体现分组。

## 存储配额

申请时的默认值是 4 MB（`WorldPermissions` 和 CCK 存根中的 `FileStorageStorageLimit = 4194304`）。从未应用过权限申请的世界，配额是 0。用户可以在首次授权提示中调整配额，也可以之后在 CVR 界面里修改，可从 1 KB 到 16 GB 的 46 档中选择。

如果一次写入会使 `sum(file sizes) + bufferSize` 超过 `_maxSizeLimit`，`FileStorageManager.CheckCanWrite` 会在遍历目录后拒绝写入，并抛出异常。已有 1000 个 `.wasmdata` 文件时再创建一个，也会抛出异常（上限为 `MaxFileLimit = 1000`）。`GetTotalCapacity()` 返回当前配额，`GetTotalSize()` 返回当前用量，包含文件头和索引占用的字节数。

## 原始文件

第二个权限标志 `FileStorageReadRawFiles` 允许世界读取用户放进文件夹的原始文件，也就是并非由此脚本写入的文件。这些文件不占用存储配额。这个权限是为用户主动放入文件夹的大型只读内容包准备的。写入仍受存储配额限制。

在当前游戏版本中，即使没有这项权限，`GetFiles` 也会列出 `LocalStorage/` 中所有不以 `.wasmdata` 结尾的文件，但按名称读取这些文件仍需要权限。游戏将这类文件视为 `IsUserFile`，既不做异或处理，也不计入配额。对它们调用 `DeleteFile` 或 `RenameFile` 会删除或移动用户的文件。

## 当前游戏版本的差异

游戏版本（public-scripting，构建号 27001621）的 `FileStorageManager` 早于 CCK 4.0.3-Preview.2-WASM 中的版本。编辑器的测试模式用的是 CCK 里的实现，所以在 Play Mode 能正常保存的脚本进了游戏仍可能失败。请按表中的游戏表现编写脚本。

| 调用 | 当前游戏版本 | 编辑器中的 CCK 4.0.3-Preview.2-WASM |
| --- | --- | --- |
| 对尚无文件的名称调用 `WriteFile(name, bytes)`，或用 `RenameFile` 改成这个名称 | 未授予 `FileStorageReadRawFiles` 时抛出 `ArgumentNullException` | 创建文件 |
| 对尚无文件的名称调用 `WriteFile(name, bytes, offset)` | 无论是否获准读取原始文件，都会抛出异常（`ArgumentNullException` 或 `FileNotFoundException`） | 创建文件 |
| 对尚无文件的名称调用 `ReadFile(name)` 或 `GetFileSize(name)` | 抛出异常（未获准读取原始文件时是 `ArgumentNullException`，获准时是 `FileNotFoundException`） | 返回空文件或 `0` |
| 对尚无文件的名称调用 `DeleteFile(name)` | 未获准读取原始文件时抛出 `ArgumentNullException` | 无操作 |
| `WriteFile(name, bytes, offset)`，且 `offset` 大于 0 | 保留原有内容，并将 `bytes` 追加到末尾，具体偏移量不影响结果 | 复制开头的 `offset` 个字节（超出文件末尾的部分补零），写入 `bytes`，再保留余下的原有内容 |
| `ReadFile(name, offset, 0)`，且 `offset` 大于 0 | 返回空文件 | 从 `offset` 读到文件末尾 |
| `GetFileSize(name)` | 磁盘上的大小，包含 129 字节的文件头开销和文件名 | 仅返回数据长度 |
| `GetFiles()` | 无论是否获准读取原始文件，也会列出所有不以 `.wasmdata` 结尾的文件 | 只有获准读取原始文件时才列出用户文件 |
| 在其他调用创建 `LocalStorage/` 前调用 `GetTotalSize()` | 抛出 `DirectoryNotFoundException` | 返回 `0` |
| 对用户的原始文件调用 `DeleteFile` 或 `RenameFile` | 删除或移动文件 | 抛出 `UnauthorizedAccessException` |
| `offset` 或 `length` 为负数 | 不检查 | 抛出 `ArgumentOutOfRangeException` |
| 名称包含 ASCII 以外的字符 | 能保存，但之后找不到文件，因为文件头记录的是字符数，查找时却拿它和 UTF-8 字节数比较 | 正常工作 |
| `index.wasmdata` | 无法用来找到文件，但找到现有文件的调用会写入索引，因此索引可能变大，也可能覆盖已有记录 | 不使用 |

在游戏更新到较新的实现之前，请一并申请 `FileStorageReadRawFiles` 和 `FileStorageApiAllowed`，文件名只用 ASCII 字符。在调用 `ReadFile`、`GetFileSize` 或 `DeleteFile` 前先调用 `FileExists`（调用一次 `FileExists` 也会创建 `GetTotalSize` 所需的文件夹）。创建文件前检查两个权限标志。修改文件时，用 `WriteFile(name, bytes)` 重写整个文件，避免按偏移量修改。要追加内容，先用 `WriteFile(name, bytes)` 创建文件，等文件存在后再用 `WriteFile(name, bytes, GetFileSize(name))`。这样在当前游戏版本中可行，因为只要偏移量大于 0，写入就会变成追加。

## 原子性

整文件写入会先写到临时文件。当前游戏版本会先删除旧文件，再把临时文件移到原位，即使写入失败也会执行移动。如果丢失存档的代价较大，请保留一份副本，或者在数据中留一个版本字节。部分写入也不具备原子性。

## 安全性

这种存储方式没有密码学上的安全性。异或密钥保存在文件的固定位置，只能混淆数据，能访问文件系统的人都可以读取。这里适合保存普通状态，凭据、令牌等机密信息不要放在里面。

文件归属于 `{worldId}` 目录，每个世界都有各自的存储配额和命名空间。

## 处理二进制数据

文件只保存原始字节，没有类型信息，你可以自行选择序列化格式。

| 数据 | 格式 |
|------|--------|
| 少量结构化状态 | JSON，可用 .NET 的 `System.Text.Json`。 |
| 固定格式的二进制数据 | 使用 `BinaryWriter` / `BinaryReader` 或 `MemoryMarshal.AsBytes`。 |
| 基元类型数组 | 直接用 `MemoryMarshal.AsBytes` 快速复用现有数据。 |

## 源码参考

| 类型 | 用途 |
|------|------|
| `FileStorageManager` | 定义磁盘上的异或格式，执行存储配额、1000 个文件和 100 字符文件名的限制。 |
| `FileStorageBindings` | 提供宿主绑定（11 个函数）。 |
| `CVRFile` | 封装返回给模块的值（`byte[] Bytes`、`int Length`）。 |
| `WasmScripting.FileStorage` | 面向模块的适配层。 |

## 相关页面

[世界权限](world-permissions.md)介绍权限标志和配额滑动条，[权限](permissions.md)解释为什么这个 API 只在世界中可用。[文件存储记事本示例](examples/05-file-storage-notepad.md)展示了这些功能如何配合使用。
