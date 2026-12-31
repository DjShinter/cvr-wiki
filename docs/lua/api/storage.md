---
title: "Storage"
description: "The Storage global: a public JSON bin and an encrypted private bin per piece of content, stored on the local player's computer, plus read-only access to other content's public bins."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
---

`Storage` lets a script remember things between sessions, such as settings, a high score or progress through a world. `Storage.Public` and `Storage.Private` are key/value bins saved on the local player's computer for this avatar, prop or world, and only the content's owner can write to them. You never call `Save()` (there isn't one), because the game writes changes to disk on its own.

## How storage works

Each player's computer keeps its own files, and nothing is shared over the network. A bin belongs to the local user and to one asset ID, so every player has their own copy of your data. Keep that in mind for avatars and props whose run toggle is off: a script on someone else's avatar reads the local player's file for that avatar, not the wearer's.

The files live under the game's data folder, `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` on Windows, in `Persistence\<your user id>\<Avatars|Props|Worlds>\<asset id>\`. The public bin is `public.json` and the private bin is `private.dat`. `Storage.Public.Path` gives you the full path from a script.

| Content | Size limit per bin |
| --- | --- |
| Avatar | 100 KiB (102400 bytes) |
| Prop | 100 KiB (102400 bytes) |
| World | 4 MiB (4194304 bytes) |

Only your data counts toward the limit. Headers and encryption overhead don't.

### Saving

Changes stay in memory until the game writes them out. It checks for changes every 5 seconds and writes a changed bin at most once every 30 seconds. It also writes when the last script using a bin goes away (the prop is deleted, the avatar or world unloads) and when the game quits. If the game crashes, changes made since the last write are lost.

### Who can do what

| Operation | Allowed when |
| --- | --- |
| `Get*`, `HasValue`, `HasData`, `CurrentSize`, `SizeAllowed`, `Path`, `IsEncrypted` on `Storage.Public` | Always. |
| `Set*` and `Clear()` on either bin | The local player owns the content: any world script, your own avatar, your own prop. |
| Anything on `Storage.Private`, including reading | The same: only the owner. On someone else's avatar or prop, even reading `Storage.Private` raises an error. |
| `Storage.GetPublicStorage(...)` | Always. |

With the run toggle on, only the owner runs an avatar or prop script, so these rules only bite when you turn it off. [Context & Permissions](./context-and-permissions) explains the toggle.

## Storage global

| Member | Description |
| --- | --- |
| `Storage.Public` | The [public bin](#public-bin). |
| `Storage.Private` | The [private bin](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | A [read-only public bin](#read-only-public-bin) of other content. |

## Bin members

Both bins have the same members.

### Properties

| Name | Type | Description |
| --- | --- | --- |
| `HasData` | `bool` | Whether a file was found and loaded. |
| `SizeAllowed` | `int` | Bytes allowed for this bin (see the table above). |
| `CurrentSize` | `int` | Size of the bin's data when the game last saved it. The public bin also sets it when its file loads; the private bin reads `0` until its first save. It doesn't change when you call `Set*`. |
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
| `SetTable(string key, table? value) : void` | Stores a copy of the table, or removes the key with `nil`. |
| `Clear() : void` | Removes every key. |

:::caution
`SetTable` silently strips any value in the table (or in nested tables) that is not `nil`, a number, a boolean, a string or a table. Functions, coroutines and userdata such as vectors or GameObjects are not saved, so store `x`, `y` and `z` as numbers instead of a `Vector3`.

If a table has an entry at index `1`, `SetTable` keeps only its list part (`[1]`, `[2]` and so on, up to the first gap) and drops every other key in that table, named ones included. Nested tables follow the same rule. Keep lists and named fields in separate tables, for example `{ items = {1, 2, 3}, count = 3 }`.
:::

`SetTable` stores a copy, so changing your table afterwards doesn't change what is saved. Call `SetTable` again after you change it.

## Public bin

`Storage.Public` is stored as clear-text JSON. It is the right place for settings the user may want to edit by hand and for data you want other content to read.

## Private bin

`Storage.Private` is encrypted binary, meant for state you don't want the user to edit casually, such as scores or progress. It still sits on the user's computer, so don't treat it as tamper-proof (see [Security](../security#persistence)).

## Read-only public bin

`Storage.GetPublicStorage(contentType, assetGuid)` opens another asset's public bin for reading, for example so a prop can read settings a world saved for the same player. The bin it returns only has `HasData`, `HasValue` and the `Get*` methods. If the file does not exist, `HasData` is `false`. A string that is not a valid GUID raises an error and stops the script, so don't pass user input straight through.

Since `contentType` is a `CVR.CVRContentType` value, load the `CVR` module first:

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

The values are `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` and `CVR.CVRContentType.World`.

## When saving goes wrong

The game never raises an error in your script for a save problem; it writes to `Player.log` instead. If a bin is larger than its limit when the game tries to save it, the save is skipped, the file on disk keeps its previous contents, and the log gets a line starting with `Failed to save the persistence file`. `CurrentSize` only changes when the game saves the bin, so it trails your changes, and after a failed save it keeps the last good size; the game also doesn't try again until you change the bin. Keep growing lists bounded yourself, for example by capping the number of entries.

If a file can't be read when the content loads, the game starts that bin empty, keeps the damaged file next to it with `.broken.load` added to the name, and logs `Failed to load the persistence file ... The file has been Reset...`. Your script sees `HasData` as `false`, the same as on a first run.

## Testing

To test a first run again, delete your asset's folder under `Persistence` while the content is not loaded, for example with the game closed; otherwise the game writes any unsaved changes back when the content unloads. Opening `public.json` in a text editor is the quickest way to check what your script saved.

For a complete script, see the [Persistence example](../examples/persistence).
