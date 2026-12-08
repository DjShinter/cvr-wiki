---
title: File Storage
description: How CVR world scripts save files that persist between sessions, how they are stored on disk, how the user-approved quota works, and where the current game build misbehaves.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
---

World scripts can save data that survives between sessions; props and avatars cannot. Files go into a per-world folder, `ChilloutVR/WorldData/{worldId}/LocalStorage/` under the local application data folder, each one XOR-masked with a random 128-byte key. You address files by name and they are stored under a hash, so in practice it works like a key-value store. The quota comes from the world permissions and is 4 MB unless the request asks for more.

## Prerequisites

The script must be a world script. `FileStorage` functions exist only in the world linker, so in a prop or avatar every call is an empty stub that returns a default value.

The user must also have approved the world permission `FileStorageApiAllowed`; until then every call throws `WasmAccessDeniedException` with "File Storage API is currently not permitted." (see [World Permissions](world-permissions.md)). Everything you write has to fit under the approved `FileStorageStorageLimit`.

In the current game build you also need `FileStorageReadRawFiles` to create a file. Without it, the lookup for a name that has no file yet comes back empty, and the first `WriteFile` of that name throws `ArgumentNullException`. [Differences in the current game build](#differences-in-the-current-game-build) has the details.

## Permission request

In the current CCK stub, `WasmScripting.FileStorage` is a thin wrapper that forwards every call straight to `FileStorageManager`. It has no `CanUseFileStorage` or `RequestUseFileStorage` helpers, so you call `WorldPermissions.Request` yourself. Ask for raw file reads too, so that new files can be created in the current game build.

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

Then handle `OnWorldPermissionsChanged` to pick up where you left off once the user accepts. The user can grant storage and still deny raw reads, so check both flags.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## API surface

`FileStorageBindings` (the CCK copy is `WasmScripting.FileStorageBindings`) defines eleven host functions in the `CVR` import module, bound only into the world linker. Each one checks access with `(Any, Any, Any)` and then calls `FileStorageManager.CheckAPIAccess`.

| Guest API (`WasmScripting.FileStorage`) | Host import | Notes |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | whole file; host allocates the result in guest memory |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | a range; empty if it runs past the end |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | replaces the file; quota enforced |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | meant to write at an offset; in the current game build it appends (see below) |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | within the same world; throws `IOException` if the target exists |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | all names |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | bytes on disk in the current game build, header included |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | bytes used by this world |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | current quota |

Names cross the boundary as UTF-8 (`WasmBindingUtils.ReadString`).

## On-disk layout

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` writes each `.wasmdata` file in this layout.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Writes go to `{hash}.part.wasmdata` first. When the write is done, the game deletes the old `{hash}.wasmdata` and moves the temp file into its place. It does that even when the write throws partway, so a failed write can leave a shortened file behind.

`index.wasmdata` counts toward the quota and the 1000-file limit like any other `.wasmdata` file. In the current game build the index lookup never succeeds: a matching record ends the search without finding the file, and the game falls back to scanning the folder. When the scan finds the file, the game writes another record of (32 + name length) × 2 + 2 bytes into the index at the position where reading stopped. For a small index that is the end of the file, so the index grows. Once the index is larger than the read buffer, or the search stopped at an early match, the record can overwrite existing bytes instead. Either way the index is not a reliable map of your files, and whatever size it reaches counts against your quota.

## Addressing

You pass logical names like `"player_stats.bin"` or `"session/last-run.json"`. Because the name is hashed, a slash in it does not create a subdirectory, and the file on disk is always a single hash. Think of it as one flat namespace and put any grouping into the name itself.

## Quota

The default request value is 4 MB (`FileStorageStorageLimit = 4194304` in `WorldPermissions` and the CCK stub). A world that never had a request applied has a limit of 0. The user can change the limit at the first permission prompt or later in the CVR UI, which offers 46 steps from 1 KB to 16 GB.

A write that would push `sum(file sizes) + bufferSize` above `_maxSizeLimit` throws, because `FileStorageManager.CheckCanWrite` walks the directory contents and refuses it. Creating a new `.wasmdata` when 1000 already exist throws too (the `MaxFileLimit = 1000` cap). `GetTotalCapacity()` returns the current cap and `GetTotalSize()` the current usage, headers and the index included.

## Raw files

A second flag, `FileStorageReadRawFiles`, lets the world read raw files that the user put there (files this script did not write), outside the quota. It is meant for large read-only content packs the user drops into the folder on purpose. Writes still go through the quota.

In the current game build `GetFiles` lists every file in `LocalStorage/` that does not end in `.wasmdata`, whether or not the flag is granted, but reading one by name only works with the flag. Such files count as `IsUserFile`, with no XOR and no quota, and `DeleteFile` or `RenameFile` on one deletes or moves the user's file.

## Differences in the current game build

The `FileStorageManager` in the game build (public-scripting 2026-12-08, build 27217775, the 2026.4.0 stable release with scripting) still predates the one in CCK 4.0.3-Preview.2-WASM. Test mode in the editor runs the CCK's copy, so a script that saves fine in Play Mode can still fail in the game. Write for the game column.

| Call | Current game build | CCK 4.0.3-Preview.2-WASM in the editor |
| --- | --- | --- |
| `WriteFile(name, bytes)` or `RenameFile` to a name with no file | Throws `ArgumentNullException` unless `FileStorageReadRawFiles` is granted | Creates the file |
| `WriteFile(name, bytes, offset)` to a name with no file | Throws, with or without raw files (`ArgumentNullException` or `FileNotFoundException`) | Creates the file |
| `ReadFile(name)` or `GetFileSize(name)` for a name with no file | Throws (`ArgumentNullException` without raw files, `FileNotFoundException` with them) | Returns an empty file or `0` |
| `DeleteFile(name)` for a name with no file | Throws `ArgumentNullException` unless raw files are granted | Does nothing |
| `WriteFile(name, bytes, offset)` with `offset` above 0 | Keeps the whole old content and appends `bytes`, whatever the offset | Copies the first `offset` bytes (zero-padded past the end), writes `bytes`, then keeps the rest of the old content |
| `ReadFile(name, offset, 0)` with `offset` above 0 | Returns an empty file | Reads from `offset` to the end |
| `GetFileSize(name)` | Size on disk, including the 129-byte header plus the name | Data length only |
| `GetFiles()` | Also lists every non-`.wasmdata` file, with or without raw files | Lists user files only with raw files granted |
| `GetTotalSize()` before any other call created `LocalStorage/` | Throws `DirectoryNotFoundException` | Returns `0` |
| `DeleteFile` or `RenameFile` on a user's raw file | Deletes or moves it | Throws `UnauthorizedAccessException` |
| Negative `offset` or `length` | Not checked | Throws `ArgumentOutOfRangeException` |
| Names with characters outside ASCII | Saved, but never found again, because the header stores the character count and the lookup compares it with the UTF-8 byte count | Work |
| `index.wasmdata` | Never used to find a file, but written to by calls that find an existing file, so it can grow or have records overwritten | Not used |

Until a game build picks up the newer code, request `FileStorageReadRawFiles` with `FileStorageApiAllowed`, keep file names to ASCII, call `FileExists` before `ReadFile`, `GetFileSize` or `DeleteFile` (one `FileExists` call also creates the folder that `GetTotalSize` needs), check both flags before creating a file, and rewrite a whole file with `WriteFile(name, bytes)` instead of patching it at an offset. To append, create the file with `WriteFile(name, bytes)` and only use `WriteFile(name, bytes, GetFileSize(name))` once it exists. That works in the game build because any offset above 0 appends.

## Atomicity

Full writes go through a temp file, but in the current game build the old file is deleted before the temp file is moved into place, and the move happens even after a failed write. Keep a second copy or a version byte in the data if losing a save would hurt. Partial writes are not atomic either.

## Security

The storage is not cryptographically secure. XOR with a key stored in a known place in the file only obscures the data, and anyone with access to the filesystem can read it. Keep credentials, tokens and other secrets out of it and use it for ordinary saved state.

Contents belong to the `{worldId}` directory, so a different world gets its own quota and its own namespace.

## Working with binary data

Files are untyped byte blobs, so you choose the serialization format.

| Data | Format |
|------|--------|
| Small structured state | JSON (available via .NET `System.Text.Json`). |
| Fixed binary | `BinaryWriter` / `BinaryReader` or `MemoryMarshal.AsBytes`. |
| Arrays of primitives | `MemoryMarshal.AsBytes` on its own, for fast reuse. |

## Source

| Type | Role |
|------|------|
| `FileStorageManager` | On-disk XOR format, quota enforcement, 1000-file cap, 100-char filename cap. |
| `FileStorageBindings` | Host bindings (11 functions). |
| `CVRFile` | Guest return wrapper (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Guest-facing shim. |

## Related

[World Permissions](world-permissions.md) covers the permission flag and the quota slider, and [Permissions](permissions.md) explains why the API is missing outside worlds. The [File-Storage Notepad example](examples/05-file-storage-notepad.md) puts it all together.
