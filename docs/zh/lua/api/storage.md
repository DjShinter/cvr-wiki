---
title: "Storage"
description: "全局对象 Storage 为每个内容资源在本地玩家的电脑上保存公共 JSON 存储区和加密的私有存储区，也可用来以只读方式访问其他内容的公共存储区。"
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

脚本可通过 `Storage` 跨会话保留数据。`Storage.Public` 和 `Storage.Private` 分别是当前 avatar、道具或世界的公共和私有键值存储区，均保存在本地玩家的电脑上，只有内容所有者有写入权限。游戏会自动将改动写入磁盘，因此 API 未提供 `Save()` 方法。

## 存储机制 [#how-storage-works]

各客户端分别保存存储文件。每个存储区按本地用户和资源 ID 区分，因此同一个资源的数据在每位玩家的电脑上各有一份。即使脚本来自其他玩家佩戴的 avatar，它读取的也是本地玩家为该 avatar 保存的文件。

存储文件位于游戏持久化数据目录下的 `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/` 中，其中 `public.json` 对应公共存储区，`private.dat` 对应私有存储区。

| 内容类型 | 单个存储区的容量上限 |
| --- | --- |
| avatar | 100 KiB（102400 字节） |
| 道具 | 100 KiB（102400 字节） |
| 世界 | 4 MiB（4194304 字节） |

容量上限只计算保存的数据本身，文件头和加密开销均不占用额度。

### 保存时机 [#saving]

改动会先留在内存中。游戏每 5 秒检查一次是否有改动待写入，同一存储区有改动时，每 30 秒最多写入磁盘一次。当使用该存储区的最后一个脚本结束运行，或游戏退出时，游戏也会保存改动。

### 访问权限 [#who-can-do-what]

| 操作 | 允许条件 |
| --- | --- |
| `Get*`、`HasValue`、`CurrentSize`、`IsEncrypted` | 访问不受限制。 |
| `Set*`、`Clear()` | 要求脚本的所有者上下文为本地。任何世界脚本都满足此条件，avatar 和道具脚本则分别要求本地玩家为佩戴者或生成者。 |
| `Storage.Private` | 访问条件与写入相同，因此其他玩家的 avatar 或道具上的脚本尝试访问私有存储区时会抛出异常。 |
| `HasData`、`Path`、`SizeAllowed`、`GetPublicStorage` | 存储对象属于脚本所在的内容。 |

## 全局对象 Storage [#storage-global]

| 成员 | 说明 |
| --- | --- |
| `Storage.Public` | 当前内容的[公共存储区](#public-bin)。 |
| `Storage.Private` | 当前内容的[私有存储区](#private-bin)。 |
| `Storage.GetPublicStorage(contentType, assetGuid)` | 获取其他内容的[只读公共存储区](#read-only-public-bin)。 |

## 存储区成员 [#bin-members]

公共和私有存储区提供相同的成员。

### 属性 [#properties]

| 名称 | 类型 | 说明 |
| --- | --- | --- |
| `HasData` | `bool` | 是否找到了文件并完成加载。 |
| `SizeAllowed` | `int` | 该存储区允许存放的最大字节数，见上方容量表。 |
| `CurrentSize` | `int` | 已占用的字节数。 |
| `Path` | `string` | 存储文件的完整路径。 |
| `IsEncrypted` | `bool` | 私有存储区返回 `true`，公共存储区返回 `false`。 |

### 方法 [#methods]

| 名称 | 说明 |
| --- | --- |
| `GetBoolean(string key) : bool?` | 读取指定键的布尔值，键不存在时返回 `nil`。 |
| `GetNumber(string key) : number?` | 读取指定键的数值，键不存在时返回 `nil`。 |
| `GetString(string key) : string?` | 读取指定键的字符串，键不存在时返回 `nil`。 |
| `GetTable(string key) : table?` | 读取指定键对应的表，键不存在时返回 `nil`。 |
| `HasValue(string key) : bool` | 判断指定键是否存在。 |
| `SetBoolean(string key, bool? value) : void` | 将布尔值写入指定键，传入 `nil` 则删除该键。 |
| `SetNumber(string key, number? value) : void` | 将数值写入指定键，传入 `nil` 则删除该键。 |
| `SetString(string key, string? value) : void` | 将字符串写入指定键，传入 `nil` 则删除该键。 |
| `SetTable(string key, table? value) : void` | 将表写入指定键，传入 `nil` 则删除该键。 |
| `Clear() : void` | 清空存储区中的所有键。 |

:::caution
保存表时，`SetTable` 只保留 `nil`、数值、布尔值、字符串和表。表中其他类型的值会被直接丢弃，且不会报错，嵌套表也按同样的规则处理。因此，函数、协程和 Lua 用户数据均不会写入存储区。
:::

## 公共存储区 [#public-bin]

`Storage.Public` 以明文 JSON 保存，适合存放用户可能需要手动修改的设置，也可存放供其他内容读取的数据。

## 私有存储区 [#private-bin]

`Storage.Private` 采用加密的二进制格式，适合保存不宜由用户随意改动的状态，例如分数或进度。文件仍然保存在用户的电脑上，因此无法保证数据不被篡改。详情见[安全指南](../security#persistence)。

## 只读公共存储区 [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` 以只读方式打开其他资源的公共存储区，返回的对象只提供 `HasData`、`HasValue` 和 `Get*`。如果文件不存在，`HasData` 就为 `false`。如果传入的 GUID 字符串无效，调用会抛出异常。

`contentType` 接受 `CVR.CVRContentType` 的值，因此需要先加载 `CVR` 模块。

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

内容类型可取 `CVR.CVRContentType.Avatar`、`CVR.CVRContentType.Spawnable` 或 `CVR.CVRContentType.World`。

完整用法见[持久化存储示例](../examples/persistence)中的脚本。
