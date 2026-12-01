---
title: World Context Examples
description: "Scripting patterns that run in worlds: capabilities, limits, dos and don'ts. Includes the full set of game examples."
tags: [wasm, examples, world]
---

TL;DR: World scripts get the full binding set: everything props have, plus `FileStorage` (with permission), `WorldPermissions`, `WorldSettings`, `World` and the world-only Unity types. Writes to scene objects pass the scope check as long as the target is part of the loaded world scene. Most games belong here because they need persistent storage and authoritative shared state.

## What world scripts can do

A world script can do everything a prop script can do. It can also move and tune the local player through `LocalPlayer.CharacterController`: `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision` and more. `LocalPlayer.Respawn()` respawns the player.

It can use `FileStorage` for per-world save data (needs `FileStorageApiAllowed`) and `WorldPermissions.Request(...)` to ask the user for identity, HTTP or storage access. It can use `WorldSettings.SetPropVisibility` and `WorldSettings.SetPlayerVisibility`. The other `WorldSettings` methods in the CCK stubs (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) have no host binding yet and do nothing. It can read `World.GetCurrentWorld().Name` and `ContentId`.

It can read and write transforms in the world scene (scope `Self`) and move portals with `Portal.SetPosition` / `SetRotation`. It can use `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` and `RenderParams`.

It can write input with `CVRInput.Set*` inside an `OnInputReady()` method. World VMs copy the values back to the game right after that event; without the method, nothing is copied.

## What world scripts still cannot do

A world script cannot mutate a remote avatar's hierarchy (the scope check fails; avatars are external content). It cannot move another player. Each client can only move its own local player; send a message and let that player's client move itself.

It cannot create portals or spawn props, and it cannot access the raw filesystem or network outside `FileStorage`, `Networking` and the HTTP permission. It also cannot change when your scripts run relative to Unity or CVR systems. `[DefaultExecutionOrder]` only orders behaviours within one VM.

## Dos

Request permissions in `Start`, once, and re-check in `OnWorldPermissionsChanged`.

Make the instance owner authoritative for shared state (score, turn, game phase). Compare `Networking.GetInstanceOwner()` with `LocalPlayer.PlayerObject`. Pack network messages with `BufferWriter` and read them with `BufferReader`. A 1-byte tag plus a few primitives beats JSON for size and determinism.

Save on meaningful events, not every frame. `FileStorage.WriteFile` rewrites the whole file. Throttle HUD updates: write TMP text on state change, not every frame.

Reset what you change on the player. Call `LocalPlayer.CharacterController.Reset()` or `ResetOverrideGravity()` when your gameplay ends.

## Don'ts

Don't write to `FileStorage` every frame. Save on discrete events or on a debounced timer.

Don't accept network messages blindly. Check that the sender is the expected authority (instance owner, a specific player).

Don't build unbounded per-frame work such as searching player lists or creating temporary objects. Each host-to-guest call has an epoch budget (50 ms for world VMs in the current game build) and the VM traps when it runs out.

Don't use `OnApplicationQuit` or the other disallowed events. They are not dispatched. Don't rely on Unity's `[RuntimeInitializeOnLoadMethod]`; use `Start`, or the CCK's `[WasmRuntimeInitializeOnLoadMethod]`.

Don't use `Time.time` for wall-clock time. It resets with the scene. Use `DateTimeOffset.UtcNow` for timing across sessions.

## Included in this book

| Example | What it shows |
|---------|---------------|
| [Clicker](/wasm/examples/world/clicker/) | One-button incremental with unlock thresholds. |
| [Idle](/wasm/examples/world/idle/) | Time-based resource generation including offline progress. |
| [Visual Novel](/wasm/examples/world/visual-novel/) | Branching dialog tree with text reveal. |
| [Turn-based](/wasm/examples/world/turn-based/) | Two-player grid game with owner-authoritative move validation. |
| [RPG](/wasm/examples/world/rpg/) | Single-player stats, level-up and save/load. |
| [Networked RPG](/wasm/examples/world/networked-rpg/) | Multi-player version with an owner-authoritative party. |

## Related

See [Permissions](/wasm/permissions/) for the access model, [World Permissions](/wasm/world-permissions/) for user-approved capabilities, [File Storage](/wasm/file-storage/) for the save data API, [Networking](/wasm/networking/) for cross-client messaging, and [Performance](/wasm/performance/) for staying inside the epoch budget.
