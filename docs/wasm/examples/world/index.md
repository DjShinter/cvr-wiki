---
title: World Context Examples
description: "What a WASM script in a world can do beyond a prop, what it still can't, and the full set of game examples."
tags: [wasm, examples, world]
---

World scripts can do the most. They get everything props have, plus `FileStorage` (with the player's permission), `WorldPermissions`, `WorldSettings`, creating objects at runtime and the world-only Unity types, and they may change any object in the world's own scene. Most games belong in a world, because they need saved progress and state shared by everyone.

## What world scripts can do

A world script can do everything a prop script can, and that already includes moving and tuning the local player through `LocalPlayer.CharacterController` (`TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision` and more), respawning them with `LocalPlayer.Respawn()` and moving portals with `Portal.SetPosition` and `SetRotation`. What only a world gets is below.

For saved data per player and per world there is `FileStorage`. It needs the player to allow `FileStorageApiAllowed`, and in the current game build also `FileStorageReadRawFiles` before a new file can be created. `WorldPermissions.Request(...)` asks the player for user identity, file storage or HTTPS access, and `OnWorldPermissionsChanged` tells you what they chose. `WorldSettings.SetPropVisibility` and `WorldSettings.SetPlayerVisibility` work. The CCK's copy of `WorldSettings` has `SetPropUsability`, `SetPenVisibility` and `SetPenUsability` only inside a comment, so they exist neither in Unity nor in the script module, and a script that calls them does not compile. `World.GetCurrentWorld()` exists, but in the current game build it throws (the game log shows `NotImplementedException`), and so do `Name` and `ContentId`.

A world script can read and write any object in the world's scene, create objects with `Instantiate`, `AddComponent`, `new GameObject()` and `new Material(...)`, and use `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` and `RenderParams`.

A world script can also change the player's input. Inside a method named `OnInputReady()`, values you set with `CVRInput.Set*` replace the player's input for that frame. Outside `OnInputReady`, and in props and avatars, the writes have no effect.

## What world scripts still cannot do

A world script cannot change props or avatars, even though they stand in the world: they are other people's content, and writing to them throws an exception that says the target is not your own content. Removing a prop is the exception. `prop.Destroy()` deletes a prop the local player spawned and hides anyone else's prop on this client only, the same as choosing Hide in the menu. A world script runs on every client, so calling it everywhere removes the prop for everyone ([CVR API](/wasm/api/cvr-bindings/#prop)). It cannot move another player either. Each client can only move its own local player, so send a message and let that player's client move itself.

It cannot create portals or spawn props, and it cannot reach the file system or network outside `FileStorage` and `Networking`. The world permissions include an HTTPS Requests permission, but the current CCK module has no API for scripts to make the requests. `[DefaultExecutionOrder]` builds but has no effect in the current CCK, so it orders neither your own scripts nor anything else; when order matters, call one script from another.

## Patterns that work

Request permissions once in `Start` and react in `OnWorldPermissionsChanged`, which runs with the saved choices when the world loads and again whenever the player applies new ones.

For shared state such as score, turn or game phase, give one player authority. `Networking.GetInstanceOwner()` can't do that in the current game build, because it returns no real player, so every client picks the player with the lowest network id from `Player.GetAllPlayers()` and they all land on the same one ([Networking](/wasm/networking#authority-patterns) has the helper). On every incoming message, check that the sender is the authority you expect. Pack messages with `BufferWriter` and read them with `BufferReader`: a 1-byte tag plus a few values is smaller and more predictable than JSON.

`FileStorage.WriteFile` rewrites the whole file, so save on meaningful events or on a timer, never every frame. The same goes for the HUD: write text when the state changes, not every frame. When your gameplay ends, undo what you changed on the player with `LocalPlayer.CharacterController.Reset()` or `ResetOverrideGravity()`.

## Common mistakes

Avoid unbounded work in a single event, such as searching long player lists or building large temporary objects every frame. Each call into your script gets a time budget, between 10 and 200 ms in a world, and a call that runs over is stopped with an error in the game log. [Limits](/wasm/limits/) has the numbers and [Performance](/wasm/performance/) covers how to stay inside them.

`OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` and `OnGUI` are never called. Unity's `[RuntimeInitializeOnLoadMethod]` and the CCK's `[WasmRuntimeInitializeOnLoadMethod]` are not available to scripts and don't build, so put startup code in `Awake` or `Start`.

`Time.time` counts seconds since the game started, so it is no good for time across sessions or for comparing between clients. Use `DateTimeOffset.UtcNow`, which gives real UTC time inside scripts.

## Testing world scripts

Build & Test in the CCK's builder loads the world on your own client. That covers single-player logic, saves and the permission prompt. For anything networked, upload the world and join the same instance from a second client (another player or a second account). To reset saved files and permission choices for a world, delete its folder under `%LOCALAPPDATA%\ChilloutVR\WorldData\`, as [05: File Storage Notepad](../05-file-storage-notepad.md) describes. Build & Test uses its own world ID, so its folder is not the uploaded world's.

## Examples in this section

| Example | What it shows |
|---------|---------------|
| [Clicker](/wasm/examples/world/clicker/) | One-button incremental with unlock thresholds. |
| [Idle](/wasm/examples/world/idle/) | Time-based resource generation including offline progress. |
| [Visual Novel](/wasm/examples/world/visual-novel/) | Branching dialog tree with text reveal. |
| [Turn-based](/wasm/examples/world/turn-based/) | Two-player grid game where one authority validates every move. |
| [RPG](/wasm/examples/world/rpg/) | Single-player stats, level-up and save/load. |
| [Networked RPG](/wasm/examples/world/networked-rpg/) | Multi-player version where one authority runs the party. |

## Related

[Permissions](/wasm/permissions/) covers the access model and [World Permissions](/wasm/world-permissions/) the choices the player makes. For save data see [File Storage](/wasm/file-storage/), and for messages between clients see [Networking](/wasm/networking/).
