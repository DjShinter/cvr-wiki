---
title: "Storage"
description: "全局对象 Storage 为每个内容资源在本地玩家的电脑上保存一个公共 JSON 存储区和一个加密的私有存储区，并提供对其他内容公共存储区的只读访问。"
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "3bd1ad1763e7"
---

脚本可以借助 `Storage` 跨会话保留设置、最高分或世界中的游戏进度等数据。`Storage.Public` 和 `Storage.Private` 是当前 avatar、道具或世界的键值存储区，保存在本地玩家的电脑上，只有内容所有者可以写入。游戏会自行将改动写入磁盘，因此没有需要调用的 `Save()` 方法。

## 存储机制 [#how-storage-works]

每位玩家的电脑各自保存文件，数据不会通过网络共享。存储区按本地用户和单个资源 ID 划分，因此每位玩家都有一份独立的数据。关闭 avatar 或道具的仅限所有者运行开关时，需要注意，其他玩家的 avatar 上运行的脚本读取的是本地玩家为该 avatar 保存的文件，而非佩戴者的文件。

文件位于游戏数据目录下。Windows 上的数据目录为 `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`，其中存储文件位于 `Persistence\<your user id>\<Avatars|Props|Worlds>\<asset id>\` 下。公共存储区对应 `public.json`，私有存储区对应 `private.dat`。脚本可通过 `Storage.Public.Path` 获取完整路径。

| 内容类型 | 单个存储区的容量上限 |
| --- | --- |
| avatar | 100 KiB（102400 字节） |
| 道具 | 100 KiB（102400 字节） |
| 世界 | 4 MiB（4194304 字节） |

容量上限只计算脚本保存的数据，文件头和加密开销均不计入。

### 保存时机 [#saving]

改动暂存在内存中，直到游戏将其写入磁盘。游戏每 5 秒检查一次有无改动，对发生改动的存储区每 30 秒最多写入一次。当最后一个使用该存储区的脚本被移除（道具被删除、avatar 或世界卸载），以及游戏退出时，游戏也会写入文件。如果游戏崩溃，上次写入后的改动将丢失。

### 访问权限 [#who-can-do-what]

| 操作 | 允许条件 |
| --- | --- |
| `Get*`、`HasValue`、`HasData`、`CurrentSize`、`SizeAllowed`、`Path`、`IsEncrypted`（在 `Storage.Public` 上） | 始终允许。 |
| 对任一存储区调用 `Set*` 和 `Clear()` | 本地玩家是内容所有者，即任何世界脚本、本地玩家佩戴的 avatar 或生成的道具上的脚本。 |
| 对 `Storage.Private` 的任何操作，包括读取 | 同样仅限所有者。在其他玩家的 avatar 或道具上，即使只读取 `Storage.Private` 也会报错。 |
| `Storage.GetPublicStorage(...)` | 始终允许。 |

仅限所有者运行开关开启时，avatar 或道具脚本只在所有者客户端运行，因此上述限制只在关闭开关时需要考虑。开关的说明见[上下文与权限](./context-and-permissions)。

## 全局对象 Storage [#storage-global]

| 成员 | 说明 |
| --- | --- |
| `Storage.Public` | [公共存储区](#public-bin)。 |
| `Storage.Private` | [私有存储区](#private-bin)。 |
| `Storage.GetPublicStorage(contentType, assetGuid)` | 其他内容的[只读公共存储区](#read-only-public-bin)。 |

## 存储区成员 [#bin-members]

两个存储区都提供相同的成员。

### 属性 [#properties]

| 名称 | 类型 | 说明 |
| --- | --- | --- |
| `HasData` | `bool` | 是否找到并加载了文件。 |
| `SizeAllowed` | `int` | 此存储区允许的最大字节数（见上表）。 |
| `CurrentSize` | `int` | 游戏上次保存时存储区的数据大小。公共存储区在加载文件时也会设置此值，私有存储区在首次保存前返回 `0`。调用 `Set*` 不会使该值改变。 |
| `Path` | `string` | 文件的完整路径。 |
| `IsEncrypted` | `bool` | 私有存储区为 `true`，公共存储区为 `false`。 |

### 方法 [#methods]

| 名称 | 说明 |
| --- | --- |
| `GetBoolean(string key) : bool?` | 以布尔值形式返回对应值，不存在时返回 `nil`。 |
| `GetNumber(string key) : number?` | 以数值形式返回对应值，不存在时返回 `nil`。 |
| `GetString(string key) : string?` | 以字符串形式返回对应值，不存在时返回 `nil`。 |
| `GetTable(string key) : table?` | 以表形式返回对应值，不存在时返回 `nil`。 |
| `HasValue(string key) : bool` | 指定键是否存在。 |
| `SetBoolean(string key, bool? value) : void` | 设置布尔值，传入 `nil` 则删除该键。 |
| `SetNumber(string key, number? value) : void` | 设置数值，传入 `nil` 则删除该键。 |
| `SetString(string key, string? value) : void` | 设置字符串，传入 `nil` 则删除该键。 |
| `SetTable(string key, table? value) : void` | 保存表的副本，传入 `nil` 则删除该键。 |
| `Clear() : void` | 删除所有键。 |

:::caution
`SetTable` 只保留表（包括嵌套表）中的 `nil`、数值、布尔值、字符串和表，其他类型的值会被直接移除，且不会报错。函数、协程以及向量或 GameObject 等 Lua 用户数据均不会保存。因此，应将 `x`、`y` 和 `z` 分别作为数值保存，而非直接保存 `Vector3`。

如果表在索引 `1` 处存在条目，`SetTable` 只保留列表部分（`[1]`、`[2]` 等，直到第一个缺失的索引），表中的其他键（包括命名键）都会被丢弃。嵌套表遵循相同规则。将列表和命名字段放在不同的表中，例如 `{ items = {1, 2, 3}, count = 3 }`。
:::

`SetTable` 保存的是副本，因此之后修改原表不会改变已存入的数据。修改后需再次调用 `SetTable`。

## 公共存储区 [#public-bin]

`Storage.Public` 以明文 JSON 格式保存，适合存放用户可能需要手动修改的设置，以及需要供其他内容读取的数据。

## 私有存储区 [#private-bin]

`Storage.Private` 以加密的二进制格式保存，适合存放希望避免用户随意修改的状态，如分数或进度。由于数据仍保存在用户的电脑上，无法保证数据不被篡改（见[安全指南](../security#persistence)）。

## 只读公共存储区 [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` 以只读方式打开其他资源的公共存储区。例如，道具可以读取某个世界为同一玩家保存的设置。返回的存储区只提供 `HasData`、`HasValue` 和 `Get*` 方法。如果文件不存在，`HasData` 为 `false`。传入无效 GUID 字符串会报错并停止脚本，因此不要直接传入用户输入。

由于 `contentType` 的值属于 `CVR.CVRContentType`，需要先加载 `CVR` 模块。

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

可用值为 `CVR.CVRContentType.Avatar`、`CVR.CVRContentType.Spawnable` 和 `CVR.CVRContentType.World`。

## 保存故障 [#when-saving-goes-wrong]

保存出现问题时，游戏只会将错误写入 `Player.log`，脚本本身不会收到错误。如果游戏尝试保存时存储区超过容量上限，就会跳过本次保存，磁盘上的文件保留原有内容，日志则新增一行以 `Failed to save the persistence file` 开头的消息。`CurrentSize` 仅在游戏保存存储区时才会随之更新，因此无法实时反映改动。保存失败后，该值仍为上次成功保存时的大小，游戏也不会重试，直到存储区再次发生改动。应在脚本中限制持续增长的列表，例如设置条目数上限。

如果内容加载时无法读取文件，游戏会以空存储区启动，将损坏的文件保留在同一目录下，文件名末尾添加 `.broken.load`，并记录 `Failed to load the persistence file ... The file has been Reset...`。脚本读取到的 `HasData` 为 `false`，与首次运行时相同。

## 测试 [#testing]

如果需要重新测试首次运行的情况，在内容未加载时删除 `Persistence` 下该资源的文件夹，例如先关闭游戏再删除。否则，游戏会在卸载内容时重新写入尚未保存的改动。用文本编辑器打开 `public.json`，即可快速检查脚本保存了哪些数据。

完整脚本见[持久化存储示例](../examples/persistence)。
