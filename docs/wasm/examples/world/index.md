---
title: World Context Examples
description: "What a WASM script in a world can do beyond a prop, what it still can't, and the full set of game examples."
tags: [wasm, examples, world]
---

World scripts get the full binding set: everything props have, plus `FileStorage` (with permission), `WorldPermissions`, `WorldSettings`, `World` and the world-only Unity types. Writes to scene objects pass the scope check as long as the target is part of the loaded world scene. Most games belong in a world, because they need persistent storage and authoritative shared state.

## What world scripts can do

A world script can do everything a prop script can, and it can also move and tune the local player through `LocalPlayer.CharacterController`, with `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision` and more. `LocalPlayer.Respawn()` respawns the player.

For per-world save data there is `FileStorage` (it needs `FileStorageApiAllowed`, plus `FileStorageReadRawFiles` to create files in the current game build), and `WorldPermissions.Request(...)` asks the user for identity, HTTP or storage access. `WorldSettings.SetPropVisibility` and `WorldSettings.SetPlayerVisibility` work. The other `WorldSettings` methods in the CCK stubs (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) have no host binding yet and do nothing. A world script can also read `World.GetCurrentWorld().Name` and `ContentId`.

It can read and write transforms in the world scene (scope `Self`), move portals with `Portal.SetPosition` / `SetRotation`, and use `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` and `RenderParams`.

Writing input with `CVRInput.Set*` works inside an `OnInputReady()` method. World VMs copy the values back to the game right after that event, and without the method nothing is copied.

## What world scripts still cannot do

A world script cannot change a remote avatar's hierarchy, because avatars are external content and the scope check fails. It cannot move another player either: each client can only move its own local player, so send a message and let that player's client move itself.

It cannot create portals or spawn props, and it cannot reach the raw filesystem or network outside `FileStorage`, `Networking` and the HTTP permission. It also cannot change when your scripts run relative to Unity or CVR systems, since `[DefaultExecutionOrder]` only orders behaviours within one VM.

## Patterns that work

Request permissions once in `Start` and re-check them in `OnWorldPermissionsChanged`.

For shared state such as score, turn or game phase, give one player authority. `Networking.GetInstanceOwner()` can't do that in the current game build, because it returns no real player, so every client picks the player with the lowest network id from `Player.GetAllPlayers()` and they all land on the same one ([Networking](/wasm/networking#authority-patterns) has the helper). Check on every incoming message that the sender is the authority you expect (that player or a specific one). Pack messages with `BufferWriter` and read them with `BufferReader`. A 1-byte tag plus a few primitives beats JSON for size and determinism.

`FileStorage.WriteFile` rewrites the whole file, so save on meaningful events or on a debounced timer, never every frame. The same goes for the HUD: write TMP text when the state changes, not every frame. When your gameplay ends, reset what you changed on the player with `LocalPlayer.CharacterController.Reset()` or `ResetOverrideGravity()`.

## Common mistakes

Avoid unbounded per-frame work such as searching player lists or creating temporary objects. Each host-to-guest call has an epoch budget (50 ms for world VMs in the current game build), and the VM traps when it runs out. [Performance](/wasm/performance/) covers how to stay inside it.

`OnApplicationQuit` and the other disallowed events are never dispatched, and Unity's `[RuntimeInitializeOnLoadMethod]` won't run your code either. Use `Start`, or the CCK's `[WasmRuntimeInitializeOnLoadMethod]`.

`Time.time` resets with the scene, so it is no good for wall-clock time. Use `DateTimeOffset.UtcNow` for timing across sessions.

## Included in this book

| Example | What it shows |
|---------|---------------|
| [Clicker](/wasm/examples/world/clicker/) | One-button incremental with unlock thresholds. |
| [Idle](/wasm/examples/world/idle/) | Time-based resource generation including offline progress. |
| [Visual Novel](/wasm/examples/world/visual-novel/) | Branching dialog tree with text reveal. |
| [Turn-based](/wasm/examples/world/turn-based/) | Two-player grid game where one authority validates every move. |
| [RPG](/wasm/examples/world/rpg/) | Single-player stats, level-up and save/load. |
| [Networked RPG](/wasm/examples/world/networked-rpg/) | Multi-player version where one authority runs the party. |

## Related

[Permissions](/wasm/permissions/) covers the access model and [World Permissions](/wasm/world-permissions/) the capabilities the user approves. For save data see [File Storage](/wasm/file-storage/), and for cross-client messaging see [Networking](/wasm/networking/).
