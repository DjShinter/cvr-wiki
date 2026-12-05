---
title: 构建流程
description: 了解 CCK 如何用 .NET 10 预览版的 NativeAOT、WASI SDK 25 和 CCK WASM 模块 0.0.86 将你的 C# 脚本编译为 .wasm 模块。
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

每次用 CCK 构建角色、道具或世界时，`WasmBuildProcessor` 都会收集各个 `WasmBehaviour`，以及 `CCKWasmProjectDescriptor.includedScripts` 中的所有脚本。随后，它会生成 `WasmModule.csproj`，并对该项目运行 `dotnet publish`。生成的 `Assets/WasmModule.wasm` 会存到根对象的 `WasmVMAnchor` 上。首次需要工具链时，CCK 会把 .NET 10 预览版 SDK、WASI SDK 25 和 CCK WASM 模块 0.0.86 下载到本地应用数据文件夹下的 `ChilloutVR/CVRBuildTools/`。

## 固定的工具版本

这些版本在 `WasmBuildUtility` 中定义为常量。

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| 工具 | 用途 |
|------|------|
| .NET SDK 10.0.100-preview | 提供以 WASI/WASM 为目标的 NativeAOT 编译器 ILC。 |
| WASI SDK 25.0 | 提供 `clang` 和 `wasm-ld` 工具链。 |
| CCK WASM 模块 0.0.86（CCK 4.0.3-Preview.2-WASM） | 提供 `WasmModule.props` 和编译脚本所需的适配程序集。 |

## 工具安装位置

工具会安装到 `Environment.SpecialFolder.LocalApplicationData` 下的 `ChilloutVR/CVRBuildTools/`。在 Windows 上，本地应用数据目录是 `%LOCALAPPDATA%`。

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

`WasmBuildUtility` 中的 `EnsureDotnetInstalled`、`EnsureWasiInstalled` 和 `EnsureCCKWasmModuleInstalled` 会分别检查各工具的已安装版本。如果版本不同，就下载指定版本。.NET SDK 通过官方的 `dotnet-install.ps1` 或 `dotnet-install.sh` 脚本安装（x64）。WASI SDK 从 `github.com/WebAssembly/wasi-sdk` 的发布版本下载。CCK WASM 模块则从 `files.chilloutvr.net/wasm_module/` 下载，文件名为 `release-0.0.86.zip`。如果设置了编辑器首选项 `UseDevWasmModule`，CCK 会跳过模块下载，改为在 csproj 中导入 `CCKWasmModule-dev`。

## 生成的 csproj

在默认流程中，`externalProjectPath` 为空，`WasmBuildUtility.GenerateCsproj` 会生成下面的项目文件。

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

项目的大部分配置来自导入的 `WasmModule.props`，包括 WASI/WASM 的目标框架和 RID、Unity 类型及 CVR API 的适配程序集、ILC 选项，以及输出路径 `{WasmOutputPath}WasmModule.wasm`。

## 脚本收集

`WasmBuildProcessor.BuildScripts` 在 `OnPreProcess{Avatar|Spawnable|World}` 时运行，依次执行以下步骤。

1. 遍历当前层级中的每个 `WasmBehaviour` 组件。把对应的 `MonoScript` 路径加入编译列表，用 `CCKCommonTools.AddComponentInPlace` 在原位置添加 `WasmRuntimeBehaviour`，并复制 `enabled` 和序列化字段数据。等引用和 UnityEvent 重新映射后，再销毁原组件。
2. 遍历 `CCKWasmProjectDescriptor.includedScripts`，将各个 `MonoScript` 的文件路径加入编译列表。跳过抽象类型和所有未继承自 `WasmBehaviour` 的类型。
3. 用反射检查收集到的每个类型。`ScanForUnityEvents` 查找与各个 `UnityEvents` 枚举标志同名的方法，找到就设置对应的位。`ScanForGameEvents` 对 `GameEvents` 做同样的检查。结果存入 `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`。
4. 按 `WasmBuildUtility.GetHash` 的结果对类排序。该方法对类名计算 FNV-1a 哈希。排序后的索引从 0 开始，就是 `behaviourId`。
5. 根据 `UnityEventSerializationContext` 生成 `UnityEventRegister.cs`，并将它放在 csproj 所在的目录。它负责注册在场景中找到的所有持久化监听器。
6. 运行 `dotnet publish -c Release`。在调试或 Play Mode 下改用 `-c Debug`，构建自动生成的项目时加上 `--source https://api.nuget.org/v3/index.json`。逐行读取标准输出和标准错误。包含 `: warning ` 的行用 `Debug.LogWarning` 记录，包含 `: error ` 的行用 `Debug.LogError` 记录。开启详细构建日志后，其余行用 `Debug.Log` 记录。只要有错误行，或退出码非零，构建就会失败并抛出 `WasmCompilationException`。
7. 导入生成的 `Assets/WasmModule.wasm`。文件缺失或导入失败时，构建会抛出 `FileNotFoundException`。如果根对象上没有 `WasmVMAnchor`，就添加一个，然后设置 `moduleAsset`、`behaviourInfos`、所有 `definedGameEvents` 的并集，以及 `bindingVersion`（取自 `WasmBuildProcessor.CurrentBindingInterfaceVersion`，当前为 `1`）。

如果没有收集到任何脚本路径，构建处理器会在编译前停止，发布的内容也就不包含模块。

## 项目目录

未指定外部项目时，生成的项目位于你的 Unity 项目下的 `Library/CCKWasmBuilds/{localEditorIdentifier}/`。csproj 和 `UnityEventRegister.cs` 只在内容变化时才会重写，因此没有改动时可以继续使用增量构建。

## 道具和角色模块

除了 `CVR_SCRIPTING_CONTEXT_*` 编译常量，各种内容类型的构建流程都一样。差别在加载时才会体现。世界模块使用世界链接器，道具和角色模块则使用道具链接器。即使道具或角色模块调用了世界专用 API，模块仍能正常构建和加载，只是调用不会产生效果。具体原因见[《架构》中的两种链接器](architecture.md#two-linkers-world-and-prop)。

## 外部项目路径

设置 `CCKWasmProjectDescriptor.externalProjectPath` 后，构建流程会跳过 csproj 生成，直接对你自己的项目运行 `dotnet publish`。如果你要使用 NuGet 包、自定义目录结构，或想让 Unity 之外的工具也能处理这个 WASM 模块项目，就用外部项目。需要用 NuGet 包时，请自行添加 `<PackageReference>` 条目。发布外部项目时不会传入 `--source` 参数，因此还原依赖时会使用你在 NuGet 配置中指定的包源。自动生成的项目始终从 nuget.org 还原依赖。

启动 `dotnet` 前，CCK 会从进程继承的编辑器环境中移除 `MSBuildSDKsPath`，避免你在电脑其他地方设置的 SDK 路径改变构建所用的 SDK。

## Debug 和 Release

| 配置 | 使用条件 | 命令 | 结果 |
|---------------|------|---------|--------|
| Release | `enableDebugging == false`，且未进入 Play Mode | `dotnet publish -c Release` | 生成的 `.wasm` 更小，运行更快，不含调试信息。 |
| Debug | `enableDebugging == true` 或处于 Play Mode | `dotnet publish -c Debug` | 生成的 `.wasm` 更大，包含 DWARF 段。`WasmManager` 为 Wasmtime 设置的 `WithDebugInfo(true)` 让堆栈跟踪能用上这些调试信息。 |

`CCKEditorPrefs.WasmVerboseBuild` 会为发布命令添加 `-bl`（二进制日志），并通过 `Debug.Log` 记录每一行输出。

## 反射

默认情况下，csproj 会设置 `<IlcDisableReflection>true</IlcDisableReflection>`，让 ILC 移除反射元数据表。这样能减小模块体积，但凡是需要对类型使用反射的代码路径都会出错。启用 `CCKWasmProjectDescriptor.enableReflection` 后，CCK 会移除这个属性，发布支持完整反射的模块，代价是文件会大得多。

## Unity 事件重新绑定

在 `BuildScripts` 期间，构建处理器还会扫描所有类型为 `PersistentCall` 的 `SerializedProperty`，也就是 Unity 序列化后的事件处理数据。凡是以某个 `WasmBehaviour` 实例为目标的调用，都会改为指向替换后的 `WasmRuntimeBehaviour`，方法名以字符串传入。详见 [Unity 事件重新绑定](unity-events-rewiring.md)。

## 输出

| 输出 | 说明 |
|--------|-------------|
| `Assets/WasmModule.wasm` | 模块的二进制文件。每次构建都会重新生成，请勿提交或手动编辑。 |
| 根 GameObject 上的 `WasmVMAnchor` | 在运行时引用模块，并保存行为元数据。 |
| `{projectDirectory}/UnityEventRegister.cs` | 用于注册 UnityEvent 的持久化监听器。内容有变化时才会重写。 |
| `{projectDirectory}/WasmModule.csproj` | 内容有变化时才会重写。 |

## 常见问题

如果构建一直停在 50%，通常是在首次安装 .NET SDK 或 WASI SDK。看看进度条上的文字。如果显示“Installing .NET SDK”，表示还在下载。

如果 `WasmModule` 的类报出 `error CS0103`，要注意 csproj 用的是 `Microsoft.NET.Sdk`，它有自己的编译流程。`UnityEngine.Object` 之类的类型来自 `WasmModule.props` 引入的适配程序集。如果你的代码用到的命名空间与适配程序集提供的不同，即使 Unity 编辑器里能编译通过，在这里也会报错。

少数绑定仍会抛出 `NotImplementedException`，例如 `Player.SetOriginPosition`，详见 [CVR 宿主函数](api/cvr-bindings.md)。如果某个调用能编译通过，却在道具或角色上不起作用，说明它只能在世界中使用。你可以在[绑定列表](api/bindings-surface.mdx)中确认。

## 相关页面

[编写脚本](authoring.md)介绍怎么写脚本，[运行时生命周期](runtime-lifecycle.md)说明模块构建后如何运行，[限制](limits.md)说明调用超时后会发生什么。
