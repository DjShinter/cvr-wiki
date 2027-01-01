---
title: Troubleshooting
description: "What to do when a WASM script does not work: the most common build and runtime problems in ChilloutVR, how to recognise them and how to fix them."
tags: [wasm, troubleshooting]
---

These are the failures people actually hit when writing CVR WASM scripts, with what you see, why it happens and what to change. They are grouped by when they show up: at build time in Unity, at runtime with an error in the log, at runtime with nothing in the log, and as problems with permissions, storage, networking and UnityEvents.

For every validator id, the C# compiler errors with their ChilloutVR causes, and where the game log is and which lines to search for, see [Compiler Errors and Debugging](errors-and-debugging.md).

## Build-time

### First CCK build hangs at "Installing..."

The progress bar sits on "Installing .NET SDK" or "Installing WASI SDK" for more than a few minutes on your first build. That first build downloads the .NET SDK, the WASI SDK and the CCK WASM module into `ChilloutVR/CVRBuildTools/` under your local application data folder, so some wait is normal. Let it finish once and later builds reuse the downloads. If the download really is stuck, delete the partial `local-dotnet` or `wasi-sdk` folder and build again; the next build downloads it again.

### `error CS0103` for a type that is clearly imported

Unity's Console shows `The name 'Foo' does not exist in the current context`, although Unity's own compile accepted the script. The CCK compiles your scripts a second time against the CCK WASM module, which only has the parts of Unity that scripts can use, so types outside it (for example `UnityEngine.Application`) fail there. Remove the usage or replace it with an available alternative; [Not Exposed](api/not-exposed.md) lists what is missing.

### `error CS0104`: 'Object' is an ambiguous reference

The CCK's compile adds `using System;` and a few other namespaces to every script, so a bare `Object` could be `System.Object` or `UnityEngine.Object`. Write `UnityEngine.Object` in full.

### `error NETSDK1005`: No matching frameworks

The installed .NET SDK does not match the version the CCK pins (`10.0.100-preview.5.25277.114` in the current CCK). Delete the `local-dotnet` folder inside `CVRBuildTools` and let the build install the exact version again.

### `WasmCompilationException: Failed To Compile Wasm`

The CCK build fails with this exception and one or more `error` lines just above it, usually `error CS`. The exception text also gives the exit code of `dotnet publish` and repeats every output line that is not a warning. Scroll up in the Unity console to the error lines and fix those. The usual causes are a member scripts cannot use, code that needs reflection while reflection is off (the default), and a missing `partial` on a `WasmBehaviour` (`CS0260`).

### Reflection warnings or errors

You get `IL2026`, `IL3050` or `IL3002` about reflection or "Using dynamic code". Something in your code needs runtime reflection, which the default build switches off. The better fix is to remove the reflection, since scripts almost never need it. The alternative is to turn on `enableReflection` on the `CCKWasmProjectDescriptor`, but the module grows a lot if you do.

## Runtime: an error in the log

When the game refuses a call, the log names the call and the exception type, and your script receives the exception with the same message (see [Exceptions in your script](errors-and-debugging.md#exceptions-in-your-script)).

### A `catch` for a specific exception type never runs, or does not compile

In a Release build (Build & Test and uploads, by default) every exception the game raises in your script arrives as `WasmScripting.WasmRemoteException`, whatever type the log names. In a Debug build (CCK test mode, or Enable Debugging on the `CCKWasmProjectDescriptor`) every exception is wrapped before your `catch` sees it. Naming the types does not work either: `WasmRemoteException` is missing from the CCK copy that Unity compiles your scripts against, and `catch (WasmAccessDeniedException)` fails the CCK build with `CS0246`. Catch `Exception` and read `e.GetBaseException().Message` (see [Exceptions in your script](errors-and-debugging.md#exceptions-in-your-script)).

### `requires Self scope, the target object is ExternalContent.`

You wrote to an object outside your own content, such as another player's avatar, or a world object from a prop. Reads work on other content, but writes need an object inside your own world, prop or avatar. If the target is reported as `None`, the object is a prefab asset, and you need an instance in the scene instead.

### `requires Self owner context, this script runs as Other.`

The call only works on the client that owns the content, which for a prop is the spawner; `Prop.Destroy` is one example. Check `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` before calling, or send a network message to the spawner and let it make the call.

### Every Unity call throws in an avatar script

An avatar script throws with "this script runs as None", even for getters like `transform.position`, while the same script works in CCK test mode and in props. The current game build gives avatar scripts no owner, so every call that checks what the script may touch refuses, and there is no fix from script (see [Permissions](permissions.md#avatar-scripts)). Keep avatar logic to calls that work there (the CVR getters, `Networking`, `Debug.Log`), or move it to a prop or world.

### `TrapException` in the log

The game stopped a call: it ran past its compute budget, or the script hit a fatal error. A stop while the content's behaviours are being created marks its scripts crashed, and nothing runs after that. A budget stop in a later event that lands in the middle of your code is just as final: the game keeps calling, but every later call into that content fails at once, so the log shows a `TrapException` every frame and none of its scripts run until the content is loaded again. An exception that escapes `OnWorldPermissionsChanged` also logs a `TrapException`, but there the scripts keep running.

Split heavy work across frames and avoid long loops over players or scene objects. Props and avatars have at most 50 ms per call and about 50 ms of compute per second, and worlds 200 ms per call and about 200 ms per second (see [Limits](limits.md#compute-budget)).

### An exception from a texture, shader or physics call

A guard rejected the arguments. The guards refuse textures over 16384 pixels per side or 1 GiB, uninitialized textures, global shader properties without a `_CCK`, `_AudioTexture` or `_Udon` prefix, gravity over 1000, and values that are not finite numbers. Stay inside the numbers on [Limits](limits.md#guards).

### One script's error stops other scripts' `Update`

Every enabled behaviour in a content gets `Update` (and the other per-frame events) in one pass, one after another in an order you cannot control (`[DefaultExecutionOrder]` has no effect, see [Execution order](events.md#execution-order)). An exception that escapes one behaviour's `Update` ends the pass for that frame, so the behaviours that had not had their turn miss their `Update` too, and the log shows the exception every frame. Fix the exception, or catch it inside the failing `Update`.

## Runtime: nothing in the log

### The script silently does nothing

A call has no effect and nothing is logged. The usual causes:

| Cause | Check |
| --- | --- |
| The call is world only and the script is in a prop or avatar, where it compiles but does nothing. | The member's badge on its [Type Reference](api/types/) page, or the [Bindings Surface](api/bindings-surface.mdx). |
| The CCK module has the API but the game does nothing with it (`CVR.CVRClone`). | [Not Exposed](api/not-exposed.md#in-the-module-but-not-callable). |
| A world-only call returned an object. It is not `null`, so your null check passes, and the next call on it fails or acts on an unrelated object. | Check the content type before the call, not the result after it. |
| An event method name is misspelt, so the game never calls it. | Compare it with [Events](events.md). The permissions event is `OnWorldPermissionsChanged`; the CCK's own comments still mention an older name, `OnPermissionsResult`, which is never called. |
| A UnityEvent's target method lacks `[ExternallyVisible]`. | See [UnityEvent calls do not reach the script](#unityevent-calls-do-not-reach-the-script). |
| A guard clamped the value, for example `Light.cullingMask` drops layers 13 to 15 and shadow distance is clamped. | [Limits](limits.md#guards). |
| The code runs on a copy where your owner check returns early. | Log `WasmUtils.GetOwnerContext()` on each client. |

Wrap code that only makes sense in a world in `#if CVR_SCRIPTING_CONTEXT_WORLD`, so a prop or avatar build leaves it out instead of carrying calls that do nothing.

### A prop stops responding after its spawner leaves

A prop's owner is fixed when each copy loads. If the prop is still there after the spawner left, every remaining copy runs as `Other`, so code gated on `Self` runs nowhere, and `Prop.GetCurrentProp().GetSpawner()` compares equal to `null`. Handle `OnPlayerLeft` for the spawner and freeze the prop, as shown on [Prop Scripting](prop-scripting.md#when-the-spawner-leaves).

## Serialization after a rebuild

### Public field reset after rebuild

A value you set in the Unity inspector reverts to the default after a CCK build. The field is `public` but of an unsupported type, or it is your own class or struct and one of its fields is not supported (one private field without `[SerializeField]`, one auto-property or one field of an unsupported type is enough to skip the whole type). Switch to a supported type, mark your type `[Serializable]` and `partial`, and fix its fields (see [Serialization](serialization.md#your-own-classes-and-structs)).

### Private field loses its inspector value

A private field starts at its default in the game instead of the value you set in the inspector. Give it `[SerializeField]`, as in Unity: that shows the field in the inspector and carries its value into the build. `[WasmSerialized]` on its own does not show the field in the inspector; it only carries whatever value the field holds in the editor when you build. Neither attribute saves values your script changes while it runs: the field goes back to the built value every time the content loads, so keep data that must survive a visit in [File Storage](file-storage.md).

### Public field unexpectedly keeps a value

The opposite case: a public field you meant as runtime state keeps the value it had in the editor, because public fields serialize by default. Add `[NonWasmSerialized]` to the field.

## World permissions

### The permission prompt never appears

The game shows at most one prompt per world load, and none when your request matches what the player already saved for this world. Check these in order:

1. The script is a world script. In a prop or avatar `WorldPermissions.Request` does nothing.
2. The request runs in `Start` or later. A request from `Awake`, or from the `OnWorldPermissionsChanged` call the world gets while loading, can be dropped.
3. Nothing else asked earlier in the same visit. Only the first request that opens the prompt counts.
4. The player has not already answered with exactly what you ask for. Delete `WasmPermissions.json` in the world's data folder to test the prompt again ([World Permissions](world-permissions.md#testing) says where it is).
5. `Request` did not throw. A domain in `HttpAllowedDomains` that does not start with `https://` throws `only https protocol is allowed in http api`.

### The prompt appears on every visit

The player's saved answer differs from your request, so every visit asks again. Either the player turned something off, or your `FileStorageStorageLimit` is not one of the slider's steps, so the saved value can never match. Ask for a step such as 64 KB, 1 MB or 4 MB, and see [World Permissions](world-permissions.md#asking) if you would rather ask only once.

### `OnWorldPermissionsChanged` never fires

The method name is misspelt (it is `OnWorldPermissionsChanged`), or the script is in a prop or in another player's copy of an avatar, where it does not run (the wearer's own copy of an avatar does get the world's event, see [World Permissions](world-permissions.md#props-and-avatars)). It also does not run when the player presses Ignore on the prompt. Both `void OnWorldPermissionsChanged()` and `void OnWorldPermissionsChanged(WorldPermissions granted)` work, private or public, and it runs once while the world loads even if nothing was asked. Give it no parameter or exactly one `WorldPermissions`: with any other parameter type the build still succeeds, but the call fails with an invalid cast every time the event arrives.

### `Player.GetUserId()` returns `00000000-0000-0000-0000-000000000000`

The player has not allowed User Identity for this world, or you read it inside the `OnWorldPermissionsChanged` call that follows the player pressing Apply, where it still answers with the previous choice. Read it a frame later.

## File storage

### `FileStorage` calls throw or do nothing

In a prop or avatar the calls do nothing and return empty values, without an error. In a world they throw "File Storage API is currently not permitted." until the player allows File Storage.

Move storage to a world script and let that script decide which client saves. In the world script, call `WorldPermissions.Request(...)` in `Start` and only use `FileStorage` once `OnWorldPermissionsChanged` reports `FileStorageApiAllowed`.

### The first save throws `ArgumentNullException`

The player allowed File Storage, but writing a file that does not exist yet throws `ArgumentNullException`, and so do `ReadFile`, `GetFileSize` and `DeleteFile` on a missing name. In the current game build that happens unless Read User Files (`FileStorageReadRawFiles`) is allowed too. Request both, and call `FileExists` before reading. CCK test mode in the editor does not show the problem, because CCK 4.0.3-Preview.2-WASM ships newer storage code than the game. [File Storage](file-storage.md#differences-in-the-current-game-build) lists every difference.

### Saves stop working after a while

A write throws "The directory size limit was reach..." or "The max file limit was reached...". The world's saved files, their headers and the game's own index file together would exceed the quota the player chose, or the world already has 1000 files. Overwrite files you no longer need with less data and reuse names instead of creating new files (an overwrite counts only the difference, and `DeleteFile` cannot remove a saved file in the current game build), keep data compact, or ask for a larger quota with `WorldPermissions.Request`. A player can also have lowered the quota on the world's Permissions page.

### A saved file cannot be found again

The name has characters outside ASCII, which the current game build saves but cannot find again, or two names differ only in characters Windows does not allow in file names (such as `/`), which are removed, so they are the same file. Keep file names short and ASCII.

## Networking

### `Networking.SendMessage` silently fails

You send a message and no other client receives it. The payload may be over 8113 bytes, or the queue over 256 KB, and `Networking.WillMessageBeDropped(size)` returns true in both cases (measure with `BufferWriter.Position`, not `Length`). Messages may be waiting because the burst allowance is used up, which `Networking.NetworkCloggedPercentage()` shows. Every ID in `playerIds` may belong to a player who left, or only to yourself. You may have expected to receive your own message, which needs `loopback: true`. Or the receiver's copy of the content had not loaded yet when the message arrived.

Depending on which it is, split the payload into chunks, send less often, refresh the player list, or have late copies ask for the state. [Networking](networking.md) has the full rules.

### Messages from an avatar never arrive

In the current game build the wearer's copy of an avatar cannot exchange messages with the other copies, because it ends up with a different network address. Put networked logic in a prop the avatar spawns. [Networking](networking.md#avatar-scripts) explains why.

### Handlers run on the wrong client

Logic you meant to run on one client runs on every client, or on none. Every client runs the same script, and only your code decides who is in charge. If you gate it with `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`, it never runs anywhere: in the current game build `GetInstanceOwner()` returns an object that is not a real player, so the comparison is false on every client.

Pick the authority yourself instead. Every client takes the player with the lowest network ID from `Player.GetAllPlayers()`, which gives the same answer everywhere, and returns early unless that player is `LocalPlayer.PlayerObject`. On receive, accept state only from that player. [Networking](networking.md#authority-patterns) has the helper and the join and leave handling. In a prop, gate on `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` so the spawner is the authority.

## UnityEvents

### UnityEvent calls do not reach the script

A button fires but the method in your script does not run. One of these is usually the reason:

| Cause | Fix |
| --- | --- |
| The method lacks `[ExternallyVisible]`. | Add it. Without it the build still rewires the call, but the script never finds the method. |
| The method is not `public`. | Make it public. |
| The method takes more than one parameter. Persistent calls pass zero or one argument. | Take one `int`, `float`, `string`, `bool` or `Object` argument, or none. |
| The call was not rewired at build time. | Build again through the CCK and look for the target in the `[RewireUnityEvents]` lines in the console. |

[Unity Events Rewiring](unity-events-rewiring.md) explains the rewiring and what the console lines mean.

## Asking for help

When you report an issue, include the CCK and Unity versions, the `CCKWasmProjectDescriptor` options you changed, and the exact error line from the Unity console (for build issues) or `Player.log` (for runtime issues; [Compiler Errors and Debugging](errors-and-debugging.md#where-the-log-is) says where to find it). A minimal script that shows the problem helps a lot, ideally compared against one of the [Examples](/wasm/examples/).

## Related

[Permissions](permissions.md) covers what a script may touch, [World Permissions](world-permissions.md) the prompt and its answers, [File Storage](file-storage.md) the storage quirks, and [Unity Events Rewiring](unity-events-rewiring.md) how persistent calls reach a script.
