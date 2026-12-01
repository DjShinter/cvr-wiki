---
title: "Storage"
description: "The Storage global: a public JSON bin and an encrypted private bin per piece of content, stored on the local player's computer, plus read-only access to other content's public bins."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
---

TL;DR: `Storage.Public` and `Storage.Private` are key/value bins saved on the local player's computer for this avatar, prop or world. Only the content's owner can write. There is no `Save()` call: the game writes changes to disk automatically.

## How storage works

Each client keeps its own files. A bin belongs to the local user and to one asset ID, so every player has their own copy of your data, and a script on someone else's avatar reads the local player's file for that avatar, not the wearer's.

Files live under the game's persistent data folder in `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`. The public bin is `public.json`; the private bin is `private.dat`.

| Content | Size limit per bin |
| --- | --- |
| Avatar | 100 KiB (102400 bytes) |
| Prop | 100 KiB (102400 bytes) |
| World | 4 MiB (4194304 bytes) |

The limits count your data only, not headers or encryption overhead.

### Saving

Changes are kept in memory and flushed by the game: it checks for pending writes every 5 seconds and writes a changed bin at most once every 30 seconds. It also saves when the last script using a bin goes away and when the game quits.

### Who can do what

| Operation | Allowed when |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Always. |
| `Set*`, `Clear()` | The script's owner is local (any world script, your own avatar, your own prop). |
| `Storage.Private` | Same as writes: reading the private bin from someone else's avatar or prop throws. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | The storage object belongs to the script's own content. |

## Storage global

| Member | Description |
| --- | --- |
| `Storage.Public` | The [public bin](#public-bin). |
| `Storage.Private` | The [private bin](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | A [read-only public bin](#read-only-public-bin) of other content. |

## Bin members

The public and private bins have the same members.

### Properties

| Name | Type | Description |
| --- | --- | --- |
| `HasData` | `bool` | A file was found and loaded. |
| `SizeAllowed` | `int` | Bytes allowed for this bin (see the table above). |
| `CurrentSize` | `int` | Bytes currently used. |
| `Path` | `string` | Full path of the file. |
| `IsEncrypted` | `bool` | `true` for the private bin, `false` for the public bin. |

### Methods

| Name | Description |
| --- | --- |
| `GetBoolean(string key) : bool?` | The value as a boolean, or `nil` if missing. |
| `GetNumber(string key) : number?` | The value as a number, or `nil` if missing. |
| `GetString(string key) : string?` | The value as a string, or `nil` if missing. |
| `GetTable(string key) : table?` | The value as a table, or `nil` if missing. |
| `HasValue(string key) : bool` | Whether the key is present. |
| `SetBoolean(string key, bool? value) : void` | Sets a boolean, or removes the key with `nil`. |
| `SetNumber(string key, number? value) : void` | Sets a number, or removes the key with `nil`. |
| `SetString(string key, string? value) : void` | Sets a string, or removes the key with `nil`. |
| `SetTable(string key, table? value) : void` | Sets a table, or removes the key with `nil`. |
| `Clear() : void` | Removes every key. |

:::caution
`SetTable` silently strips any value in the table (or nested tables) that is not `nil`, a number, a boolean, a string or a table. Functions, coroutines and userdata are not saved.
:::

## Public bin

`Storage.Public` is stored as clear-text JSON. Use it for settings the user may want to edit by hand, and for data you want other content to read.

## Private bin

`Storage.Private` is encrypted binary. Use it for state you don't want the user to edit casually, such as scores or progress. It is still on the user's computer, so don't treat it as tamper-proof (see [Security](../security#persistence)).

## Read-only public bin

`Storage.GetPublicStorage(contentType, assetGuid)` opens another asset's public bin for reading. It only has `HasData`, `HasValue` and the `Get*` methods. If the file does not exist, `HasData` is `false`. An invalid GUID string raises an error.

`contentType` is a `CVR.CVRContentType` value, so load the `CVR` module first:

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

The values are `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` and `CVR.CVRContentType.World`.

See the [Persistence example](../examples/persistence) for a complete script.
