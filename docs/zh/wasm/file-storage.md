---
title: 文件存储
description: CVR 世界脚本的跨会话文件存储，包括磁盘布局、用户授权的存储配额和当前游戏版本的已知问题。
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "e0f2cca18d79"
---

跨会话保存数据仅向世界脚本开放，道具和 avatar 脚本均无法使用这项功能。游戏在本地应用数据目录下为每个世界单独存放文件，路径为 `ChilloutVR/WorldData/{worldId}/LocalStorage/`，并用各文件独有的 128 字节随机密钥做异或混淆。脚本按逻辑名称访问文件，游戏则以名称的哈希值作为磁盘上的文件名，因此这套接口用起来就像键值存储。存储配额由世界权限决定，默认是 4 MB，也可以申请更大的配额。

## 使用条件 [#prerequisites]

`FileStorage` 函数只在世界链接器中提供，道具或 avatar 脚本调用这些函数时，只会进入返回默认值的空存根。

世界还须获得用户授予的 `FileStorageApiAllowed` 权限。在此之前，每次调用都会抛出 `WasmAccessDeniedException`，错误消息为“File Storage API is currently not permitted.”（见[世界权限](world-permissions.md)）。写入数据时，总用量必须控制在获批的 `FileStorageStorageLimit` 内。

当前游戏版本还要求先取得 `FileStorageReadRawFiles` 权限才能创建文件。缺少这项权限时，查找尚未使用的文件名会得到空结果，首次以该名称调用 `WriteFile` 时便会抛出 `ArgumentNullException`。详见[当前游戏版本的行为差异](#differences-in-the-current-game-build)。

## 权限申请 [#permission-request]

当前 CCK 存根中的 `WasmScripting.FileStorage` 只是将调用直接转发给 `FileStorageManager`。由于它未提供 `CanUseFileStorage` 或 `RequestUseFileStorage` 辅助方法，脚本需要直接调用 `WorldPermissions.Request`，并同时申请原始文件读取权限，才能在当前游戏版本中创建文件。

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

处理 `OnWorldPermissionsChanged` 事件，以便用户授权后继续执行原来的操作。用户可以允许文件存储，同时拒绝读取原始文件，因此两个权限标志都要检查。

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## API 参考 [#api-surface]

`FileStorageBindings`（CCK 中的对应类型为 `WasmScripting.FileStorageBindings`）在 `CVR` 导入模块中定义了 11 个宿主函数，这些函数只绑定到世界链接器。每个函数都先以 `(Any, Any, Any)` 执行访问检查，再调用 `FileStorageManager.CheckAPIAccess`。

| 模块端 API（`WasmScripting.FileStorage`） | 宿主导入项 | 行为 |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | 读取整个文件，由宿主在模块内存中为结果分配空间 |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | 读取指定范围，范围越过文件末尾时返回空结果 |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | 整体替换文件内容，写入时检查存储配额 |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | 本应从指定偏移量写入，当前游戏版本会将数据追加到文件末尾（见下文） |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | 只能在同一世界内重命名，目标名称已有对应文件时抛出 `IOException` |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | 列出全部文件名 |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | 当前游戏版本返回文件在磁盘上的字节数，文件头也计入大小 |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | 返回该世界已用的字节数 |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | 返回当前配额 |

文件名在模块与宿主之间以 UTF-8 编码传递（`WasmBindingUtils.ReadString`）。

## 磁盘布局 [#on-disk-layout]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` 写入的每个 `.wasmdata` 文件都采用以下布局。

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

游戏先把数据写入 `{hash}.part.wasmdata`，写入结束后删除旧的 `{hash}.wasmdata`，再将临时文件移到旧文件的位置。即使写入中途抛出异常，游戏仍会删除旧文件并移入临时文件，因此写入失败可能留下内容不完整的文件。

`index.wasmdata` 与其他 `.wasmdata` 文件一样，既占用存储配额，也计入 1000 个文件的上限。当前游戏版本无法通过索引找到文件，读到匹配记录只会结束索引查找，游戏随后会改为扫描目录。如果扫描找到了文件，游戏会从索引停止读取的位置写入一条记录，每条记录占（32 + 文件名长度）× 2 + 2 字节。索引较小时，写入位置在文件末尾，因此索引会增大。一旦索引大于读取缓冲区，或查找因提前遇到匹配项而停止，写入就可能覆盖已有字节。索引因此无法可靠地记录文件名与哈希值的对应关系，其全部大小仍计入存储配额。

## 文件寻址 [#addressing]

脚本传入的是逻辑名称，例如 `"player_stats.bin"` 或 `"session/last-run.json"`。游戏对完整名称取哈希值，磁盘上的文件始终以单个哈希值命名，所以名称中的斜杠不会创建子目录。所有文件共用一个扁平的命名空间，需要分组时可直接用名称区分。

## 存储配额 [#quota]

申请的默认配额为 4 MB（`WorldPermissions` 和 CCK 存根中的 `FileStorageStorageLimit = 4194304`）。世界还没有任何已生效的权限申请时，配额为 0。用户可以在首次授权提示中调整配额，也可以稍后在 CVR 界面中修改，1 KB 到 16 GB 之间共有 46 档可选。

如果一次写入会使 `sum(file sizes) + bufferSize` 超出 `_maxSizeLimit`，`FileStorageManager.CheckCanWrite` 会在遍历目录后拒绝写入并抛出异常。如果已有 1000 个 `.wasmdata` 文件，尝试新建文件也会抛出异常（`MaxFileLimit = 1000`）。`GetTotalCapacity()` 返回当前配额，`GetTotalSize()` 返回已用空间，文件头和索引也计入用量。

## 原始文件 [#raw-files]

第二个权限标志 `FileStorageReadRawFiles` 允许世界读取用户自行放入存储目录的原始文件，也就是并非由该脚本写入的文件。这项读取权限用于用户主动放入目录的大型只读内容包，这些文件不占用存储配额，脚本写入数据时仍要遵守配额限制。

在当前游戏版本中，无论是否获准读取原始文件，`GetFiles` 都会列出 `LocalStorage/` 中所有名称不以 `.wasmdata` 结尾的文件，但按名称读取仍须取得权限。游戏将这类文件视为 `IsUserFile`，不会对其做异或混淆，也不会将其计入配额。对这类文件调用 `DeleteFile` 或 `RenameFile` 时，实际删除或移动的是用户放入的文件。

## 当前游戏版本的行为差异 [#differences-in-the-current-game-build]

游戏中的 `FileStorageManager`（public-scripting 2026-12-08，构建号 27217775，即支持脚本的 2026.4.0 稳定版）仍早于 CCK 4.0.3-Preview.2-WASM 中的实现。编辑器的测试模式用的是 CCK 实现，因此脚本即使在 Play Mode 下能正常保存，进入游戏后仍可能失败。编写脚本时以表中的游戏行为为准。

| 调用条件 | 当前游戏版本 | 编辑器中的 CCK 4.0.3-Preview.2-WASM |
| --- | --- | --- |
| 以尚无对应文件的名称调用 `WriteFile(name, bytes)`，或用 `RenameFile` 将文件改为该名称 | 如果没有 `FileStorageReadRawFiles` 权限，则抛出 `ArgumentNullException` | 创建新文件 |
| 以尚无对应文件的名称调用 `WriteFile(name, bytes, offset)` | 无论是否获准读取原始文件，均抛出异常（`ArgumentNullException` 或 `FileNotFoundException`） | 创建新文件 |
| 以尚无对应文件的名称调用 `ReadFile(name)` 或 `GetFileSize(name)` | 未获准读取原始文件时抛出 `ArgumentNullException`，获准时抛出 `FileNotFoundException` | 返回空文件或 `0` |
| 以尚无对应文件的名称调用 `DeleteFile(name)` | 如果未获准读取原始文件，则抛出 `ArgumentNullException` | 不执行任何操作 |
| 调用 `WriteFile(name, bytes, offset)`，其中 `offset` 大于 0 | 无论偏移量是多少，均保留全部原有内容，并将 `bytes` 追加到末尾 | 先复制文件开头的 `offset` 个字节（超出文件末尾的部分补零），再写入 `bytes`，最后保留原文件剩余的内容 |
| 调用 `ReadFile(name, offset, 0)`，其中 `offset` 大于 0 | 返回空文件 | 从 `offset` 读取至文件末尾 |
| `GetFileSize(name)` | 返回磁盘上的字节数，包含文件头中固定的 129 字节及文件名所占的字节 | 只返回数据长度 |
| `GetFiles()` | 无论是否获准读取原始文件，都会一并列出名称不以 `.wasmdata` 结尾的文件 | 仅在获准读取原始文件时列出用户放入的文件 |
| 在其他调用创建 `LocalStorage/` 之前调用 `GetTotalSize()` | 抛出 `DirectoryNotFoundException` 异常 | 返回 `0` |
| 对用户放入的原始文件调用 `DeleteFile` 或 `RenameFile` | 删除或移动该文件 | 抛出 `UnauthorizedAccessException` 异常 |
| `offset` 或 `length` 为负值 | 不检查负值 | 抛出 `ArgumentOutOfRangeException` 异常 |
| 文件名含有非 ASCII 字符 | 文件可以保存，但保存后无法再找到，因为文件头记录的是字符数，查找时却用 UTF-8 字节数与之比较 | 可正常保存和查找 |
| `index.wasmdata` | 无法通过索引找到文件，但调用成功找到现有文件后会写入索引，可能使索引增大，也可能覆盖已有记录 | 不使用索引 |

在游戏采用新版实现前，一并申请 `FileStorageReadRawFiles` 和 `FileStorageApiAllowed`，并让文件名只包含 ASCII 字符。在调用 `ReadFile`、`GetFileSize` 或 `DeleteFile` 前，先调用 `FileExists` 确认文件是否存在。调用一次 `FileExists` 也会创建 `GetTotalSize` 所需的目录。创建文件前先检查两个权限标志。修改文件内容时，用 `WriteFile(name, bytes)` 重写整个文件，避免按偏移量写入。需要追加数据时，先用 `WriteFile(name, bytes)` 创建文件，等文件存在后再调用 `WriteFile(name, bytes, GetFileSize(name))`。当前游戏版本会将偏移量大于 0 的写入当作追加，因此这种用法可以生效。

## 写入原子性 [#atomicity]

整文件写入会先将数据写到临时文件，但当前游戏版本会在移动临时文件前删除旧文件，即使写入失败也会继续移动。如果存档丢失会造成较大损失，保留一份副本，或在数据中存入一个版本字节。部分写入同样不具备原子性。

## 存储安全性 [#security]

这种存储仅用异或混淆数据，密钥又存放在文件中的固定位置，因此无法提供密码学保护。任何能访问文件系统的人都能读取数据。这项功能适合保存普通状态，凭据、令牌等机密信息应存放在别处。

文件保存在各自的 `{worldId}` 目录中，因此每个世界都有独立的存储配额和命名空间。

## 二进制数据处理 [#working-with-binary-data]

文件只存储不带类型信息的字节数据，序列化格式由脚本自行决定。

| 数据类型 | 序列化格式 |
|------|--------|
| 少量结构化状态 | 使用 JSON，可通过 .NET 的 `System.Text.Json` 处理。 |
| 固定格式的二进制数据 | 用 `BinaryWriter` 写入、用 `BinaryReader` 读取，或用 `MemoryMarshal.AsBytes`。 |
| 基元类型的数组 | 仅用 `MemoryMarshal.AsBytes` 即可快速复用已有数据。 |

## 源码参考 [#source]

| 类型 | 职责 |
|------|------|
| `FileStorageManager` | 定义磁盘上的异或混淆格式，检查存储配额，并将文件数限制为 1000 个、文件名长度限制为 100 个字符。 |
| `FileStorageBindings` | 提供 11 个宿主绑定函数。 |
| `CVRFile` | 封装返回给模块的结果（`byte[] Bytes`、`int Length`）。 |
| `WasmScripting.FileStorage` | 为模块提供适配层。 |

## 相关页面 [#related]

[世界权限](world-permissions.md)介绍了相关权限标志和配额滑动条，[权限](permissions.md)说明了这套 API 为何只向世界脚本开放。[文件存储记事本示例](examples/05-file-storage-notepad.md)演示了如何在同一个脚本中配合使用这些功能。
