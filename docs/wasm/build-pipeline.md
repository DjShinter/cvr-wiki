---
title: Building
description: What happens to your ChilloutVR WASM scripts when you press Build & Test or Build & Upload, what the first build installs, where build errors appear and how to read them, Debug and Release builds, and the CCK Wasm Project Descriptor.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
---

Your scripts are compiled every time you build the world, prop or avatar with the CCK, whether you press Build & Test or Build & Upload in the CCK control panel. This page explains what the build does with your scripts, what the first build installs, how to read a failed build, and the settings on the CCK Wasm Project Descriptor.

## What happens when you build

The CCK works on a copy of your content, so your scene keeps its scripts and settings.

1. It collects every script component in the content, on active and inactive objects, plus the scripts listed under Included Scripts on the project descriptor.
2. It saves each script's inspector values (see [Serialization](serialization.md)) and reroutes the UnityEvent calls that target your scripts (see [Calling Scripts from Unity Events](unity-events-rewiring.md)).
3. It installs the build tools if they are missing or outdated.
4. It compiles all collected script files together into one module. The progress bar shows "Compiling Wasm" and "Compiling Scripts".
5. It imports the result as `Assets/WasmModule.wasm` ("Importing Compiled Wasm Module") and packs it with the content.

Content without scripts skips the compile. After a successful build, Build & Test launches ChilloutVR with your content locally, and Build & Upload goes on to the upload.

## The first build

The first build on a computer downloads three tools into a CVRBuildTools folder, and every later build reuses them:

| Folder | Contents | Downloaded from |
| --- | --- | --- |
| `local-dotnet` | .NET SDK 10.0.100-preview.5.25277.114, the compiler | `dot.net` |
| `wasi-sdk` | WASI SDK 25.0, the WebAssembly toolchain | `github.com` |
| `CCKWasmModule` | CCK WASM module 0.0.86, the Unity and CVR API your scripts compile against | `files.chilloutvr.net` |

The folder is `%LOCALAPPDATA%\ChilloutVR\CVRBuildTools` on Windows and `~/.local/share/ChilloutVR/CVRBuildTools` on Linux. The progress bar shows "Installing .NET SDK", "Installing WASI SDK" and "Installing CCK Wasm Module" while it downloads, and the first compile also downloads the compiler packages: the WebAssembly compiler from Microsoft's `dotnet-experimental` feed on `pkgs.dev.azure.com`, the rest from `nuget.org`. So the first build takes a few minutes and needs an internet connection that reaches both. When a CCK update pins newer versions, the next build downloads them again. The CCK installs the tools only in Windows and Linux editors.

If an install fails, the Console shows `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` or `Failed to install latest CCK Wasm Module` with the reason. Check that the editor can reach the hosts above, delete the broken folder inside CVRBuildTools, and build again. If the first compile fails while it restores packages, check that the editor can reach `pkgs.dev.azure.com` and `nuget.org` as well.

## Where build errors appear

The compiler's errors appear as red lines in the Unity Console, one per problem, in this form:

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code 1.
```

The part before `: error` is the file with the line and column, then comes the error id and the message. The build then stops with `WasmCompilationException`, which repeats the compiler output, and a dialog titled "Script Compilation Failed" that only says "Check logs for more info", so always scroll up to the red lines. Yellow warning lines do not stop the build.

Unity compiles your scripts too, but against the full Unity API. The WASM compile uses the CCK WASM module instead, which is smaller, so code that Unity accepts can still fail here, most often with `CS0103` or `CS0246` for a type or member the sandbox does not have. Some errors point into files the build generated, such as `Door.WasmBehaviour.g.cs`; those come from your declarations, for example a `public readonly` field (`CS0192`) or a `private` event method in a base class (`CS0122`). [Compiler Errors and Debugging](errors-and-debugging.md) explains the common ids, and the [Script Validator](validator.mdx) reports the same errors without a Unity build.

If the compile succeeds but the module cannot be imported, the build stops with `FileNotFoundException: Compiled wasm module Assets/WasmModule.wasm was not found or failed to import.`

## Debug and Release builds

| Build | When it is used | What you get |
| --- | --- | --- |
| Release | Build & Test and Build & Upload, unless Enable Debugging is on | A smaller, faster module. Exception text has no stack trace. |
| Debug | Enable Debugging on the project descriptor, and always in the CCK's test mode inside the editor | A larger, slower module. An exception your scripts log lists each method it passed through, with the file and line number, and quotes the statement that was running there. |

A Debug build changes one behaviour you can see: every exception thrown inside a `try` block reaches your `catch` clauses wrapped in another exception, with the original as `InnerException`. A typed clause such as `catch (FormatException)` therefore never matches in a Debug build, and the wrapper's `Message` is not the original message. Catch `Exception` and read `e.GetBaseException()`, which is the same exception in both builds (see [How Scripts Run](architecture.md#when-your-script-throws)).

Turn Enable Debugging on while you hunt an exception, and off again before you upload.

## Reflection

The module is built with reflection metadata removed, which keeps it small, so `Type.GetType`, `GetMethod`, `Activator.CreateInstance` and similar calls do not work. Enable Reflection on the project descriptor keeps the metadata, at the cost of a much larger module.

## Project descriptor

The CCK Wasm Project Descriptor is optional. Add it to the root of your content, the object with the CVR World, CVR Spawnable or CVR Avatar, with Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor when you need one of its settings. It stays in the editor and is not uploaded.

| Field | What it does |
| --- | --- |
| Enable Debugging | Builds a Debug module (see above). |
| Enable Reflection | Keeps reflection metadata in the module. |
| Included Scripts | Script files compiled into the module even when no object in the content carries them. Each entry has a checkbox to switch it off. |
| Project Defines | Extra compiler defines for `#if`, each with a checkbox. |
| External Project Path | A folder with your own C# project to build instead of the generated one (see below). |

Use Included Scripts for helper classes that are not components. Adding your own script classes at run time with `AddComponent<T>()` throws in the current game build, so put such scripts on objects instead. To add scripts quickly, select them in the Project window and use Assets > ChilloutVR > Add To Wasm Project Descriptor, then pick the content; the CCK adds the descriptor if it is missing.

Project Defines are cleaned to letters, digits and underscores. Start each define with a letter or an underscore: when the CCK has to remove leading characters, the current CCK also cuts the same number of characters off the end. The content type defines that the build adds on its own are listed under [Compile defines](authoring.md#compile-defines).

## External project path

Set External Project Path when you want NuGet packages or your own project layout. The CCK then runs `dotnet publish` in that folder instead of generating a project. It does not add your scene's scripts to that project. The restore uses your own NuGet settings plus the two feeds that `WasmModule.props` adds, `nuget.org` and the `dotnet-experimental` feed on `pkgs.dev.azure.com`. Before each build it writes `UnityEventRegister.cs` into the folder, and afterwards it expects the module at `Assets/WasmModule.wasm` in your Unity project.

Your project therefore has to import the CCK WASM module's `WasmModule.props`, keep the assembly name `WasmModule`, set `WasmOutputPath` to your Unity project's `Assets` folder, define the content type define itself, and compile `UnityEventRegister.cs` together with exactly the script classes your content uses. The build numbers script classes by name, so an extra `WasmBehaviour` class in the project that the content does not use makes the game create the wrong scripts.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{your Unity project}/Assets/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_WORLD</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="{your Unity project}/Assets/Scripts/World/*.cs" />
    <PackageReference Include="{package}" Version="{version}" />
  </ItemGroup>
  <Import Project="{CVRBuildTools}/CCKWasmModule/WasmModule.props" />
</Project>
```

The Generate Project button asks for a folder and writes a starting `WasmModule.csproj` there with the output path and the import already set, reflection left on, no content type define and no script list. A project without a script list compiles every `.cs` file in its folder, which includes `UnityEventRegister.cs`.

## Verbose Wasm Build

The Settings tab of the CCK control panel has a Verbose Wasm Build toggle. With it on, every line the compiler prints goes to the Console, and the compiler writes a binary build log (`msbuild.binlog`) into the project folder. The generated project lives in `Library/CCKWasmBuilds/` inside your Unity project, in a folder named with an id the CCK gives each content.

## Build output

| Output | Notes |
| --- | --- |
| `Assets/WasmModule.wasm` | The module of the content you built last. Every build overwrites it, so do not edit it or keep it in version control. |
| `Library/CCKWasmBuilds/<id>/WasmModule.csproj` | The generated project. Rewritten only when its content changes. |
| `Library/CCKWasmBuilds/<id>/UnityEventRegister.cs` | Generated from the UnityEvent fields of your scripts. Rewritten only when it changes. |

## Related

[Authoring](authoring.md) covers writing the scripts, [Compiler Errors and Debugging](errors-and-debugging.md) every error id and the game log, and [Troubleshooting](troubleshooting.md) the usual first-build problems.
