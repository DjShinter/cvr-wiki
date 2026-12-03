---
title: Build Pipeline
description: How the CCK turns your C# scripts into a .wasm module with .NET 10 preview NativeAOT, WASI SDK 25 and CCK WASM module 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
---

Every time you build an avatar, prop or world with the CCK, `WasmBuildProcessor` gathers each `WasmBehaviour` and every script in `CCKWasmProjectDescriptor.includedScripts`, generates a `WasmModule.csproj` and runs `dotnet publish` on it. The resulting `Assets/WasmModule.wasm` is stored on the root's `WasmVMAnchor`. The toolchain (.NET 10 preview SDK, WASI SDK 25 and CCK WASM module 0.0.86) is downloaded the first time it is needed, into `ChilloutVR/CVRBuildTools/` under the local application data folder.

## Pinned tool versions

The versions are constants in `WasmBuildUtility`.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Tool | Role |
|------|------|
| .NET SDK 10.0.100-preview | The NativeAOT compiler (ILC), targeting WASI/WASM. |
| WASI SDK 25.0 | The `clang`/`wasm-ld` toolchain. |
| CCK WASM module 0.0.86 (CCK 4.0.3-Preview.2-WASM) | `WasmModule.props` and the shim assemblies your scripts compile against. |

## Tool install location

The tools go into `ChilloutVR/CVRBuildTools/` under `Environment.SpecialFolder.LocalApplicationData`, which is `%LOCALAPPDATA%` on Windows.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

`EnsureDotnetInstalled`, `EnsureWasiInstalled` and `EnsureCCKWasmModuleInstalled` in `WasmBuildUtility` each check the installed version and download the pinned one if it differs. The .NET SDK comes from the official `dotnet-install.ps1` or `dotnet-install.sh` script (x64), the WASI SDK from the `github.com/WebAssembly/wasi-sdk` releases, and the CCK WASM module as `release-0.0.86.zip` from `files.chilloutvr.net/wasm_module/`. If the `UseDevWasmModule` editor preference is set, the module download is skipped and the csproj imports `CCKWasmModule-dev` instead.

## Generated csproj

In the standard flow, where `externalProjectPath` is empty, `WasmBuildUtility.GenerateCsproj` writes this project file.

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

Most of the real configuration comes from the `WasmModule.props` import: the WASI/WASM target framework and RID, the shim assemblies for the Unity types and CVR API surface, the ILC options and the output path `{WasmOutputPath}WasmModule.wasm`.

## Script discovery

`WasmBuildProcessor.BuildScripts` runs on `OnPreProcess{Avatar|Spawnable|World}` and works through these steps.

1. Go through every `WasmBehaviour` component in the current hierarchy. Its source `MonoScript` path goes into the compile set, a `WasmRuntimeBehaviour` is added in its place with `CCKCommonTools.AddComponentInPlace` (copying `enabled` and the serialized field data), and the original is destroyed once references and UnityEvents have been remapped.
2. Go through `CCKWasmProjectDescriptor.includedScripts` and add each `MonoScript`'s file path, skipping abstract types and anything that does not descend from `WasmBehaviour`.
3. Reflect over every resulting type. `ScanForUnityEvents` looks for a method whose name matches each `UnityEvents` enum flag and sets that bit, and `ScanForGameEvents` does the same for `GameEvents`. The result is stored in `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Sort the classes by `WasmBuildUtility.GetHash` (FNV-1a of the class name) and number them from 0. That index is the `behaviourId`.
5. Generate `UnityEventRegister.cs` from the `UnityEventSerializationContext` and put it next to the csproj. It registers every persistent event listener found in the scene.
6. Run `dotnet publish -c Release`, or `-c Debug` when debugging or in Play Mode, with `--source https://api.nuget.org/v3/index.json` added for the generated project. Standard output and standard error are read line by line and logged as `Debug.LogWarning` (lines containing `: warning `), `Debug.LogError` (lines containing `: error `) or, with verbose builds on, plain `Debug.Log`. An error line or a nonzero exit code fails the build with `WasmCompilationException`.
7. Import the resulting `Assets/WasmModule.wasm` (the build throws `FileNotFoundException` if it is missing or fails to import), add a `WasmVMAnchor` to the root if it has none, and set `moduleAsset`, `behaviourInfos`, the union of all `definedGameEvents`, and `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, currently `1`).

If no script paths were collected, the processor stops before compiling and the content ships without a module.

## Project directory

Without an external project, the generated project lives in `Library/CCKWasmBuilds/{localEditorIdentifier}/` inside your Unity project. The csproj and `UnityEventRegister.cs` are only rewritten when their content changes, which keeps unchanged builds incremental.

## Prop and avatar modules

Apart from the `CVR_SCRIPTING_CONTEXT_*` define, the build is the same for every content type. The difference shows up at load, where world modules link against the world linker and prop and avatar modules against the prop linker. A prop or avatar module that calls world-only APIs still builds and loads, and those calls simply do nothing. The [two linkers section of Architecture](architecture.md#two-linkers-world-and-prop) explains why.

## External project path

If `CCKWasmProjectDescriptor.externalProjectPath` is set, the pipeline skips csproj generation entirely and runs `dotnet publish` on your own project. That is the route to take when you want NuGet packages (you add the `<PackageReference>` lines yourself), your own folder layout, or a WASM module project that non-Unity tooling can also use. Your own project is published without the `--source` argument, so its restore uses the package sources from your NuGet configuration, while the generated project always restores from nuget.org.

Before starting `dotnet`, the CCK removes any `MSBuildSDKsPath` variable from the environment the process inherits from the editor, so an SDK path set elsewhere on your machine does not redirect the build.

## Debug vs Release

| Configuration | When | Command | Result |
|---------------|------|---------|--------|
| Release | `enableDebugging == false`, not Play Mode | `dotnet publish -c Release` | Smaller, faster `.wasm` without debug info. |
| Debug | `enableDebugging == true` or Play Mode | `dotnet publish -c Debug` | Larger `.wasm` with DWARF sections. Wasmtime's `WithDebugInfo(true)` in the `WasmManager` config makes the stack traces usable. |

`CCKEditorPrefs.WasmVerboseBuild` adds `-bl` (binary log) to the publish command and logs every output line through `Debug.Log`.

## Reflection

By default the csproj sets `<IlcDisableReflection>true</IlcDisableReflection>`, which tells ILC to strip the reflection metadata tables. The module stays small, but any code path that reflects over types breaks. Turning on `CCKWasmProjectDescriptor.enableReflection` removes that property and publishes a module with full reflection, at the cost of a much larger file.

## Unity event rewiring

During `BuildScripts` the processor also scans every `SerializedProperty` of type `PersistentCall` (Unity's serialized event handler data). Any that target a `WasmBehaviour` instance are rewritten to target the replacement `WasmRuntimeBehaviour` with the method name as a string. [Unity Events Rewiring](unity-events-rewiring.md) has the details.

## Output

| Output | Description |
|--------|-------------|
| `Assets/WasmModule.wasm` | The module binary. Every build regenerates it, so do not commit or hand-edit it. |
| `WasmVMAnchor` on the root GameObject | Points to the module at runtime and holds the behaviour metadata. |
| `{projectDirectory}/UnityEventRegister.cs` | Rewritten when its content changes; registers persistent UnityEvent listeners. |
| `{projectDirectory}/WasmModule.csproj` | Rewritten when its content changes. |

## Common issues

A build that sits at 50 % is usually the first-time install of the .NET SDK or WASI SDK. Look at the progress bar label: if it says "Installing .NET SDK", a download is still running.

An `error CS0103` inside `WasmModule` classes comes from the fact that the csproj builds with `Microsoft.NET.Sdk`, not Unity's compiler, and types like `UnityEngine.Object` come from the `WasmModule.props` shim assemblies. Code whose namespaces don't match what the shim exposes fails here even when Unity's editor compile was happy.

A few bindings still throw `NotImplementedException`, for example `Player.SetOriginPosition`; [CVR Host Functions](api/cvr-bindings.md) lists them. And if a call compiles but does nothing in a prop or avatar, it is world-only, which you can confirm on [Bindings Surface](api/bindings-surface.mdx).

## Related

[Authoring](authoring.md) covers writing the scripts, [Runtime Lifecycle](runtime-lifecycle.md) what the module does once it is built, and [Limits](limits.md) what happens when a call takes too long.
