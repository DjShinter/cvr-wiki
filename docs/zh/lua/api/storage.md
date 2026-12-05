---
title: "Storage"
description: "全局对象 Storage 为每个内容资源提供保存在本地玩家电脑上的公共 JSON 存储区和加密的私有存储区，也能以只读方式访问其他内容的公共存储区。"
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

`Storage` 让脚本在多次运行之间保留数据。`Storage.Public` 和 `Storage.Private` 是当前角色、道具或世界的键值存储区，保存在本地玩家的电脑上，只有内容的所有者能写入。游戏会自动将改动写入磁盘，因此 API 没有 `Save()` 方法。

## 存储机制

每个客户端都保留自己的文件。每个存储区对应本地用户和一个资源 ID，因此每位玩家都有自己的数据副本。写角色脚本时要留意这一点：即使角色是别人佩戴的，脚本读取的也是本地玩家为该角色保存的文件。

这些文件位于游戏的持久化数据目录下的 `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`。公共存储区保存在 `public.json`，私有存储区保存在 `private.dat`。

| 内容 | 每个存储区的容量上限 |
| --- | --- |
| 角色 | 100 KiB（102400 字节） |
| 道具 | 100 KiB（102400 字节） |
| 世界 | 4 MiB（4194304 字节） |

上限只计算你保存的数据，文件头和加密开销不计入其中。

### 保存

改动会先留在内存中，直到游戏将其写入磁盘。游戏每 5 秒检查一次是否有待写入的改动，同一个有改动的存储区每 30 秒最多写入一次。最后一个使用该存储区的脚本结束时，以及游戏退出时，游戏也会保存。

### 访问权限

| 操作 | 允许条件 |
| --- | --- |
| `Get*`、`HasValue`、`CurrentSize`、`IsEncrypted` | 始终允许。 |
| `Set*`、`Clear()` | 脚本的所有者为本地玩家，包括任何世界脚本、你佩戴的角色和你生成的道具。 |
| `Storage.Private` | 条件与写入相同。从其他玩家的角色或道具脚本中读取私有存储区时会抛出异常。 |
| `HasData`、`Path`、`SizeAllowed`、`GetPublicStorage` | 存储对象属于脚本自身的内容。 |

## 全局对象 Storage

| 成员 | 说明 |
| --- | --- |
| `Storage.Public` | [公共存储区](#public-bin)。 |
| `Storage.Private` | [私有存储区](#private-bin)。 |
| `Storage.GetPublicStorage(contentType, assetGuid)` | 其他内容的[只读公共存储区](#read-only-public-bin)。 |

## 存储区成员 [#bin-members]

两个存储区的成员相同。

### 属性

| 名称 | 类型 | 说明 |
| --- | --- | --- |
| `HasData` | `bool` | 是否已找到并加载文件。 |
| `SizeAllowed` | `int` | 存储区允许使用的字节数，见上表。 |
| `CurrentSize` | `int` | 当前使用的字节数。 |
| `Path` | `string` | 文件的完整路径。 |
| `IsEncrypted` | `bool` | 私有存储区为 `true`，公共存储区为 `false`。 |

### 方法

| 名称 | 说明 |
| --- | --- |
| `GetBoolean(string key) : bool?` | 以布尔值读取，键不存在时返回 `nil`。 |
| `GetNumber(string key) : number?` | 以数值读取，键不存在时返回 `nil`。 |
| `GetString(string key) : string?` | 以字符串读取，键不存在时返回 `nil`。 |
| `GetTable(string key) : table?` | 以表读取，键不存在时返回 `nil`。 |
| `HasValue(string key) : bool` | 指定的键是否存在。 |
| `SetBoolean(string key, bool? value) : void` | 写入布尔值，传入 `nil` 则删除该键。 |
| `SetNumber(string key, number? value) : void` | 写入数值，传入 `nil` 则删除该键。 |
| `SetString(string key, string? value) : void` | 写入字符串，传入 `nil` 则删除该键。 |
| `SetTable(string key, table? value) : void` | 写入表，传入 `nil` 则删除该键。 |
| `Clear() : void` | 删除所有键。 |

:::caution
`SetTable` 只接受 `nil`、数值、布尔值、字符串和表。表及其嵌套表中的其他值会被直接丢弃，也不会报错。函数、协程和 userdata 都不会保存。
:::

## 公共存储区 [#public-bin]

`Storage.Public` 以明文 JSON 保存。你可以用它存放用户可能想手动修改的设置，以及需要让其他内容读取的数据。

## 私有存储区 [#private-bin]

`Storage.Private` 以加密的二进制格式保存，适合存放分数、进度等你不希望用户随手修改的状态。文件仍在用户的电脑上，别把加密当成防篡改措施。详情见[安全指南](../security#persistence)。

## 只读公共存储区 [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` 以只读方式打开其他资源的公共存储区。返回的存储区只提供 `HasData`、`HasValue` 和 `Get*` 方法。如果文件不存在，`HasData` 为 `false`。传入无效的 GUID 字符串会抛出异常。

`contentType` 是 `CVR.CVRContentType` 的值，因此请先加载 `CVR` 模块。

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

可用值为 `CVR.CVRContentType.Avatar`、`CVR.CVRContentType.Spawnable` 和 `CVR.CVRContentType.World`。

完整脚本见[持久化存储示例](../examples/persistence)。
