---
title: World Permissions
description: Per-world capabilities that need user approval, such as user identity, file storage, storage quota and HTTP domains.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
---

TL;DR: A world script can ask for extra capabilities with `WorldPermissions.Request(...)`: the real user ID, file storage and its quota, raw file reads, and an HTTPS domain list. The user reviews the request on a permissions page. Decisions are saved per world in `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` under the local application data folder. The API exists only in the world linker.

## The permission set

Guest side: `WasmScripting.WorldPermissions` (`WasmScripting.WorldPermissions`). Host side: `WasmWorldPermissions`.

| Field | Guest default | Effect |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Without it, `Player.GetUserId()` returns `Guid.Empty` as a string. `GetUsername()` is not gated. |
| `FileStorageApiAllowed` | `false` | Without it, every `FileStorage` call throws. |
| `FileStorageReadRawFiles` | `false` | Lets file reads fall through to plain files the user placed in the world's `LocalStorage` folder. |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Quota in bytes. |
| `HttpApiAllowed` | `false` | Stored and broadcast. No HTTP host binding exists in this build. |
| `HttpAllowedDomains` | none | Each entry must start with `https://`, otherwise the request throws "only https protocol is allowed in http api". |

The host's own default for a world with no saved file is a fresh `WasmWorldPermissions`, which has every flag off and a storage limit of 0 until the user applies a request.

## Request flow

1. **World load.** On `CVRGameEventSystem.World.OnWorldLoad` for a user-generated world, `WorldPermissionsManager` loads `WasmPermissions.json` (or the empty default), raises `OnPermissionsChanged`, and resets its once-per-session flag. World VMs that define `OnWorldPermissionsChanged` receive the current state.
2. **Request.** The script calls `WorldPermissions.Request(permissions)`. That is the host function `WorldPermissions_fn_Request_1(structPtr)` in module `CVR`, bound only in the world linker. It reads a `WorldPermissionsMarshalStruct` from guest memory and converts it.
3. **Compare.** `RequestNewPermissions` opens the page only if nothing was prompted yet this session and the request differs from the current set (`IsContentsSame`). So one prompt per world load is the most a world can cause.
4. **Review.** `WasmPermissionsPage` shows a toggle per flag, a storage slider, the requested domains as read-only text, a button to open the storage folder, and Apply.
5. **Save.** On Apply, `AcceptPermissions` writes `WasmPermissions.json`. If the saved world is the current world, it raises `OnPermissionsChanged` and replaces `CurrentPermissions`.
6. **Broadcast.** The VM calls the guest export `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`, and the guest dispatches it to every behaviour that defines `OnWorldPermissionsChanged`. Only world VMs subscribe.

## Storage slider

The slider in `WasmPermissionsPage` snaps to a 46-step palette from 1 KB to 16 GB (`17179869184` bytes).

## Files on disk

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` is the published world ID. See [File Storage](file-storage.md) for the storage layout.

## Relation to access checks

World permissions sit on top of the linker split and the owner and scope checks on [Permissions](permissions.md). They cannot give a prop or avatar file storage, because the prop linker has no `FileStorage` functions at all.

## Reading the current state

The guest API exposes the current set as `WorldPermissions.CurrentPermissions`. Request once, then react in `OnWorldPermissionsChanged`, which also fires once at load with the saved state:

```csharp
using WasmScripting;

public partial class SaveSystem : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions {
            FileStorageApiAllowed = true,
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

[Permissions](permissions.md) covers the always-on checks and [File Storage](file-storage.md) covers the API this unlocks. In-instance [Networking](networking.md) needs no world permission.
