---
title: File Storage
description: Save data from a world script that survives between visits, with the API, the quota and what happens when it is full, file name rules, the current game build's quirks, and where the files are for testing.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
---

`FileStorage` lets a world script save files on the player's computer and read them back on a later visit, for save games, settings or high scores. It works only in world scripts, only after the player has allowed it, and only within the quota they chose. Files stay on each player's own machine: every player has their own copy, and nothing is shared or synced, so send anything other players need with [Networking](networking.md).

## Before you can use it

The script must be a world script. In a prop or avatar every `FileStorage` call compiles and quietly does nothing: `FileExists` returns `false`, `ReadFile` returns an empty file, `GetFiles` an empty array, the size calls 0, and writes are dropped, all without an exception.

The player must also have allowed File Storage. Until they have, every call except `GetTotalCapacity()` throws, with a message that starts `File Storage API is currently not permitted.` Ask with `WorldPermissions.Request` and start using storage when `OnWorldPermissionsChanged` reports `FileStorageApiAllowed`; [World Permissions](world-permissions.md) covers the prompt, partial answers and testing it.

In the current game build, ask for `FileStorageReadRawFiles` as well. Without it, a file that does not exist yet cannot be created: the first `WriteFile` of a new name throws `ArgumentNullException`. Reading and overwriting files that already exist works with `FileStorageApiAllowed` alone. [Differences in the current game build](#differences-in-the-current-game-build) has the details.

## API

Everything is static on `WasmScripting.FileStorage`. File names are strings and contents are bytes; you pick the format.

| Member | What it does in the current game build |
| --- | --- |
| `CVRFile ReadFile(string fileName)` | Reads the whole file. Throws when the name has no file, so call `FileExists` first. |
| `CVRFile ReadFile(string fileName, int offset, int length)` | Reads `length` bytes from `offset`. Returns an empty file when the range runs past the end, and also when `length` is 0 and `offset` is above 0. |
| `void WriteFile(string fileName, Span<byte> bytes)` | Replaces the file with `bytes`, or creates it. |
| `void WriteFile(string fileName, Span<byte> bytes, int offset)` | Meant to write at an offset. With `offset` 0 it overwrites the start of the file and keeps the rest; with any `offset` above 0 it appends `bytes` to the end. Throws when the name has no file yet. |
| `void DeleteFile(string fileName)` | Meant to delete the file. For a file your script saved, the current game build throws `IOException` ("The process cannot access the file ... because it is being used by another process", since the game still has the file open from looking the name up) and the file stays. With Read User Files granted it does delete a file the player put in the folder. |
| `void RenameFile(string oldFileName, string newFileName)` | Does nothing when the old name has no file. Throws `IOException` with "Target file already exists." when the new name is taken. For a saved file it writes the copy under the new name (which needs Read User Files in this build) and then throws `IOException` while removing the old one, so both names exist afterwards. |
| `bool FileExists(string fileName)` | Returns `false` instead of throwing when the name has no file, so call it before `ReadFile`, `GetFileSize` or `DeleteFile`. Names the [file name rules](#file-names) refuse (ending in `.wasmdata`, or nothing left after removing characters) still throw. |
| `string[] GetFiles()` | The names of all saved files, plus every file the player put in the folder. |
| `int GetFileSize(string fileName)` | The size on disk: your data plus a header of 129 bytes and the name. |
| `long GetTotalSize()` | Bytes the world uses, the same way the quota counts them. Throws `DirectoryNotFoundException` until another call has created the world's folder; any `FileExists` call does that. |
| `long GetTotalCapacity()` | The quota in bytes. Works without the permission and returns 0 for a world the player has never answered. |

`CVRFile` has two members, `Bytes` and `int Length`. In the game `Bytes` is a `Span<byte>` that points at memory belonging to the `CVRFile`, freed once that object is collected, so copy it with `file.Bytes.ToArray()` when you need the data for longer than a quick read. The CCK copy that Unity compiles your scripts against declares `Bytes` as a `byte[]`, so add `using System.Linq;` to make that line compile in both.

The exception types on this page are the ones the game names in the log. Your script catches them as `Exception`, and `e.GetBaseException().Message` gives you the game's message ([Compiler Errors and Debugging](errors-and-debugging.md#exceptions-in-your-script) explains why), so wrap storage code in `try`/`catch`.

## The quota

The quota is the `FileStorageStorageLimit` the player saved for the world: the slider value in their answer, 4 MB if they kept your request's default, and 0 if they never answered. `GetTotalCapacity()` returns it and `GetTotalSize()` returns what is used.

Every saved file counts with its size on disk, which is your data plus 129 bytes plus the length of its name. The folder also holds `index.wasmdata`, a file the game writes to on its own whenever a call finds an existing file; it is never used to find your files, but it counts against the quota too. Files the player put in the folder themselves do not count.

| Limit | What happens |
| --- | --- |
| Quota | A write that would take the total over the quota throws before anything is written, so the old file stays as it was. The message is "The directory size limit was reach. Writing of files that crosses this limit is not allowed. Delete or overwrite files to write more". Overwriting a file only counts the difference, and the check counts the bytes you write but not the new file's header, so the folder can end up a header's worth over. |
| 1000 files | Creating a new file when the folder already holds 1000 saved files throws "The max file limit was reached. Creating more files are not allowed. Delete other files to create more". The game's index file is one of the 1000. `DeleteFile` cannot remove a saved file in the current game build, so reuse names instead of creating new ones. |
| A lowered quota | If the player lowers the quota below what is already used, the files stay and can still be read, but a write only succeeds when the total after it fits the quota. `DeleteFile` cannot remove a saved file in the current game build, so the script can only get back under by overwriting a file with less data, and that write has to bring the total within the quota by itself (an overwrite counts only the difference). |

To get more room, ask again with a larger `FileStorageStorageLimit` (one of the slider's steps), or point the player at the world's Permissions page in the main menu, where they can raise it themselves.

## File names

You address files by name, and the game turns each name into a file named after a hash of it. That makes storage one flat set of names with no folders, so put any grouping into the name itself, like `slot1-progress.bin`.

| Rule | Effect |
| --- | --- |
| Characters Windows does not allow in file names (`\ / : * ? " < > \|` and control characters) are removed, and spaces at the start and end are trimmed | `saves/slot1.bin` and `savesslot1.bin` are the same file. A name with nothing left throws `ArgumentException` with "Given file name is not valid". |
| Names ending in `.wasmdata` are refused | They throw `UnauthorizedAccessException` with "Accessing raw contents of internal files is not allowed." |
| Use ASCII only | A name with other characters is saved but never found again in the current game build: `FileExists` says `false`, the file still counts against the quota, and `GetFiles` returns a mangled name for it. |
| Keep names to 100 characters or fewer | Longer names are cut to 101 characters, and once a file with a 101 character name exists, `GetFiles` throws. |
| Names are case sensitive | `Save.bin` and `save.bin` are two files. |

## Reading the player's own files

With `FileStorageReadRawFiles` (Read User Files in the prompt), `ReadFile` also finds files the player copied into the world's `LocalStorage` folder, by their file name, and returns them as they are on disk. They do not count against the quota. This is how a world can load content the player supplies, like the ROMs of an emulator. A saved file with the same name takes priority over the player's file.

`GetFiles` lists the player's files whether or not they allowed Read User Files; only reading them needs it. The prompt tells players that worlds cannot modify these files, but in the current game build, with Read User Files granted, `DeleteFile` on such a name deletes the player's file, so leave them alone. `RenameFile` on one saves a copy under the new name, then throws and leaves the player's file in place. A `WriteFile` to the same name creates a saved file that hides the player's file from then on.

## Differences in the current game build

The game's storage code in public-scripting build 27800895 is older than the copy in CCK 4.0.3-Preview.2-WASM, and test mode in the Unity editor runs the CCK's copy. A script that saves fine in the editor can still fail in the game, so write for the game column.

| Call | Current game build | CCK 4.0.3-Preview.2-WASM in the editor |
| --- | --- | --- |
| `WriteFile(name, bytes)` or `RenameFile` to a name with no file | Throws `ArgumentNullException` unless `FileStorageReadRawFiles` is granted | Creates the file |
| `WriteFile(name, bytes, offset)` to a name with no file | Throws, with or without raw files (`ArgumentNullException` or `FileNotFoundException`) | Creates the file |
| `ReadFile(name)` or `GetFileSize(name)` for a name with no file | Throws (`ArgumentNullException` without raw files, `FileNotFoundException` with them) | Returns an empty file or `0` |
| `DeleteFile(name)` for a name with no file | Throws `ArgumentNullException` unless raw files are granted | Does nothing |
| `DeleteFile` on a saved file | Throws `IOException`; the file stays | Deletes it |
| `RenameFile` on a saved file | Writes the new name, then throws `IOException`; both names remain | Renames it |
| `WriteFile(name, bytes, offset)` with `offset` above 0 | Keeps the whole old content and appends `bytes`, whatever the offset | Copies the first `offset` bytes (zero-padded past the end), writes `bytes`, then keeps the rest of the old content |
| `ReadFile(name, offset, 0)` with `offset` above 0 | Returns an empty file | Reads from `offset` to the end |
| `GetFileSize(name)` | Size on disk, including the 129-byte header plus the name | Data length only |
| `GetFiles()` | Also lists every file the player put in the folder, with or without raw files | Lists the player's files only with raw files granted |
| `GetTotalSize()` before any other call created the folder | Throws `DirectoryNotFoundException` | Returns `0` |
| `DeleteFile` on a player's file | Deletes it | Throws `UnauthorizedAccessException` |
| `RenameFile` on a player's file | Saves a copy under the new name, then throws `IOException`; the player's file stays | Throws `UnauthorizedAccessException` |
| Negative `offset` or `length` | Not checked | Throws `ArgumentOutOfRangeException` |
| Names with characters outside ASCII | Saved, but never found again | Work |
| `index.wasmdata` | Never used to find a file, but written to by calls that find an existing file, and counted against the quota | Not used |

Until a game build picks up the newer code, request `FileStorageReadRawFiles` with `FileStorageApiAllowed`, keep file names short and ASCII, call `FileExists` before `ReadFile`, `GetFileSize` or `DeleteFile` (one `FileExists` call also creates the folder that `GetTotalSize` needs), check both flags before creating a file, and rewrite a whole file with `WriteFile(name, bytes)` instead of patching it at an offset. To append, create the file with `WriteFile(name, bytes)` and only use `WriteFile(name, bytes, GetFileSize(name))` once it exists; that works in the game build because any offset above 0 appends.

## Saving safely

A full write goes to a temporary file that then replaces the old one. In the current game build the old file is deleted first, and the replacement happens even when the write failed partway (for example on a full disk), so a failed write can leave a short file behind. A failed quota check is not a problem; it throws before anything is touched. If losing a save would hurt, keep two copies and write them in turn, as the example below does, and put a version number in the data so a damaged or outdated file is recognised.

The game masks each file with a random key stored in the same file. The prompt calls that encrypted, but it only hides the data from a casual look: anyone can read or edit their own saves. Keep secrets out of storage, and check every value you load, because a player can change it.

## Example

This world script keeps two save slots, writes them in turn and loads the newest one that reads back cleanly. Call `Save` from a button or from your own code after a change.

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

[BufferWriter and BufferReader](api/buffer-reader-writer.md) are a convenient way to pack the bytes, as here. The [File-Storage Notepad](examples/05-file-storage-notepad.md) example saves text, and [World Permissions](world-permissions.md#complete-example) has a settings save that keeps working when the player refuses storage.

## Where the files are

Each world gets its own folder, so a different world has its own quota and its own names.

| System | Folder |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` |
| Linux with Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/LocalStorage/` inside the Steam library that holds the game |

The Open Storage Folder button on the world's permissions page opens it. Saved files are named `<hash>.wasmdata`, so you cannot tell them apart by name, and a file the player drops in keeps its own name. A Build & Test session uses its own world ID, separate from the published world. To start from a clean slate while testing, leave the world, delete the `LocalStorage` folder and load the world again; delete `WasmPermissions.json` next to it as well to get the permission prompt back.

## Related

[World Permissions](world-permissions.md) covers asking for storage and the quota, [Limits](limits.md) lists every limit in one place, and [Permissions](permissions.md) explains what a script may touch outside storage.
