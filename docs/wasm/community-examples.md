---
title: Community Examples
description: Catalog of community-built CVR WASM example projects, with status notes and required API-drift fixes for recent CCK versions.
tags: [wasm, examples, community]
---

TL;DR: A survey of user-built WASM projects shared in CVR's testing community, with what each one demonstrates and which calls need updating for the current CCK, 4.0.2 Preview.3-Wasm.44. Older scripts typically break on three API moves: property-style members became methods (`Player.Username` to `GetUsername()`), `BufferReaderWriter` was split into `BufferWriter` and `BufferReader`, and local player movement moved to `LocalPlayer.CharacterController`.

## API moves to check

| Old | Current |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` or `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | the same methods on `LocalPlayer.CharacterController` (`SetPosition` takes an `updateGround` flag) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` and `Respawn()` stay on `LocalPlayer`.

## GB Emulator

| Field | Value |
| --- | --- |
| World ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Source | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM folder | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Usage | Drop `.gb` files into the folder above. Press `Insert` in-game to cycle to the next detected ROM. |

A full Game Boy emulator running inside WASM scripting. Shows what's possible when you push the runtime: full CPU emulation, PPU rendering, MBC3 mapper, joypad mapping.

It demonstrates a raw ROM read via `FileStorage.GetFiles()` plus file-content access (world-only, with the `FileStorageReadRawFiles` permission), continuous per-frame CPU emulation inside `Update` within the per-call epoch budget (50 ms for world VMs in the current game build), and `Texture2D` output for the LCD display.

It also uses `System.Diagnostics.Stopwatch` for timing. `System.Diagnostics` is on the validator's forbidden-namespace list because of `Process`, but `Stopwatch` is a pure timer; treat that warning as a false positive for Stopwatch-only use.

Status: check it against the API moves above; it needs `FileStorageApiAllowed` and `FileStorageReadRawFiles` to be requested and granted. The repository's `Assets/test_UdonProgramSources/` folder name is historical: the scripts were adapted from a prior Udon (VRChat) port.

## Optime GBA

Source: https://github.com/Exterrata/CVROptimeGBA

A port of the Optime GBA emulator. Ships with its own `Proxies/` directory: hand-written `WasmBehaviour`, `ExternallyVisibleAttribute` and type shims (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`) that predate the CCK's own stubs.

The included `Proxies/WasmBehaviour.cs` uses runtime reflection to dispatch `TriggerScriptEvent`. This requires `CCKWasmProjectDescriptor.enableReflection = true`, which enlarges the compiled `.wasm` significantly.

If you rebase onto the current CCK, delete `Proxies/` and let the CCK's source generator and stubs handle dispatch. The module gets smaller and you can leave reflection disabled. Replace the `BufferReadWriter` shim with `BufferWriter` / `BufferReader`. Property-style API calls in the emulator code (for example `player.Username`) will need to move to the `Get*()` method style.

Status: older snapshot; needs refactor against current CCK for clean builds.

## Example Gimmicks World

| Field | Value |
| --- | --- |
| World ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Source package | `WasmExamplesWorld.unitypackage` (requires ProBuilder, TextMeshPro and the latest WASM CCK) |

The world showcases player `join` / `leave` / `respawn` event logging, networked text chat, a prop destruction zone (lift, rotate and shrink animation, then `Prop.Destroy()`), a player clone (mirror-style render of the local player), a mini world (scaled world-in-a-world with a scale-correct camera) and some simple logging tricks.

The package contains seven scripts. Four need small edits for the current CCK.

### Scripts in the package

| Script | Status | Notes |
| --- | --- | --- |
| `CameraDepthHelper.cs` | OK | Empty behaviour marker; nothing to break. |
| `NetworkManager.cs` | **Fix needed** | Uses `sender.Username`; change it to `sender.GetUsername()`, which needs no permission. Only `GetUserId()` needs `AccessUserIdentity`. |
| `PlayerClone.cs` | **Fix needed** | Uses `LocalPlayer.GetPosition()` / `GetRotation()`, which moved to `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` is unchanged. |
| `PropDestroyer.cs` | **Fix needed** | Change `prop.RootTransform` to `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Mostly OK | Uses `System.IO.Path.GetFileNameWithoutExtension(filePath)`, which is string manipulation, not a filesystem call. The validator flags `System.IO.Path` as forbidden; replacing it with a small `LastIndexOf` helper removes the warning. |
| `SmallWorld.cs` | OK | Already uses `GetPlaySpaceScale()`. |
| `TextWall.cs` | **Fix needed** | Uses `player.Username` in four places (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). Each needs `player.GetUsername()`. |

### Required edits for current CCK

```csharp
// NetworkManager.cs
-  SimpleLogger.Info($"Received message from {sender.Username}: {message.Length} bytes");
+  SimpleLogger.Info($"Received message from {sender.GetUsername()}: {message.Length} bytes");
```

```csharp
// PropDestroyer.cs
-  Transform rootTransform = prop.RootTransform;
+  Transform rootTransform = prop.GetRootTransform();
```

```csharp
// TextWall.cs — apply to every Username reference
-  InternalAddMessage($"\n<color=#4ECDC4><b>{player.Username}</b></color> {text}");
+  InternalAddMessage($"\n<color=#4ECDC4><b>{player.GetUsername()}</b></color> {text}");
```

```csharp
// PlayerClone.cs
-  Vector3 position = LocalPlayer.GetPosition();
-  Quaternion rotation = LocalPlayer.GetRotation();
+  Vector3 position = LocalPlayer.CharacterController.GetPosition();
+  Quaternion rotation = LocalPlayer.CharacterController.GetRotation();
```

The `PlayerClone.cs` lines show the call shape; the variable names in the package may differ.

If a script also packs network messages with `BufferReaderWriter`, apply the buffer rows from the table at the top of this page.

### Cross-reference against the sandbox validator

If you paste an unmodified `TextWall.cs` into the [Script Validator](validator.mdx), it reports `` `Player.Username` not found `` (4 hits) with the closest-match hint `GetUsername`, plus the informational line `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`.

Running the patched version shows only the expected informational events.

## Simple Whitelist

A compact pattern to gate a GameObject or a callback behind a list of user IDs. Useful for reward-only gear, admin overlays, or dev-only debug panels.

### Original snippet (outdated)

As posted, the snippet uses the old property-style `Player.UserId`, which does not compile against the current CCK:

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

The property became `GetUserId()`. It still depends on the `AccessUserIdentity` world permission: without it, the game returns an all-zero GUID (`00000000-0000-0000-0000-000000000000`) instead of the real id, so the world has to request the permission first.

### Fixed version (current CCK)

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

[DefaultExecutionOrder(-100)]
public partial class Whitelist : WasmBehaviour
{
    [SerializeField] private string[] _whitelist;
    [SerializeField] private GameObject _rewardObject;

    public bool IsWhitelisted { get; private set; }

    private Player _localPlayer;
    private bool _permissionRequested;

    private void Start()
    {
        _localPlayer = LocalPlayer.PlayerObject;

        // GetUserId() requires AccessUserIdentity. Request it once, then re-check on change.
        if (!WorldPermissions.CurrentPermissions.AccessUserIdentity && !_permissionRequested)
        {
            WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
            _permissionRequested = true;
            return;
        }

        WhitelistCheck();
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) WhitelistCheck();
    }

    private void WhitelistCheck()
    {
        if (_localPlayer == null) { Debug.LogError("Whitelist: _localPlayer null"); return; }
        if (_whitelist == null || _whitelist.Length == 0) return;

        // Without AccessUserIdentity the game returns an all-zero GUID.
        string userId = _localPlayer.GetUserId();
        if (string.IsNullOrEmpty(userId) || userId == "00000000-0000-0000-0000-000000000000") return;

        foreach (string entry in _whitelist)
        {
            if (entry == userId)
            {
                IsWhitelisted = true;
                RewardPlayer();
                return;
            }
        }
        IsWhitelisted = false;
    }

    private void RewardPlayer()
    {
        if (_rewardObject != null) _rewardObject.SetActive(true);
    }
}
```

Compared with the original, `UserId` became `GetUserId()` (method form), and a one-shot `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` makes `GetUserId()` return the real id instead of the all-zero GUID. `OnWorldPermissionsChanged()` re-runs the check once the user approves the prompt; if they deny, the whitelist silently resolves to "not whitelisted". Null, empty and all-zero guards return early without log spam.

### Consuming from another script

```csharp
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;

    private void Start()
    {
        if (whitelist != null && whitelist.IsWhitelisted)
            ShowAdminUi();
    }
}
```

`Whitelist.IsWhitelisted` caches the result after the initial check; no repeated binding calls per frame.

## Permissions reminder

Both the Gimmicks world's `NetworkManager` / `TextWall` (when they use `GetUsername()`) and the Whitelist pattern (via `GetUserId()`) touch identity-gated APIs. Make sure the world requests the right flag. `GetUsername()` needs no permission. `GetUserId()` needs `AccessUserIdentity`; without it you get the all-zero GUID.

See [World Permissions](world-permissions.md) for the full request/approve flow.

## Related

Paste any of the scripts above into the [Script Validator](validator.mdx) to see current-CCK errors. [API Conventions](api-conventions.md) gives the context for the properties to `Get*()` refactor, the [CCK Changelog](changelog/index.md) shows when each API moved, and [Events](events.md) covers the player, prop and network events referenced above.
