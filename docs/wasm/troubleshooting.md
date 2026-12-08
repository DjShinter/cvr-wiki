---
title: Troubleshooting
description: The build and runtime problems CVR WASM authors run into most often, how to recognise them and how to fix them.
tags: [wasm, troubleshooting]
---

These are the failures people actually hit when writing CVR WASM scripts, with what you see, why it happens and what to change. They are grouped by when they show up: at build time (Unity and the CCK publish step), at runtime inside CVR, and as logic problems with permissions, serialization, networking and storage.

For every validator id, the C# compiler errors with their ChilloutVR causes, and where the game log is and which lines to search for, see [Compiler Errors and Debugging](errors-and-debugging.md).

## Build-time

### First CCK build hangs at "Installing..."

The progress bar sits on "Installing .NET SDK" or "Installing WASI SDK" for more than a few minutes on your first build. That first build downloads the .NET SDK, the WASI SDK and the CCK WASM module into `ChilloutVR/CVRBuildTools/` under your local application data folder, so some wait is normal. Let it finish once and later builds are cached. If the download really is stuck, delete the partial `local-dotnet/` / `wasi-sdk/` folders and retry, and `WasmBuildUtility.EnsureDotnetInstalled` will download them again.

### `error CS0103` inside a WasmBehaviour subclass

Unity's Console shows `The name 'Foo' does not exist in the current context` for a type that is clearly imported. The WASM publish uses `Microsoft.NET.Sdk` with the CCK WASM module's shim assemblies, not Unity's full `UnityEngine` DLL, so types outside the shim (for example `UnityEngine.Application`) fail at the dotnet publish step even though Unity's in-editor compile accepted them. Remove the usage or replace it with a bound alternative; [Not Exposed](api/not-exposed.md) lists what is missing.

### `error NETSDK1005`: No matching frameworks

When dotnet publish complains about the target framework, the installed dotnet version does not match the one pinned in `WasmBuildUtility.DotnetVersion` (`10.0.100-preview.5.25277.114` as of the current CCK). Delete the `local-dotnet` folder inside `CVRBuildTools` and let the build reinstall the exact version.

### `WasmCompilationException: Failed To Compile Wasm`

The CCK build fails with this exception and one or more `error` lines just above it, usually `error CS*`. The exception text also gives the exit code of `dotnet publish` and repeats every output line that is not a warning. It means your script has compile errors on the WASM side, so scroll up in the Unity console to the error lines and fix those. The usual ones are an unbound API (see above), an unresolved generic method needing reflection under `IlcDisableReflection=true`, and `async void` methods returning `Task` out of `Update` / event handler scope.

### ILC complains about reflection

You get `IL2026` / `IL3050` / `IL3002` warnings-as-errors about "Using dynamic code". Something in your code needs runtime reflection, and the default csproj has `<IlcDisableReflection>true</IlcDisableReflection>`. The better fix is to remove the reflection, since the Unity binding surface almost never needs it. The alternative is to set `CCKWasmProjectDescriptor.enableReflection = true`, but the module grows significantly if you do.

## Runtime: errors visible in the CVR log

Every exception a binding forwards to your script is also logged by the host as `<import> threw <Type>, dispatching to the wasm module to handle.`, so the CVR log tells you the import name, for example `Transform_set_position_1`.

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`

You wrote to an object outside your content root, such as another player's avatar, or a world object from a prop. Reads work on external objects, but writes need a reference to a child of your own root. If the target scope is `None`, the object is part of a prefab asset, and you need an instance in the scene instead.

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`

The call only works on the client that owns the content, which for a prop is the spawner; `Prop.Destroy` is one example. Check `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` before calling, or send a network message to the owner and let it make the call.

### Every Unity call throws in an avatar script

An avatar script throws `WasmAccessDeniedException` with "this script runs as None", even for getters like `transform.position`, while the same script works in the CCK test mode and in props. The client resolves avatar roots to object and owner context `None`, and no access mask accepts `None` (see [Permissions](permissions.md#layer-2-the-script-context)). There is no fix from script in this build. Keep avatar logic to calls without access checks, or move it to a prop or world.

### The script silently does nothing

A call has no effect and nothing is logged. The usual causes:

| Cause | Check |
| --- | --- |
| The function is world-only and you are in a prop or avatar. The prop linker lacks it, so the import was filled with an empty stub. | [Bindings Surface](api/bindings-surface.mdx) and [Architecture](architecture.md#what-only-the-world-linker-has). |
| The function is not bound at all in this client. | Look for the type's binder in the game (for example `WasmScripting.Bindings.UnityEngine.TransformLinks`), the compatibility binder `WasmScripting.Bindings.Legacy2022.Legacy2022Links`, or the CVR binder classes (`PlayerBindings` and friends). |
| Only some overloads are bound for props and avatars, and you called another one. In the current game build that applies to `new Texture2D(...)` and `Graphics.DrawMeshInstanced`, where props only get the overload that the Unity 2022 compatibility imports add. | The member's badge on its [Type Reference](api/types/) page names the overload that works. |
| The CCK module declares the API but the game binds nothing for it (`CVR.CVRClone`). | [Not Exposed](api/not-exposed.md#in-the-module-but-not-callable). |
| A stubbed call returned an object. The stub returns handle `0`, which is not null, so your null check passes and the next call on it fails or acts on an unrelated object. | Check the content type before the call, not the result after it. |
| An event method name does not match `UnityEvents` or `GameEvents` exactly. | Use `OnWorldPermissionsChanged`, not `OnPermissionsResult`. |
| A UnityEvent persistent call was not rewired. | Make sure the target is a `WasmBehaviour` subclass and rebuild. |
| A guard clamped the value, for example `Light.cullingMask` drops layers 13 to 15 and shadow distance is clamped. | [Limits](limits.md#guards). |

In general, match your event names against the `WasmScripting.Enums.UnityEvents` and `GameEvents` enums and your calls against the binding lists, and wrap world-only code in `#if CVR_SCRIPTING_CONTEXT_WORLD`.

### `TrapException` in the log

Either the call ran past its compute budget, or the guest trapped (out-of-bounds memory, unreachable, an unhandled guest exception). What happens next depends on when it trapped. A trap during load or behaviour creation marks the VM crashed and no more events run. A trap in a later event is logged and the VM keeps running, so an overrun in `Update` repeats every frame.

Split heavy work across frames, avoid long loops over players or scene objects, and catch expected exceptions inside your handlers. Props and avatars have at most 50 ms per call and 50 ms of compute per second, and worlds 200 ms per call and 200 ms per second (see [Limits](limits.md#compute-budget)).

### `InvalidOperationException` from a texture, shader or physics call

A guard rejected the arguments. The guards refuse textures over 16384 pixels or 1 GiB, uninitialized textures, global shader properties without a `_CCK`, `_AudioTexture` or `_Udon` prefix, gravity over 1000, and non-finite values. Stay inside the numbers on [Limits](limits.md#guards).

### `OnWorldPermissionsChanged` never fires

The user toggles a permission in the CVR UI and your script does not react. Either the method name does not match the enum exactly, or the method is static or has parameters. Private is fine, because the scanner uses `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`, but this event expects zero parameters. Confirm the signature is exactly `void OnWorldPermissionsChanged()`.

## Runtime: silent behaviour changes after rebuild

### Public field reset after rebuild

A value you set in the Unity inspector reverts to the default after a CCK build. The field is `public` but of an unsupported type, or the containing class lacks `[WasmSerialized]`. Switch to a supported type (see [Serialization](serialization.md)), or add `[WasmSerialized]` to the class if it is a custom type.

### Private field resets on every load

A private counter or cache that should persist across script reloads starts at 0 again, because private fields are not serialized by default. Add `[WasmSerialized]` to the field.

### Public field unexpectedly persists

The opposite case: a UI-state or debug counter refuses to reset, because public fields serialize by default. Add `[NonWasmSerialized]` to the field.

## Networking

### `Networking.SendMessage` silently fails

You call `Networking.SendMessage(...)` and no remote client receives it. Several things cause this. The payload may be over 8113 bytes, or the queue over 256 KB, and `Networking.WillMessageBeDropped(size)` returns true in both cases. The burst budget may be used up, which you can see with `Networking.NetworkCloggedPercentage()`; back off while it is high. Every ID in `playerIds` may belong to a player who left, or only to yourself. Or you expected to receive your own broadcast, which needs `loopback: true`.

Depending on which it is, split the payload into chunks, send less often, or refresh the player list. [Networking](networking.md) has the full drop rules.

### Handlers fire on the wrong client

Logic you meant to run on one client runs on every client, or on none. Every client runs the same script, and only your code decides who is authoritative. If you gate it with `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`, it never runs anywhere: in the current game build `GetInstanceOwner()` is a placeholder that returns no real player, so the comparison is false on every client.

Pick the authority yourself instead. Every client takes the player with the lowest network id from `Player.GetAllPlayers()`, which gives the same answer everywhere, and early-returns unless that player is `LocalPlayer.PlayerObject`. On receive, accept state only from that player. [Networking](networking.md#authority-patterns) has the helper and the join and leave handling. In a prop, gate on `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` so the spawner is the authority.

## File storage

### `FileStorage` calls throw or do nothing

In a prop or avatar the functions do not exist (empty stubs, no exception). In a world they throw "File Storage API is currently not permitted." until the user approves `FileStorageApiAllowed`.

From an avatar or prop script, move the file storage to a world script and let that script decide which client saves. In a world script, call `WorldPermissions.Request(...)` once in `Start` and gate `FileStorage` calls on `CurrentPermissions.FileStorageApiAllowed`.

### The first save throws `ArgumentNullException`

The user granted file storage, but writing a file that does not exist yet throws `ArgumentNullException`, and so do `ReadFile`, `GetFileSize` and `DeleteFile` on a missing name. In the current game build the lookup for a name with no file comes back empty unless `FileStorageReadRawFiles` is also granted. Request `FileStorageReadRawFiles = true` together with `FileStorageApiAllowed`, and check `FileExists` before reading. CCK test mode in the editor does not show the problem, because CCK 4.0.3-Preview.2-WASM ships newer storage code than the game build. [File Storage](file-storage.md#differences-in-the-current-game-build) lists every difference.

### Quota exceeded

Writes start failing once the world gets close to its quota. The total bytes in the world's `LocalStorage` folder would exceed `FileStorageStorageLimit`, or the world already has 1000 files. Delete files before writing, or ask for a higher quota by sending `WorldPermissions.Request` again with a larger `FileStorageStorageLimit`.

## UnityEvent rewiring

### Persistent call doesn't reach the script

The Unity button fires but the method does not run inside WASM. One of these is usually the reason:

| Cause | Fix |
| --- | --- |
| The persistent call target is still the `WasmBehaviour` type instead of the runtime replacement. Check the inspector after build: the target should say `WasmRuntimeBehaviour`. | Rebuild through the CCK to run the rewiring again. |
| The method isn't `public` on the script. The rewrite code path assumes public methods. | Make the method public. |
| The method has multiple parameters. Only single-argument (or void) methods can be rewired. | Pack multi-argument calls into a struct passed through a single string/bytes argument. |

## Asking for help

When you report an issue, include the CCK and Unity versions, the `CCKWasmProjectDescriptor` toggles you used, and the exact error line from the Unity console (for build issues) or `Player.log` (for runtime issues; [Compiler Errors and Debugging](errors-and-debugging.md#where-the-log-is) says where to find it). A minimal repro script helps a lot, ideally diffed against one of the [Examples](/wasm/examples/).

## Related

[Permissions](permissions.md) covers the linker split and access checks, [World Permissions](world-permissions.md) the request and approve flow, and [Unity Events Rewiring](unity-events-rewiring.md) how persistent calls are rewired.
