---
title: Compiler Errors and Debugging
description: The errors a ChilloutVR WASM script can run into, from validator ids to Unity build failures and game log lines, and how to track each one down.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
---

A WASM script can fail in three places. The cvr.wiki validator reports C# compiler ids (`CS` and `WASM`) and ChilloutVR ids (`CVR`), the Unity console shows what went wrong when the CCK builds the module, and the game's `Player.log` records what happens at runtime. Fix every validator error first, then read the Unity console for build failures. When a script compiles but does not work, grab `Player.log` before you restart the game.

## Where errors come from

A script goes through three checks on its way into the game, and each one reports problems somewhere different.

| Stage | Where you see it | Ids or markers | What it catches |
| --- | --- | --- | --- |
| 1. Validator | [Script Validator](validator.mdx), `POST https://cvr.wiki/api/validate`, or the `validate_script` MCP tool | `CS####`, `WASM####` (source `roslyn`) and `CVR####` (source `cvr`) | C# errors from a real compile against the CCK WASM module 0.0.86 and its source generator, and ChilloutVR rules: unbound APIs, world-only calls in props and avatars, stripped components, missing `partial` or `[ExternallyVisible]`. |
| 2. CCK build in Unity | Unity Console, then a "Script Compilation Failed" dialog | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | The same compiler errors against all the scripts the build collects, plus toolchain download and install problems. |
| 3. Game runtime | `Player.log` in the game's data folder | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` and others | Access checks, compute budget overruns, guards, missing modules, world permissions, network failures, and your own `Debug.Log` output. |

Work through them in order. A script that fails the validator also fails the CCK build, and a script that builds can still do nothing at runtime, which leaves the game log as the only place to look once the first two are clean.

## ChilloutVR checks (CVR ids)

The validator emits these ids with `source: "cvr"`, and an id never changes meaning. In auto mode each check has the first severity listed. When you pick a content type (`world`, `prop` or `avatar`), the content type checks (`CVR0101` to `CVR0104`) are raised to the second one.

| Id | Severity | Meaning | Fix |
| --- | --- | --- | --- |
| `CVR0001` | Error | Unbalanced `{` `(` `[`, or an unterminated string, interpolated string, char literal or block comment. | Close the bracket or literal the message points at. Later errors often disappear with it. |
| `CVR0002` | Error | A `using` for a namespace the sandbox does not have, for example `System.IO`, `System.Net` or `System.Runtime.InteropServices`. | Remove the `using` and the code that needs it. See [Not Exposed](api/not-exposed.md) for replacements. |
| `CVR0003` | Error | A type the sandbox does not have, such as `UnityEngine.Application` or `System.IO.File`. | Use a bound alternative, for example `FileStorage` in a world instead of `File`. |
| `CVR0004` | Error | `[DllImport]`. The module cannot load native libraries. | Remove it. There is no native interop. |
| `CVR0005` | Warning | Reflection: `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` or `dynamic`. The default build sets `IlcDisableReflection`. | Replace with a `switch` or a delegate table, or turn on `enableReflection` on the `CCKWasmProjectDescriptor` and accept a larger module. |
| `CVR0006` | Error | A class inherits `MonoBehaviour`. | Inherit `WasmScripting.WasmBehaviour` instead. |
| `CVR0007` | Warning | No class in the file inherits `WasmBehaviour`, so the build scanner finds nothing to run. | Fine for a helper file. Otherwise make the script class a `WasmBehaviour`. |
| `CVR0008` | Warning | A `WasmBehaviour` class or a `[WasmSerialized]` type is not `partial`. | Declare it `public partial class`. For a `WasmBehaviour` the compile also fails with `CS0260`. |
| `CVR0009` | Warning | A Unity event that WASM never dispatches, such as `OnGUI` or `OnApplicationQuit`. It is an empty stub on `WasmBehaviour`. | Move the logic to an event that is dispatched. See [Events](events.md). |
| `CVR0010` | Info | Lists the Unity events the script implements. | Nothing to fix. Check that every event you expect is listed; a misspelt name is missing here. |
| `CVR0011` | Info | Lists the game events the script implements. | Same as `CVR0010`. |
| `CVR0012` | Error | A call to a member of a CVR API type that the CCK stubs do not have, with the methods that exist and the closest match. | Use one of the listed methods. Do not invent helpers. |
| `CVR0013` | Warning | A member of a bound Unity type that the game's binder does not expose, with the closest match. | Fix the typo or pick a bound member from the [Bindings Surface](api/bindings-surface.mdx). |
| `CVR0014` | Warning | A local variable whose type is not bound, not in the CCK and not declared in the script. | Add the missing `using`, or check the type with all your scripts together (see `CS0246` below). |
| `CVR0015` | Warning | The same for a field. | Same as `CVR0014`. |
| `CVR0016` | Info | A private field without `[WasmSerialized]`. It is not kept across serialization. | Add `[WasmSerialized]` if the value must survive; otherwise ignore. See [Serialization](serialization.md). |
| `CVR0017` | Warning | A UI type with no binder of its own, such as `UnityEngine.UI.Button` or `TMP_InputField`. | Wire the UI to the script with persistent UnityEvents in the inspector and do not call its methods from the script. |
| `CVR0018` | Info | A public, non static `void` method with at most one argument that is not an event. If a UnityEvent calls it, it needs `[ExternallyVisible]`. | Add `[ExternallyVisible]` to every method a button, toggle or `CVRInteractable` calls. |
| `CVR0019` | Warning | `[ExternallyVisible]` on a method that is not public. | Make it `public`. |
| `CVR0020` | Warning | `[ExternallyVisible]` on a method with more than one argument. Persistent calls pass zero or one. | Take one `int`, `float`, `string`, `bool` or `Object` argument. |
| `CVR0021` | Warning | A method named in `TriggerScriptEvent("Name")` or `SendCustomEvent("Name")` lacks `[ExternallyVisible]`, so name dispatch cannot find it. | Add `[ExternallyVisible]`. |
| `CVR0101` | Warning, Error | A world-only API used in a prop or avatar. It loads, does nothing and returns defaults. | Wrap it in `#if CVR_SCRIPTING_CONTEXT_WORLD` or move the logic to a world. |
| `CVR0102` | Warning, Error | A component type that is stripped from this content type, so `GetComponent` never finds one. | Use a component that is on the allow list for the content type. |
| `CVR0103` | Info, Error | An API that throws in this content type. In the current game build that is every member with an access check in an avatar script. | Avoid the call in that content type. See [Permissions](permissions.md). |
| `CVR0104` | Info, Warning | A component that is kept only on your own avatar. | Expect it to be missing on other players' copies. |
| `CVR0105` | Info, Warning | A member of which only some overloads are bound for props and avatars. No member has such a split in the current game build, so you should not see it today. | Use the overload the type page names, or move the call to a world script. |

The response's `success` is false as soon as any diagnostic from either source has severity error. The CVR checks read one file at a time, so a type declared in another of your scripts shows up as `CVR0014` or `CVR0015` unless you send all the files together in `files`.

## C# compiler errors

The `roslyn` diagnostics come from compiling the script with the CCK WASM module, which makes them the same errors Unity prints during the CCK build. These are the ones creators hit most often, with real messages from the validator and the ChilloutVR reason behind each.

| Id | Message (shortened) | ChilloutVR cause | Fix |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | The CCK source generator adds a second `partial` half to every `WasmBehaviour` for serialization and event dispatch. | Write `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | A typo, or a member the shim assemblies do not have. Shows up with `CVR0013` and a suggestion. | Use the suggested member, or check the [Bindings Surface](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | A static member that the CVR API type does not have. Shows up with `CVR0012`, which lists the real methods. | Pick a listed method. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | A missing `using`, or a type declared in another of your scripts that was not part of the compile. | Add the `using`. In the validator send every script in `files`. In Unity, make sure the other script is on a `WasmBehaviour` in the hierarchy or listed in `includedScripts` on the `CCKWasmProjectDescriptor`; helper classes that are not behaviours must be listed there. |
| `CS0103` | The name 'Application' does not exist in the current context | An undeclared variable, or a Unity type the shim does not have. Unity's own editor compile accepts it, but the WASM compile does not. Shows up with `CVR0003` for sandbox types. | Declare the variable, or replace the type with a bound one. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | A plain type error, often from a guessed return type of a CVR method. | Check the signature in [CVR Host Functions](api/cvr-bindings.md) and convert explicitly. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Unity events on `WasmBehaviour` are found by name, not overridden. | Remove `override` and write `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | The class inherits `MonoBehaviour`, whose shim has no parameterless constructor. Shows up with `CVR0006`. It also appears for a `[WasmSerialized]` type whose only constructor takes parameters, because the generated code calls `new T()`. | Inherit `WasmBehaviour`, or add a public parameterless constructor to the serialized type. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | A private parameterless constructor on a `[WasmSerialized]` type. Shows up with `WASM0001`. | Make the constructor public. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | Reported by the CCK source generator for a `WasmBehaviour` or `[WasmSerialized]` type whose parameterless constructor is not accessible. The game creates behaviours with `new T()`. | Remove the constructor or make it public. Put setup code in `Awake` or `Start` instead of a constructor. |

Warnings such as `CS0169` (a field is never used) do not stop the build. `WASM0001` is the only generator id the CCK WASM module 0.0.86 defines.

## Build errors in Unity

When you build or upload content, the CCK collects the scripts, installs the toolchain if needed and runs `dotnet publish`. [Build Pipeline](build-pipeline.md) describes the steps and the generated project; this section is about what you see when something goes wrong.

The progress bar names the step. "Installing .NET SDK", "Installing WASI SDK" and "Installing CCK Wasm Module" are one time downloads into `ChilloutVR/CVRBuildTools/` under your local application data folder. "Compiling Wasm" with "Compiling Scripts" is the compile itself, and "Importing Compiled Wasm Module" means it finished.

`WasmBuildUtility` in `Assembly-CSharp-Editor.dll` reads the compiler output, both standard output and standard error, line by line. A line containing `: warning ` is logged as a warning. A line containing `: error ` is logged as an error, whatever its id, so `error CS`, `error NETSDK` and `error WASM0001` from the source generator all count. The build fails when it saw an error line or when `dotnet publish` exits with a code other than 0. It then throws `WasmCompilationException` with the exit code and every output line that is not a warning, followed by a dialog titled "Script Compilation Failed" that says "Check logs for more info." The dialog never tells you the cause; that is in the red lines and in the exception text.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Look up the id in the tables above, or paste the script into the validator, which reports the same error with its line and column.

Output lines that are neither warnings nor errors stay out of the console unless you turn on "Verbose Wasm Build" in the Settings tab of the CCK control panel, but they are part of the exception text when the build fails. If the compile succeeds and `Assets/WasmModule.wasm` is still missing or fails to import, the build stops with a `FileNotFoundException` that names the file.

Before CCK 4.0.3-Preview.2-WASM the CCK only treated `error CS` and `error NETSDK` lines as errors and ignored the exit code. A `WASM0001` error then let the build carry on with whatever `Assets/WasmModule.wasm` was already there, so content built with an older CCK can ship a stale module or none. If a script change has no effect in game, or the game logs `No WasmModuleAsset found`, rebuild with the current CCK.

Download problems show up as `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` or `Failed to install latest CCK Wasm Module`, followed by the exception (usually a network error from the download) and the same dialog. Check that the editor can reach `dot.net`, `github.com` and `files.chilloutvr.net`, then build again. The CCK checks the exit code of the .NET install script and of the `tar` call that unpacks the WASI SDK, and a failed one throws an exception that quotes the command, its exit code and its output. If an install still leaves a broken folder behind, delete the `local-dotnet` folder inside `CVRBuildTools` and build again, and do the same with `wasi-sdk` or `CCKWasmModule` if those are the broken ones. The CCK only installs the toolchain in Windows and Linux editors. For a first build that hangs, or `NETSDK1005`, see the [build-time section of Troubleshooting](troubleshooting.md#build-time).

During the build the CCK also logs one `[RewireUnityEvents]` line for every persistent UnityEvent call that targets a script, for example `Door.Open() -> TriggerScriptEvent`. If a button does nothing, look for its target here: a line ending in `-> no-op (disabled)` or an `Unhandled argument mode` warning explains it. [Unity Events Rewiring](unity-events-rewiring.md) covers the rewiring itself.

In CCK test mode the module runs inside the editor and its `Debug.Log` output appears in the Unity Console. That is fine for quick checks, but confirm in the game, because ownership and access checks work differently there, avatar scripts in particular ([Permissions](permissions.md) explains why).

## Runtime debugging in the game

Once the content is in the game, everything the host and your script report goes to Unity's player log. [Game Logs](/logs/) covers the log in general; this section focuses on what WASM scripts leave in it.

### Where the log is

The current game build writes `Player.log` into Unity's persistent data path, which for ChilloutVR is the `ChilloutVR\ChilloutVR` folder under `AppData\LocalLow`. The game's own error messages refer to it as `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| System | Folder |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux with Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` inside the Steam library that holds the game |

Unity starts a new `Player.log` every time the game launches and renames the previous one to `Player-prev.log`, so collect the log before you restart. If you already restarted once, the session with the problem is in `Player-prev.log`. After a second restart it is gone.

### Opening the logs folder

The main menu has a button for this. Open Settings, choose the Support category and press "Open Logs Folder", and on Windows Explorer opens with `Player.log` selected. Under Proton the button runs Wine's own Explorer, which may not open your desktop's file manager, so it is easier to go to the folder above directly.

### What the log looks like

Lines from the game's own logger carry a timestamp and the reporting method, for example `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Lines from Unity's `Debug` class have no timestamp and are often followed by a few stack trace lines.

`Debug.Log`, `Debug.LogWarning` and `Debug.LogError` are bound in every content type and pass your text unchanged to Unity's `Debug.Log`, `LogWarning` and `LogError`. Nothing in the line says which script wrote it, so start every message with a tag you can search for, such as `[Door]`. It also pays to log the values you depend on (owner context, player ids, the result of `WorldPermissions.CurrentPermissions`) instead of just "got here".

When a binding throws, the host logs `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` with the full exception and then passes the exception into your script, where you can catch it. The import name (`FileStorage_fn_FileExists_1`, for example) tells you which API failed. If the script does not catch it, the message is usually printed a second time right after, prefixed with a hex address.

### Log lines to search for

| Search for | Meaning | What to do |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | The world's module is being set up. | If it is missing in a world with scripts, the world has no `WasmVMAnchor`; rebuild. |
| `Registering wasm for` | A prop or avatar with a module is being set up. | If it is missing, the prop or avatar was uploaded without a module. |
| `No WasmModuleAsset found on` | The content has a `WasmVMAnchor` but no module. No script on it runs. | Rebuild with the current CCK and fix every error it reports (see above). |
| `World processing was done late, WASM will not be available for this world.` | The host skipped WASM setup for the whole world. | Not caused by the script. Rejoin the world. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException`: the script wrote to an object outside its own content root. | Only modify objects under your own root. See [Permissions](permissions.md). |
| `requires Self owner context, this script runs as Other` | The call only works on the owning client, such as the prop's spawner. | Check `WasmUtils.GetOwnerContext()` first, or send a network message to the owner. |
| `this script runs as None` | An avatar script hit an access check. In the current game build these all fail. | Keep avatar logic to calls without access checks, or move it to a prop or world. |
| `File Storage API is currently not permitted.` | A world called `FileStorage` before the user approved it. | Request it with `WorldPermissions.Request` and wait for `OnWorldPermissionsChanged`. See [World Permissions](world-permissions.md). |
| `only https protocol is allowed in http api` | A world permission request listed a non HTTPS address. | Use `https://` addresses only. |
| `WasmVM threw a trap exception:` | A trap while creating or loading a behaviour. The VM is marked crashed and receives no more events. | Look at the message. Keep `Awake`, `Start` and field initializers short and catch exceptions there. |
| `TrapException` | A trap during an event: the call ran past its [compute budget](limits.md#compute-budget), or the guest hit an unhandled exception or an invalid memory access. The VM keeps running, so it repeats. | Spread heavy work over several frames and catch expected exceptions. |
| `WasmInvalidHandleException` with `is stale` | The script used an object that was destroyed. | Check `obj.IsDestroyed()` before using a stored reference. |
| `InvalidOperationException` with `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` or `Global shader properties must use an id` | A guard rejected the arguments. | Stay inside the [guards](limits.md#guards). |
| `NotImplementedException` | The binding exists but is not implemented in this build. | Use another approach. See [CVR Host Functions](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | The script called `WasmUtils.CrashVM()`. | Expected, if you meant to. |
| `No WasmBehaviour Exists With Id:` | The content asked for a behaviour the module does not contain, usually because the module is older than the scene. | Rebuild so the module and the content match. |
| `Destroying the wrapper.` | Instantiating an object with scripts failed, and the host removed it. | Read the exception that follows. |
| `Failed to stub unresolved import` | The module imports a function the host could not fill in. | Rebuild with the current CCK. |
| `Failed to load cached Wasm module` or `Failed to cache Wasm module for asset` | Only the module cache failed; the module is compiled from the bundle instead. | Harmless on its own. |
| `[Outbound] Dropped` | Sending a batch of network messages threw, and the messages were lost. | Send less, and see [Networking](networking.md). |

Some failures leave no trace in the log. A world-only call in a prop or avatar just does nothing, a network message over 8113 bytes or past the 256 KB queue is dropped without a log line, and a UnityEvent target without `[ExternallyVisible]` is never called. For those, the validator and your own tagged `Debug.Log` lines are all you have to go on.

## For AI assistants

If you are an AI assistant writing ChilloutVR scripts for a person, follow these steps every time.

1. Ask, or work out, which content type the script is for: world, prop or avatar. It changes which APIs work.
2. Write the script against the documented surface only. Check every CVR and Unity member in the [Bindings Surface](api/bindings-surface.mdx) explorer, [CVR Host Functions](api/cvr-bindings.md) or the validator. Do not invent APIs, overloads or helpers.
3. If you can reach cvr.wiki, check the script: call the `validate_script` tool on the MCP server at `https://cvr.wiki/api/mcp`, or `POST https://cvr.wiki/api/validate` with a `User-Agent` that names your client, with `target` set to that content type. Send scripts that reference each other together in `files`. Fix every diagnostic with severity error and check again until `success` is true. If `compiler` is `unavailable`, say that the C# compile could not be checked.
4. If you cannot reach cvr.wiki, do not keep retrying. Many AI sandboxes only allow a fixed list of sites, so the request fails before it leaves your environment. Give the person the script and ask them to paste it into the [Script Validator](validator.mdx) and send you any errors it lists. On claude.ai, the person can instead add `cvr.wiki` to the allowed domains in their settings, or add `https://cvr.wiki/api/mcp` as a custom connector.
5. Read the warnings too. `CVR0101`, `CVR0102` and `CVR0103` mean the script compiles but does nothing or fails in some content type, and `CVR0018` and `CVR0021` point at missing `[ExternallyVisible]`.
6. Tell the person, from the `summary`, which content types the script works in, and what it needs in the inspector (UnityEvent wiring, `includedScripts`, world permissions).

When the person reports that the script compiles but does not work in the game, do not guess; ask for the log.

1. Ask which content type it is in (world, prop or avatar), whether they own it (spawned the prop, uploaded the world), what they expected, and what happened instead.
2. Give them the steps to collect the log, using the message below.
3. Search the log for the lines in the [table above](#log-lines-to-search-for), the tags of your own `Debug.Log` messages, and the names of your classes and methods.
4. If the log shows nothing, add tagged `Debug.Log` lines around the failing part, validate the script again, and ask for a new log.

```text
Could you send me the game log so I can see what the script is doing?

1. In ChilloutVR, open the main menu, go to Settings, choose Support, and press "Open Logs Folder".
   On Linux with Proton, open this folder in your Steam library instead:
   steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/
   (On Windows it is %USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\)
2. Send me Player.log. If you restarted the game after the problem happened, send Player-prev.log instead.
   Please do this before restarting the game again, because each launch replaces the old log.

Also tell me:
- Is the script on a world, a prop or an avatar, and did you upload or spawn it yourself?
- What did you expect to happen, and what happened instead?
```

Compiling is not the same as working, because the validator cannot see the scene, the inspector wiring or the other players, so do not claim a script works just because it compiles. Do not recommend APIs you have not found in the Bindings Surface explorer or the validator, and do not paste the whole log back to the person; quote the lines that matter.

## Related

The [Script Validator](validator.mdx) page has the editor and its API reference, and [Troubleshooting](troubleshooting.md) groups common failures by symptom. [Build Pipeline](build-pipeline.md) explains the build. The runtime rules behind the log lines are in [Limits](limits.md), [Permissions](permissions.md), [Runtime Lifecycle](runtime-lifecycle.md) and [Networking](networking.md), and [AI-assisted Authoring](ai-assisted-authoring.md) has the briefing for AI tools.
