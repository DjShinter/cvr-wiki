---
title: World Permissions
description: The extra capabilities a CVR world script can ask the user for, such as user identity, file storage, a storage quota and HTTP domains.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
---

Some things a world script can only do once the user agrees. The script asks with `WorldPermissions.Request(...)` for the real user ID, file storage and its quota, raw file reads, or a list of HTTPS domains, and the user reviews the request on a permissions page. Decisions are saved per world in `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` under the local application data folder. The API exists only in the world linker, so props and avatars cannot use it.

## The permission set

On the guest side the set is `WasmScripting.WorldPermissions` (`WasmScripting.WorldPermissions`), and on the host side `WasmWorldPermissions`.

| Field | Guest default | Effect |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Without it, `Player.GetUserId()` returns `Guid.Empty` as a string. `GetUsername()` is not gated. |
| `FileStorageApiAllowed` | `false` | Without it, every `FileStorage` call throws. |
| `FileStorageReadRawFiles` | `false` | Lets file reads fall through to plain files the user placed in the world's `LocalStorage` folder. In the current game build it is also needed to create a new file, see [File Storage](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Quota in bytes. |
| `HttpApiAllowed` | `false` | Stored and broadcast. No HTTP host binding exists in this build. |
| `HttpAllowedDomains` | none | Each entry must start with `https://`, otherwise the request throws "only https protocol is allowed in http api". |

The guest defaults above are not what the host starts with. For a world with no saved file the host uses a fresh `WasmWorldPermissions`, which has every flag off and a storage limit of 0 until the user applies a request.

## Request flow

1. World load: on `CVRGameEventSystem.World.OnWorldLoad` for a user-generated world, `WorldPermissionsManager` loads `WasmPermissions.json` (or the empty default), raises `OnPermissionsChanged` and resets its once-per-session flag. World VMs that define `OnWorldPermissionsChanged` receive the current state.
2. Request: the script calls `WorldPermissions.Request(permissions)`, which is the host function `WorldPermissions_fn_Request_1(structPtr)` in module `CVR`, bound only in the world linker. It reads a `WorldPermissionsMarshalStruct` from guest memory and converts it.
3. Compare: `RequestNewPermissions` opens the page only if nothing has been prompted yet this session and the request differs from the current set (`IsContentsSame`). A world can therefore cause at most one prompt per world load.
4. Review: `WasmPermissionsPage` shows a toggle for each flag, a storage slider, the requested domains as read-only text, a button that opens the storage folder, and Apply.
5. Save: on Apply, `AcceptPermissions` writes `WasmPermissions.json`. If the saved world is the current world, it raises `OnPermissionsChanged` and replaces `CurrentPermissions`.
6. Broadcast: the VM calls the guest export `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`, and the guest dispatches it to every behaviour that defines `OnWorldPermissionsChanged`. Only world VMs subscribe.

## Storage slider

The slider in `WasmPermissionsPage` snaps to a 46-step palette from 1 KB to 16 GB (`17179869184` bytes).

## Files on disk

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` is the published world ID. The storage layout is described on [File Storage](file-storage.md).

## Relation to access checks

World permissions sit on top of the linker split and the owner and scope checks described on [Permissions](permissions.md). They cannot give a prop or avatar file storage, because the prop linker has no `FileStorage` functions at all.

## Reading the current state

The guest API exposes the current set as `WorldPermissions.CurrentPermissions`. The usual pattern is to request once and react in `OnWorldPermissionsChanged`, which also fires once at load with the saved state:

```csharp
using WasmScripting;

public partial class SaveSystem : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 1024 * 1024,
        });
    }

    void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed) LoadGame();
    }

    void LoadGame() { }
}
```

## Source

| Type | Role |
|------|------|
| `WasmWorldPermissions` | Host-side permission set. |
| `WorldPermissionsManager` | Load, save, once-per-session prompt. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Guest-host struct, `https://` check. |
| `WasmPermissionsPage` | The UI and slider palette. |
| `WasmScripting.WorldPermissions` | Guest API. |

## Related

[Permissions](permissions.md) covers the checks that always apply, and [File Storage](file-storage.md) the API these permissions unlock. In-instance [Networking](networking.md) needs no world permission.
