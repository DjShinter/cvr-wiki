---
title: Community Examples
description: WASM projects shared by CVR creators, what each one shows, and the edits they need to build against the current CCK.
tags: [wasm, examples, community]
---

These are WASM projects that creators shared in CVR's testing community, with notes on what each one shows and which calls need updating for the current CCK, 4.0.3-Preview.2-WASM. Most older scripts break in the same places. Property-style members became methods (`Player.Username` is now `GetUsername()`), `BufferReaderWriter` was split into `BufferWriter` and `BufferReader`, and local player movement moved to `LocalPlayer.CharacterController`.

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
| ROM folder | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` in the current game build. The Open Storage Folder button on the world's permissions page opens it. |
| Usage | Drop `.gb` files into the folder above. Press `Insert` in-game to cycle to the next detected ROM. |

This is a complete Game Boy emulator running inside WASM scripting, with CPU emulation, PPU rendering, the MBC3 mapper and joypad mapping. It is a good look at how far the runtime can be pushed.

The ROMs are found with `FileStorage.GetFiles()` and read as the player's own files, which works only in a world and needs the Read User Files permission (`FileStorageReadRawFiles`). The CPU is emulated every frame inside `Update`, staying within a world's time limit of at most 200 ms per call and about 200 ms per second (see [Limits](limits.md#compute-budget)), and the LCD is drawn into a `Texture2D`.

For timing it uses `System.Diagnostics.Stopwatch`, which builds and runs in a script. The validator still reports `using System.Diagnostics;` as error `CVR0002`, so the result fails. Write `System.Diagnostics.Stopwatch` out in full and leave out the `using`; the validator then reports nothing for it.

Check it against the API moves above before building. The world needs `FileStorageApiAllowed` and `FileStorageReadRawFiles` to be requested and granted. The repository's `Assets/test_UdonProgramSources/` folder name is left over from history: the scripts were adapted from an earlier Udon (VRChat) port.

## Optime GBA

Source: https://github.com/Exterrata/CVROptimeGBA

A port of the Optime GBA emulator. It ships its own `Proxies/` directory with a hand-written `WasmBehaviour`, an `ExternallyVisibleAttribute` and type shims (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`), all written before the CCK had its own stubs.

The included `Proxies/WasmBehaviour.cs` dispatches `TriggerScriptEvent` through runtime reflection, so it needs `CCKWasmProjectDescriptor.enableReflection = true`, and that makes the compiled `.wasm` a lot bigger.

If you rebase it onto the current CCK, delete `Proxies/` and let the CCK's source generator and stubs handle dispatch; the module gets smaller and reflection can stay off. Replace the `BufferReadWriter` shim with `BufferWriter` and `BufferReader`, and move property-style calls in the emulator code (`player.Username`, for example) to the `Get*()` methods.

This is an older snapshot, and it needs that refactor before it builds cleanly against the current CCK.

## Example Gimmicks World

| Field | Value |
| --- | --- |
| World ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Source package | `WasmExamplesWorld.unitypackage` (requires ProBuilder, TextMeshPro and the latest WASM CCK) |

The world logs player `join`, `leave` and `respawn` events and has networked text chat. It also has a prop destruction zone that lifts, rotates and shrinks a prop before calling `Prop.Destroy()`, a player clone that renders the local player like a mirror, a mini world (a scaled world inside the world, with a camera that corrects for scale) and a few simple logging tricks.

Of the seven scripts in the package, four need small edits for the current CCK.

### Scripts in the package

| Script | Status | Notes |
| --- | --- | --- |
| `CameraDepthHelper.cs` | OK | An empty marker behaviour with nothing to break. |
| `NetworkManager.cs` | Fix needed | Change `sender.Username` to `sender.GetUsername()`, which needs no permission. Only `GetUserId()` needs `AccessUserIdentity`. |
| `PlayerClone.cs` | Fix needed | `LocalPlayer.GetPosition()` and `GetRotation()` moved to `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` is unchanged. |
| `PropDestroyer.cs` | Fix needed | Change `prop.RootTransform` to `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Mostly OK | `System.IO.Path.GetFileNameWithoutExtension(filePath)` only works on the string and builds fine, but the validator reports `System.IO.Path` as error `CVR0003`. A small `LastIndexOf` helper instead clears the error. |
| `SmallWorld.cs` | OK | Already uses `GetPlaySpaceScale()`. |
| `TextWall.cs` | Fix needed | `player.Username` appears in four places (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`), and each becomes `player.GetUsername()`. |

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

The `PlayerClone.cs` lines show the shape of the call, and the variable names in the package may differ. If a script also packs network messages with `BufferReaderWriter`, apply the buffer rows from the table at the top of this page.

### Cross-reference against the sandbox validator

Pasting an unmodified `TextWall.cs` into the [Script Validator](validator.mdx) fails the compile with `CS1061` ('Player' does not contain a definition for 'Username') at each of the four uses, and also shows the informational line `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. The patched version shows only that informational line about events.

## Simple Whitelist

A small pattern for gating a GameObject or a callback behind a list of user IDs, for things like reward gear, admin overlays or debug panels only developers should see.

### Original snippet (outdated)

The snippet as it was posted uses the old property `Player.UserId`, which does not compile against the current CCK.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

The property is now `GetUserId()`, and it still depends on the `AccessUserIdentity` world permission. Without that permission the game returns an all-zero GUID (`00000000-0000-0000-0000-000000000000`) instead of the real id, so the world has to request it first.

### Fixed version (current CCK)

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Whitelist : WasmBehaviour
{
    [SerializeField] private string[] _whitelist;
    [SerializeField] private GameObject _rewardObject;

    public bool IsWhitelisted { get; private set; }

    private Player _localPlayer;
    private bool _permissionRequested;
    private bool _checkNextFrame;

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
        // Right after the player presses Apply, GetUserId() still answers with the
        // previous choice, so run the check on the next frame.
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) _checkNextFrame = true;
    }

    private void Update()
    {
        if (!_checkNextFrame) return;
        _checkNextFrame = false;
        WhitelistCheck();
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

Compared with the original, `UserId` became the method `GetUserId()`, and a single `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` makes `GetUserId()` return the real id instead of the all-zero GUID. When the player approves the prompt, `OnWorldPermissionsChanged()` schedules the check for the next frame, because inside that call `GetUserId()` still answers with the previous choice. If they deny it, the whitelist quietly ends up as "not whitelisted". The null, empty and all-zero checks return early without spamming the log.

### Consuming from another script

```csharp
using UnityEngine;
using WasmScripting;

// World script. Shows the admin UI once the Whitelist has confirmed the local player.
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;
    public GameObject adminUi;

    private bool _shown;

    private void Update()
    {
        // The answer can arrive well after Start (the player may still be looking at
        // the permission prompt), so keep checking the cached flag until it is true.
        if (_shown || whitelist == null || !whitelist.IsWhitelisted) return;
        _shown = true;
        if (adminUi != null) adminUi.SetActive(true);
    }
}
```

`Whitelist.IsWhitelisted` caches the result, so other scripts can check it cheaply every frame until the answer arrives.

## Permissions reminder

Only the Whitelist pattern needs a permission. The Gimmicks world's `NetworkManager` and `TextWall` call `GetUsername()`, which works without one. The Whitelist uses `GetUserId()`, which needs `AccessUserIdentity`; without it you get the all-zero GUID, so the world has to request that flag. [World Permissions](world-permissions.md) describes what the player sees, partial answers and how to test the prompt again.

## Related

Paste any of the scripts above into the [Script Validator](validator.mdx) to see what errors they give against the current CCK. [API Conventions](api-conventions.md) explains why properties became `Get*()` methods, the [CCK Changelog](changelog/index.md) shows when each API moved, and [Events](events.md) covers the player, prop and network events used above.
