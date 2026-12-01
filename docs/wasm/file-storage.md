---
title: File Storage
description: How CVR world scripts save files that persist between sessions, how they are stored on disk, and how the user-approved quota works.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
---

World scripts can save data that survives between sessions; props and avatars cannot. Files go into a per-world folder, `ChilloutVR/WorldData/{worldId}/LocalStorage/` under the local application data folder, each one XOR-masked with a random 128-byte key. You address files by name and they are stored under a hash, so in practice it works like a key-value store. The quota comes from the world permissions and is 4 MB unless the request asks for more.

## Prerequisites

The script must be a world script. `FileStorage` functions exist only in the world linker, so in a prop or avatar every call is an empty stub that returns a default value.

The user must also have approved the world permission `FileStorageApiAllowed`; until then every call throws `WasmAccessDeniedException` with "File Storage API is currently not permitted." (see [World Permissions](world-permissions.md)). Everything you write has to fit under the approved `FileStorageStorageLimit`.

## Permission request

In the current CCK stub, `WasmScripting.FileStorage` is a thin wrapper that forwards every call straight to `FileStorageManager`. It has no `CanUseFileStorage` or `RequestUseFileStorage` helpers, so you call `WorldPermissions.Request` yourself.

```csharp
if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
{
    WorldPermissions.Request(new WorldPermissions
    {
        FileStorageApiAllowed = true,
        FileStorageStorageLimit = 4_194_304,
    });
    return;
}

var file = FileStorage.ReadFile("save.dat");
```

Then handle `OnWorldPermissionsChanged` to pick up where you left off once the user accepts.

```csharp
void OnWorldPermissionsChanged()
{
    if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed) LoadFromDisk();
}
```

## API surface

`FileStorageBindings` (the CCK copy is `WasmScripting.FileStorageBindings`) defines eleven host functions in the `CVR` import module, bound only into the world linker. Each one checks access with `(Any, Any, Any)` and then calls `FileStorageManager.CheckAPIAccess`.

| Guest API (`WasmScripting.FileStorage`) | Host import | Notes |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | whole file; host allocates the result in guest memory |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | a range |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | replaces the file; quota enforced |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | write at an offset |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | within the same world |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | all names |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | bytes |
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

Writes go to `{hash}.part.wasmdata` first, and when the stream closes successfully the temp file is renamed atomically to `{hash}.wasmdata`, replacing the old file if there is one. An interrupted write leaves the original committed file in place, plus a leftover `.part.wasmdata` that the next session overwrites.

`FileStorageManager.GetFiles` only recognises raw files that a user drops into `LocalStorage/` when `FileStorageReadRawFiles` is granted. Such files must not end in `.wasmdata` or `.part.wasmdata`, and they count as `IsUserFile`, with no XOR and no quota.

## Addressing

You pass logical names like `"player_stats.bin"` or `"session/last-run.json"`. Because the name is hashed, a slash in it does not create a subdirectory, and the file on disk is always a single hash. Think of it as one flat namespace and put any grouping into the name itself.

## Quota

The default request value is 4 MB (`FileStorageStorageLimit = 4194304` in `WorldPermissions` and the CCK stub). A world that never had a request applied has a limit of 0. The user can change the limit at the first permission prompt or later in the CVR UI, which offers 46 steps from 1 KB to 16 GB.

A write that would push `sum(file sizes) + bufferSize` above `_maxSizeLimit` throws, because `FileStorageManager.CheckCanWrite` walks the directory contents and refuses it. Creating a new `.wasmdata` when 1000 already exist throws too (the `MaxFileLimit = 1000` cap). `GetTotalCapacity()` returns the current cap and `GetTotalSize()` the current usage.

## Raw files

A second flag, `FileStorageReadRawFiles`, lets the world read raw files that the user put there (files this script did not write), outside the quota. It is meant for large read-only content packs the user drops into the folder on purpose. Writes still go through the quota.

## Atomicity

Full writes use a temp file and an atomic rename, so if one is interrupted the old file survives and only the temp file is lost. Partial writes are not atomic on their own. If you need that, combine the write with a rename or keep a version index in a separate file.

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
