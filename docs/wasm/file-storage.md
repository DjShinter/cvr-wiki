---
title: File Storage
description: Persistent per-world file storage for CVR WASM world scripts, with XOR-masked files on disk and a user-approved quota.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
---

TL;DR: Only world scripts can read and write files, in a per-world folder `ChilloutVR/WorldData/{worldId}/LocalStorage/` under the local application data folder. Each file is XOR-masked with a random 128-byte key. The quota comes from the world permissions (4 MB unless the request asks for more). Files are addressed by name and stored under a hash, so the storage behaves like a key-value store.

## Prerequisites

The script must be a world script. `FileStorage` functions exist only in the world linker, so in a prop or avatar every call is an empty stub that returns a default value.

The world permission `FileStorageApiAllowed` must be approved. Otherwise every call throws `WasmAccessDeniedException` with "File Storage API is currently not permitted." See [World Permissions](world-permissions.md).

Total bytes written must fit under the approved `FileStorageStorageLimit`.

## Permission request

`WasmScripting.FileStorage` in the current CCK stub (`WasmScripting.FileStorage`) is a thin wrapper that forwards every call straight to `FileStorageManager`; it does not carry `CanUseFileStorage` or `RequestUseFileStorage` helpers. Call `WorldPermissions.Request` yourself:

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

Subscribe to `OnWorldPermissionsChanged` to resume once the user accepts:

```csharp
void OnWorldPermissionsChanged()
{
    if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed) LoadFromDisk();
}
```

## API surface

Source: `FileStorageBindings` (CCK copy `WasmScripting.FileStorageBindings`). Eleven host functions in the `CVR` import module, bound only into the world linker. Each checks access with `(Any, Any, Any)` and then `FileStorageManager.CheckAPIAccess`.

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

Each `.wasmdata` file contains (from `FileStorageManager`):

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Writes go to `{hash}.part.wasmdata` first; on successful stream close the temp is atomic-renamed to `{hash}.wasmdata`. If the old file exists, it is replaced. An interrupted write leaves the original committed file and a `.part.wasmdata` dangler for the next session to overwrite.

Raw files that a user drops into `LocalStorage/` are recognised by `FileStorageManager.GetFiles` only when `FileStorageReadRawFiles` is granted; they must not end in `.wasmdata` / `.part.wasmdata` and count as `IsUserFile` (no XOR, no quota).

## Addressing

You pass logical names like `"player_stats.bin"` or `"session/last-run.json"`. The hash step means slashes in the name do not create subdirectories; the on-disk filename is always a single hash. Keep a flat namespace and embed grouping in the name if you want.

## Quota

The default request value is 4 MB (`FileStorageStorageLimit = 4194304` in `WorldPermissions` and the CCK stub). A world that never had a request applied has a limit of 0. The user may adjust it at the first permission prompt or later from the CVR UI (a 46-step palette from 1 KB to 16 GB).

Writes that would push `sum(file sizes) + bufferSize` above `_maxSizeLimit` throw; `FileStorageManager.CheckCanWrite` walks the directory contents and refuses. Creating a new `.wasmdata` when 1000 already exist also throws; see the `MaxFileLimit = 1000` cap.

`GetTotalCapacity()` returns the current cap and `GetTotalSize()` the current usage.

## Raw files

A second flag, `FileStorageReadRawFiles`, lets the world read user-supplied raw files (not written by this script) and bypass the quota. Use this for large read-only content packs the user deliberately dropped into the folder. Writes still go through the quota system.

## Atomicity

Full writes use a temp file plus an atomic rename. If a write is interrupted midway, the old file survives and the temp is garbage. Partial writes are not atomic by themselves; if you need atomicity across a partial write, combine it with a rename or keep a version index in a separate file.

## Security

The storage is **not** cryptographically secure. XOR with a known-layout key is obfuscation, not encryption. Anyone with filesystem access can read the data. Do not store secrets (credentials, tokens). Treat this as persistent application state, not a safe.

Contents are tied to the `{worldId}` directory; switching worlds gives you a fresh quota and a fresh namespace.

## Working with binary data

Values are untyped byte blobs. Pick a serialization format that suits your data.

| Data | Format |
|------|--------|
| Small structured state | JSON (available via .NET `System.Text.Json`). |
| Fixed binary | `BinaryWriter` / `BinaryReader` or `MemoryMarshal.AsBytes`. |
| Arrays of primitives | Just `MemoryMarshal.AsBytes` for fast reuse. |

## Source

| Type | Role |
|------|------|
| `FileStorageManager` | On-disk XOR format, quota enforcement, 1000-file cap, 100-char filename cap. |
| `FileStorageBindings` | Host bindings (11 functions). |
| `CVRFile` | Guest return wrapper (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Guest-facing shim. |

## Related

[World Permissions](world-permissions.md) covers the gating flag and quota slider, and [Permissions](permissions.md) explains why the API is missing outside worlds. For a worked example, see [Examples → 05 File-Storage Notepad](examples/05-file-storage-notepad.md).
