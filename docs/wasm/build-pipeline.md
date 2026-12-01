---
title: Build Pipeline
description: How the CCK turns your C# scripts into a .wasm module with .NET 10 preview NativeAOT, WASI SDK 25 and CCK WASM module 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
---

TL;DR: On every CCK avatar, prop or world build, `WasmBuildProcessor` gathers every `WasmBehaviour` and every script in `CCKWasmProjectDescriptor.includedScripts`, generates a `WasmModule.csproj`, and runs `dotnet publish`. The result, `Assets/WasmModule.wasm`, is stored on the root's `WasmVMAnchor`. The toolchain (.NET 10 preview SDK, WASI SDK 25, CCK WASM module 0.0.86) is downloaded on demand into `ChilloutVR/CVRBuildTools/` under the local application data folder.

## Pinned tool versions

Source: `WasmBuildUtility`

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Tool | Role |
|------|------|
| .NET SDK 10.0.100-preview | NativeAOT compiler (ILC) targets WASI/WASM. |
| WASI SDK 25.0 | `clang`/`wasm-ld` toolchain. |
| CCK WASM module 0.0.86 (CCK 4.0.2 Preview.3-Wasm.44) | Provides `WasmModule.props` and the shim assemblies your scripts compile against. |

## Tool install location

`ChilloutVR/CVRBuildTools/` under `Environment.SpecialFolder.LocalApplicationData` (`%LOCALAPPDATA%` on Windows):

```text
CVRBuildTools/
  local-dotnet/      dotnet SDK 10 preview
  wasi-sdk/          clang and sysroot, version pinned in .version
  CCKWasmModule/     WasmModule.props and shim assemblies, version pinned in .version
```

`EnsureDotnetInstalled`, `EnsureWasiInstalled` and `EnsureCCKWasmModuleInstalled` in `WasmBuildUtility` each check the installed version and download the pinned one if it differs. The .NET SDK comes from the official `dotnet-install.ps1` or `dotnet-install.sh` script (x64), the WASI SDK from the `github.com/WebAssembly/wasi-sdk` releases, and the CCK WASM module as `release-0.0.86.zip` from `files.chilloutvr.net/wasm_module/`. With the `UseDevWasmModule` editor preference set, the module download is skipped and the csproj imports `CCKWasmModule-dev` instead.

## Generated csproj

For the standard flow (no `externalProjectPath`), `WasmBuildUtility.GenerateCsproj` writes:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{Unity Application.dataPath}/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_{AVATAR|PROP|WORLD};{custom defines}</DefineConstants>
    <!-- Added only if enableReflection == false on the descriptor: -->
    <IlcDisableReflection>true</IlcDisableReflection>
  </PropertyGroup>

  <ItemGroup>
    <Compile Include="{absolute path 1}" />
    <Compile Include="{absolute path 2}" />
    <!-- ... one line per script path collected ... -->
  </ItemGroup>

  <Import Project="{CVRBuildTools/CCKWasmModule[-dev]}/WasmModule.props" />
</Project>
```

The `WasmModule.props` import is what injects the WASI/WASM target framework and RID, the shim assemblies (Unity types, CVR API surface), the ILC options, and the output path `{WasmOutputPath}WasmModule.wasm`.

## Script discovery

`WasmBuildProcessor.BuildScripts` (runs on `OnPreProcess{Avatar|Spawnable|World}`):

1. Iterate every `WasmBehaviour` component in the current hierarchy. Add its source `MonoScript` path to the compile set, add a `WasmRuntimeBehaviour` in place with `CCKCommonTools.AddComponentInPlace` (copying `enabled` and the serialized field data), and destroy the original after references and UnityEvents are remapped.
2. Iterate `CCKWasmProjectDescriptor.includedScripts`: add each `MonoScript`'s file path. Skip abstract types and non-`WasmBehaviour` descendants.
3. Reflect over every resulting type. `ScanForUnityEvents` looks for a method name matching each `UnityEvents` enum flag and sets the bit, and `ScanForGameEvents` does the same for `GameEvents`. Store the result in `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Sort the classes by `WasmBuildUtility.GetHash` (FNV-1a of the class name) and number them from 0. That index is the `behaviourId`.
5. Generate `UnityEventRegister.cs` from the `UnityEventSerializationContext` and drop it alongside the csproj. This registers all persistent event listeners found in the scene.
6. Run `dotnet publish -c Release` (or `-c Debug` when debugging/playmode). Output is read line-by-line and categorized into `Debug.LogWarning`, `Debug.LogError`, or plain `Debug.Log` based on `error CS`/`warning CS`/`error NETSDK` markers.
7. Import the resulting `Assets/WasmModule.wasm`, add a `WasmVMAnchor` to the root if missing, and set `moduleAsset`, `behaviourInfos`, the union of all `definedGameEvents`, and `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, currently `1`).

If no script paths were collected, the processor stops before compiling and the content ships without a module.

## Project directory

Without an external project, the generated project lives in `Library/CCKWasmBuilds/{localEditorIdentifier}/` inside your Unity project. The csproj and `UnityEventRegister.cs` are rewritten only when their content changes, so unchanged builds stay incremental.

## Prop and avatar modules

The build does not change with the content type except for the `CVR_SCRIPTING_CONTEXT_*` define. The difference shows up at load: world modules link against the world linker, prop and avatar modules against the prop linker. A prop or avatar module that calls world-only APIs still builds and loads, and those calls become no-ops. See [Architecture](architecture.md#two-linkers-world-and-prop).

## External project path

If `CCKWasmProjectDescriptor.externalProjectPath` is set, the pipeline skips csproj generation entirely and runs `dotnet publish` on the user-managed project. Use this to consume NuGet packages (add `<PackageReference>` lines yourself), organize code into your own folder structure, or share the WASM module project with non-Unity tooling.

## Debug vs Release

| Configuration | When | Command | Result |
|---------------|------|---------|--------|
| Release | `enableDebugging == false`, not Play Mode | `dotnet publish -c Release` | Smaller, faster `.wasm`. No debug info. |
| Debug | `enableDebugging == true` or Play Mode | `dotnet publish -c Debug` | Larger `.wasm` with DWARF sections; Wasmtime's `WithDebugInfo(true)` in `WasmManager` config makes stack traces usable. |

`CCKEditorPrefs.WasmVerboseBuild` adds `-bl` to the publish command (binary log) and logs all output lines via `Debug.Log`.

## Reflection

By default the csproj sets `<IlcDisableReflection>true</IlcDisableReflection>`, which ILC uses to strip the reflection metadata tables. This keeps the module small but breaks any code path that reflects over types.

Toggle `CCKWasmProjectDescriptor.enableReflection` to remove that property and publish a full-reflection module. Expect a significant size increase.

## Unity event rewiring

During `BuildScripts`, the processor scans every `SerializedProperty` whose type is `PersistentCall` (Unity's serialized event handler data) and rewrites any that target a `WasmBehaviour` instance to instead target the replacement `WasmRuntimeBehaviour` + a string method name. Detail: [Unity Events Rewiring](unity-events-rewiring.md).

## Output

| Output | Description |
|--------|-------------|
| `Assets/WasmModule.wasm` | The module binary. Do not commit or hand-edit it; every build regenerates it. |
| `WasmVMAnchor` on the root GameObject | Runtime pointer to the module + behaviour metadata. |
| `{projectDirectory}/UnityEventRegister.cs` | Rewritten when its content changes; registers persistent UnityEvent listeners. |
| `{projectDirectory}/WasmModule.csproj` | Rewritten when its content changes. |

## Common issues

**Build hangs at 50 %.** This is usually the first-time install of .NET SDK or WASI SDK. Check the progress bar label; if it says "Installing .NET SDK" a download is in progress.

**`error CS0103` inside `WasmModule` classes.** The csproj uses `Microsoft.NET.Sdk`, not Unity's built-in compiler. Types like `UnityEngine.Object` are supplied by the `WasmModule.props` shim assemblies. Namespace mismatches against what the shim exposes will fail to compile here even when Unity's editor compile was happy.

**`NotImplementedException` from a bound function.** A few bindings still throw it, for example `Player.SetOriginPosition`. Check [CVR Host Functions](api/cvr-bindings.md).

**A call compiles but does nothing in a prop or avatar.** It is world-only. Check [Bindings Surface](api/bindings-surface.mdx).

## Related

[Authoring](authoring.md) covers the author-facing workflow, [Runtime Lifecycle](runtime-lifecycle.md) covers what the module does after it's produced, and [Limits](limits.md) covers what happens if the resulting module takes too long per call.
