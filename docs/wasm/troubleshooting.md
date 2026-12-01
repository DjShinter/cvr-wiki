---
title: Troubleshooting
description: Common build and runtime errors when authoring CVR WASM scripts, with fixes.
tags: [wasm, troubleshooting]
---

TL;DR: Concrete failure modes, how to spot them, and what to change, grouped by phase: build time (Unity and CCK publish), runtime (inside CVR), and logic errors (permissions, serialization, networking, storage).

For every validator id, the C# compiler errors with their ChilloutVR causes, where the game log is and which log lines to search for, see [Compiler Errors and Debugging](errors-and-debugging.md).

## Build-time

### First CCK build hangs at "Installing..."

**Symptom**: progress bar stuck on "Installing .NET SDK" or "Installing WASI SDK" for more than a few minutes on the first build.

**Cause**: the first build downloads the .NET SDK, the WASI SDK and the CCK WASM module into `ChilloutVR/CVRBuildTools/` under your local application data folder.

**Fix**: Let it finish once; subsequent builds are cached. If the download is genuinely stuck, delete the partial `local-dotnet/` / `wasi-sdk/` folders and retry: `WasmBuildUtility.EnsureDotnetInstalled` will redownload.

### `error CS0103` inside a WasmBehaviour subclass

**Symptom**: Unity's Console shows `The name 'Foo' does not exist in the current context` for a type that's clearly imported.

**Cause**: the WASM publish uses `Microsoft.NET.Sdk` with the CCK WASM module's shim assemblies, not Unity's full `UnityEngine` DLL. Types outside the shim (for example `UnityEngine.Application`) fail at the dotnet publish step even if Unity's in-editor compile accepted them.

**Fix**: Remove the usage, or replace with a bound alternative. See [Not Exposed](api/not-exposed.md).

### `error NETSDK1005`: No matching frameworks

**Symptom**: dotnet publish complains about the target framework.

**Cause**: the installed dotnet version doesn't match the version pinned in `WasmBuildUtility.DotnetVersion` (`10.0.100-preview.5.25277.114` as of the current CCK).

**Fix**: delete the `local-dotnet` folder inside `CVRBuildTools` and let the build reinstall the exact version.

### `WasmCompilationException: Failed To Compile Wasm`

**Symptom**: CCK build fails with this exception and one or more `error CS*` lines just above.

**Cause**: your script has compile errors on the WASM side.

**Fix**: scroll up in the Unity console to the `error CS*` lines; fix them. Common ones are an unbound API (see above), an unresolved generic method needing reflection under `IlcDisableReflection=true`, and `async void` methods returning `Task` out of `Update` / event handler scope.

### ILC complains about reflection

**Symptom**: `IL2026` / `IL3050` / `IL3002` warnings-as-errors about "Using dynamic code".

**Cause**: something in your code needs runtime reflection, and the default csproj has `<IlcDisableReflection>true</IlcDisableReflection>`.

**Fix**: remove the reflection (preferred: the Unity binding surface almost never needs it), or set `CCKWasmProjectDescriptor.enableReflection = true`. Module size grows significantly with the second option.

## Runtime: errors visible in the CVR log

Every exception a binding forwards to your script is also logged by the host as `<import> threw <Type>, dispatching to the wasm module to handle.`, so the CVR log shows the import name, for example `Transform_set_position_1`.

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`

**Cause**: you wrote to an object outside your content root, such as another player's avatar or a world object from a prop.

**Fix**: hold references only to children of your own root for writes. Reads work on external objects. If the target scope is `None`, the object is part of a prefab asset; use an instance in the scene instead.

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`

**Cause**: the call only works on the client that owns the content. For props that is the spawner. `Prop.Destroy` is an example.

**Fix**: check `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` before calling, or send a network message to the owner.

### Every Unity call throws in an avatar script

**Symptom**: an avatar script throws `WasmAccessDeniedException` with "this script runs as None", even for getters like `transform.position`. The same script works in the CCK test mode and in props.

**Cause**: the client resolves avatar roots to object and owner context `None`, and no access mask accepts `None`. See [Permissions](permissions.md#layer-2-the-script-context).

**Fix**: none from script in this build. Keep avatar logic to calls without access checks, or move it to a prop or world.

### The script silently does nothing

**Symptom**: a call has no effect and nothing is logged.

**Causes**:

| Cause | Check |
| --- | --- |
| The function is world-only and you are in a prop or avatar. The prop linker lacks it, so the import was filled with an empty stub. | [Bindings Surface](api/bindings-surface.mdx) and [Architecture](architecture.md#what-only-the-world-linker-has). |
| The function is not bound at all in this client. | Look for the type's binder in the game (for example `WasmScripting.Bindings.UnityEngine.TransformLinks`) or the CVR binder classes (`PlayerBindings` and friends). |
| Only some overloads are bound for props and avatars, and you called another one (`new Texture2D(w, h)` or the short `Graphics.DrawMeshInstanced` overloads in a prop). | The member's badge on its [Type Reference](api/types/) page names the overload that works. |
| The CCK module declares the API but the game binds nothing for it (`CVR.CVRClone`). | [Not Exposed](api/not-exposed.md#in-the-module-but-not-callable). |
| A stubbed call returned an object. The stub returns handle `0`, which is not null, so your null check passes and the next call on it fails or acts on an unrelated object. | Check the content type before the call, not the result after it. |
| An event method name does not match `UnityEvents` or `GameEvents` exactly. | Use `OnWorldPermissionsChanged`, not `OnPermissionsResult`. |
| A UnityEvent persistent call was not rewired. | Make sure the target is a `WasmBehaviour` subclass and rebuild. |
| A guard clamped the value, for example `Light.cullingMask` drops layers 13 to 15 and shadow distance is clamped. | [Limits](limits.md#guards). |

**Fix**: match against the `WasmScripting.Enums.UnityEvents` and `GameEvents` enums and the binding lists, and wrap world-only code in `#if CVR_SCRIPTING_CONTEXT_WORLD`.

### `TrapException` in the log

**Cause**: the call ran past its compute budget, or the guest trapped (out-of-bounds memory, unreachable, an unhandled guest exception).

**What happens**: a trap during load or behaviour creation marks the VM crashed and no more events run. A trap in a later event is logged and the VM keeps running, so an overrun in `Update` repeats every frame.

**Fix**: split heavy work across frames, avoid long loops over players or scene objects, and catch expected exceptions inside your handlers. Props and avatars have at most 50 ms per call and 50 ms of compute per second; worlds 200 ms per call and 200 ms per second. See [Limits](limits.md#compute-budget).

### `InvalidOperationException` from a texture, shader or physics call

**Cause**: a guard rejected the arguments: textures over 16384 pixels or 1 GiB, uninitialized textures, global shader properties without a `_CCK`, `_AudioTexture` or `_Udon` prefix, gravity over 1000, non-finite values.

**Fix**: stay inside the limits on [Limits](limits.md#guards).

### `OnWorldPermissionsChanged` never fires

**Symptom**: user toggles a permission in the CVR UI; your script doesn't react.

**Causes**: the method name doesn't match the enum exactly (it must be `void OnWorldPermissionsChanged()`), or the method is static, private-but-with-attribute-required-to-detect, or has parameters. The scanner uses `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic` so private is fine; but it expects zero parameters for this event.

**Fix**: confirm the signature: `void OnWorldPermissionsChanged()`.

## Runtime: silent behaviour changes after rebuild

### Public field reset after rebuild

**Symptom**: a value you set in the Unity inspector reverts to the default after a CCK build.

**Cause**: the field is `public` but of an unsupported type, or the containing class lacks `[WasmSerialized]`.

**Fix**: either use a supported type (see [Serialization](serialization.md)) or add `[WasmSerialized]` to the class (if it's a custom type).

### Private field resets on every load

**Symptom**: a private counter / cache that should persist across script reloads starts at 0 again.

**Cause**: private fields are **not** serialized by default.

**Fix**: add `[WasmSerialized]` to the field.

### Public field unexpectedly persists

**Symptom**: a UI-state or debug counter refuses to reset.

**Cause**: public fields serialize by default.

**Fix**: add `[NonWasmSerialized]` to the field.

## Networking

### `Networking.SendMessage` silently fails

**Symptom**: you `Networking.SendMessage(...)` but no remote client receives it.

**Causes**: the payload is over 8113 bytes, or the queue is over 256 KB (`Networking.WillMessageBeDropped(size)` returns true in both cases). The burst budget may be used up; check `Networking.NetworkCloggedPercentage()` and back off while it is high. Every ID in `playerIds` may belong to a player who left, or only to yourself. Or you expected to receive your own broadcast, which needs `loopback: true`.

**Fix**: split the payload into chunks, send less often, or refresh the player list. See [Networking](networking.md).

### Handlers fire on the wrong client

**Symptom**: what you meant as "only the instance owner authorizes" runs on every client.

**Cause**: every client runs the same script. Only you, in code, decide who is authoritative.

**Fix**: early-return in the handler unless `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`.

## File storage

### `FileStorage` calls throw or do nothing

**Cause**: in a prop or avatar the functions do not exist (empty stubs, no exception). In a world they throw "File Storage API is currently not permitted." until the user approves `FileStorageApiAllowed`.

**Fix**: in an avatar or prop script, move file storage to a world script, or network a "save this" message to the world instance owner. In a world script, call `WorldPermissions.Request(...)` once in `Start` and gate `FileStorage` calls on `CurrentPermissions.FileStorageApiAllowed`.

### Quota exceeded

**Symptom**: writes fail once the world has accumulated near its quota.

**Cause**: total bytes in the world's `LocalStorage` folder would exceed `FileStorageStorageLimit`, or the world already has 1000 files.

**Fix**: delete files before writing, or request a higher quota by resending `WorldPermissions.Request` with a larger `FileStorageStorageLimit`.

## UnityEvent rewiring

### Persistent call doesn't reach the script

**Symptom**: the Unity button fires but the method doesn't run inside WASM.

| Cause | Fix |
| --- | --- |
| The persistent call target is still the `WasmBehaviour` type instead of the runtime replacement. Check the inspector after build: target should say `WasmRuntimeBehaviour`. | Rebuild via the CCK to re-run rewiring. |
| The method isn't `public` on the script. The rewrite code path assumes public methods. | Make the method public. |
| The method has multiple parameters. Only single-argument (or void) methods are rewireable. | Pack multi-arg calls into a struct passed through a single string/bytes argument. |

## Asking for help

When reporting an issue, include the CCK and Unity versions, the `CCKWasmProjectDescriptor` toggles you used, and the exact error line from the Unity console (for build issues) or `Player.log` (for runtime issues; [Compiler Errors and Debugging](errors-and-debugging.md#where-the-log-is) says where to find it). Add a minimal repro script, ideally diffed against one of the [Examples](/wasm/examples/).

## Related

See [Permissions](permissions.md) for the linker split and access checks, [World Permissions](world-permissions.md) for the request/approve flow, and [Unity Events Rewiring](unity-events-rewiring.md) for persistent call mechanics.
