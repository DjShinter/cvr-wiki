---
title: 构建流程
description: CCK 使用 .NET 10 预览版 NativeAOT、WASI SDK 25 和 CCK WASM 模块 0.0.86 将 C# 脚本编译为 .wasm 模块的流程。
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

每次用 CCK 构建 avatar、道具或世界时，`WasmBuildProcessor` 都会收集各个 `WasmBehaviour` 组件及 `CCKWasmProjectDescriptor.includedScripts` 中的所有脚本，再生成 `WasmModule.csproj` 并对该项目运行 `dotnet publish`。生成的 `Assets/WasmModule.wasm` 会保存在根对象的 `WasmVMAnchor` 上。首次需要用到工具链时，CCK 会将 .NET 10 预览版 SDK、WASI SDK 25 和 CCK WASM 模块 0.0.86 下载到本地应用数据目录下的 `ChilloutVR/CVRBuildTools/`。

## 工具链的指定版本 [#pinned-tool-versions]

各工具的版本号均在 `WasmBuildUtility` 中定义为常量。

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| 工具 | 用途 |
|------|------|
| .NET SDK 10.0.100-preview | 提供面向 WASI/WASM 的 NativeAOT 编译器（ILC）。 |
| WASI SDK 25.0 | 提供由 `clang` 和 `wasm-ld` 组成的工具链。 |
| CCK WASM 模块 0.0.86（CCK 4.0.3-Preview.2-WASM） | 提供 `WasmModule.props` 及脚本编译时引用的适配程序集。 |

## 工具安装位置 [#tool-install-location]

CCK 将工具安装在 `Environment.SpecialFolder.LocalApplicationData` 下的 `ChilloutVR/CVRBuildTools/` 目录中，其中本地应用数据目录在 Windows 上对应 `%LOCALAPPDATA%`。

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

`WasmBuildUtility` 中的 `EnsureDotnetInstalled`、`EnsureWasiInstalled` 和 `EnsureCCKWasmModuleInstalled` 会分别核对已安装的工具版本，版本不符时就下载指定版本。.NET SDK（x64）通过官方脚本 `dotnet-install.ps1` 或 `dotnet-install.sh` 获取，WASI SDK 从 `github.com/WebAssembly/wasi-sdk` 的发布页下载，CCK WASM 模块则从 `files.chilloutvr.net/wasm_module/` 下载，包名为 `release-0.0.86.zip`。启用编辑器首选项 `UseDevWasmModule` 后，CCK 会跳过模块下载，改为在 csproj 中导入 `CCKWasmModule-dev`。

## 自动生成的 csproj [#generated-csproj]

默认流程中，`externalProjectPath` 留空，由 `WasmBuildUtility.GenerateCsproj` 生成以下项目文件。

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

项目的大部分配置由导入的 `WasmModule.props` 提供，包括 WASI/WASM 目标框架和 RID、为 Unity 类型和 CVR API 提供的适配程序集、ILC 选项，以及输出路径 `{WasmOutputPath}WasmModule.wasm`。

## 脚本收集与编译 [#script-discovery]

`WasmBuildProcessor.BuildScripts` 在 `OnPreProcess{Avatar|Spawnable|World}` 阶段按以下顺序处理脚本。

1. 遍历当前层级中的所有 `WasmBehaviour` 组件，将对应的 `MonoScript` 路径加入编译列表，再调用 `CCKCommonTools.AddComponentInPlace` 在同一位置添加 `WasmRuntimeBehaviour`，并复制 `enabled` 和序列化字段数据。等引用和 UnityEvent 都重新映射后，再销毁原组件。
2. 遍历 `CCKWasmProjectDescriptor.includedScripts`，将其中各个 `MonoScript` 的文件路径加入编译列表，跳过抽象类型及未继承自 `WasmBehaviour` 的类型。
3. 对收集到的各个类型执行反射检查。`ScanForUnityEvents` 逐一查找与 `UnityEvents` 各枚举标志同名的方法，找到后设置对应的标志位，`ScanForGameEvents` 则对 `GameEvents` 作同样的检查。将结果存入 `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`。
4. 按 `WasmBuildUtility.GetHash` 算出的类名 FNV-1a 哈希值对各个类排序，从 0 开始编号，并将编号用作 `behaviourId`。
5. 根据 `UnityEventSerializationContext` 生成 `UnityEventRegister.cs`，将它放到 csproj 所在的目录，用于注册在场景中找到的所有持久化事件监听器。
6. 运行 `dotnet publish -c Release`，调试时或在 Play Mode 下改用 `-c Debug`，使用自动生成的项目时还要加上 `--source https://api.nuget.org/v3/index.json`。逐行读取标准输出和标准错误，对包含 `: warning ` 的行调用 `Debug.LogWarning`，对包含 `: error ` 的行调用 `Debug.LogError`。启用详细构建日志时，其余行通过 `Debug.Log` 记录。只要出现错误行或退出码非零，构建就会失败并抛出 `WasmCompilationException`。
7. 导入生成的 `Assets/WasmModule.wasm`，文件缺失或导入失败时抛出 `FileNotFoundException`。如果根对象上还没有 `WasmVMAnchor`，先添加该组件。随后在组件上设置 `moduleAsset`、`behaviourInfos`、所有 `definedGameEvents` 的并集，以及 `bindingVersion`（取自 `WasmBuildProcessor.CurrentBindingInterfaceVersion`，当前为 `1`）。

如果一条脚本路径也没有收集到，构建处理器会在编译前结束流程，因此发布的内容不包含 WASM 模块。

## 项目目录 [#project-directory]

未指定外部项目时，CCK 会将生成的项目放在 Unity 项目的 `Library/CCKWasmBuilds/{localEditorIdentifier}/` 目录下。csproj 和 `UnityEventRegister.cs` 只有在文件内容变化时才会重写，因此没有改动时仍可沿用增量构建。

## 道具和 avatar 的 WASM 模块 [#prop-and-avatar-modules]

各类内容共用同一套构建流程，只有 `CVR_SCRIPTING_CONTEXT_*` 编译常量不同。加载时，世界模块接入世界链接器，道具和 avatar 的模块则接入道具链接器。即使道具或 avatar 的模块调用了仅限世界使用的 API，也能正常构建和加载，只是这些调用不会产生效果。具体原因见[架构中的两种链接器](architecture.md#two-linkers-world-and-prop)。

## 外部项目路径 [#external-project-path]

设置 `CCKWasmProjectDescriptor.externalProjectPath` 后，CCK 会跳过 csproj 的生成步骤，直接对指定的外部项目运行 `dotnet publish`。需要使用 NuGet 包、自定义目录结构，或让 Unity 以外的工具也能使用同一个 WASM 模块项目时，可以采用这种方式。要引用 NuGet 包，需在项目文件中自行添加 `<PackageReference>` 条目。CCK 发布外部项目时省略 `--source` 参数，所以项目会按 NuGet 配置中的包源还原依赖，而自动生成的项目始终从 nuget.org 还原依赖。

启动 `dotnet` 前，CCK 会从该进程继承的编辑器环境中移除 `MSBuildSDKsPath` 变量，避免本机其他地方设置的 SDK 路径改变构建所用的 SDK。

## Debug 和 Release 构建配置 [#debug-vs-release]

| 配置 | 使用条件 | 命令 | 结果 |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` 且不在 Play Mode 下 | `dotnet publish -c Release` | 生成的 `.wasm` 体积较小、运行较快，且不含调试信息。 |
| Debug | `enableDebugging == true` 或处于 Play Mode | `dotnet publish -c Debug` | 生成的 `.wasm` 体积较大，含有 DWARF 段。`WasmManager` 通过 `WithDebugInfo(true)` 让 Wasmtime 利用这些调试信息生成可用于排查问题的堆栈跟踪。 |

启用 `CCKEditorPrefs.WasmVerboseBuild` 后，CCK 会给发布命令加上 `-bl` 以生成二进制日志，同时通过 `Debug.Log` 逐行记录输出。

## 反射 [#reflection]

csproj 默认设置 `<IlcDisableReflection>true</IlcDisableReflection>`，由 ILC 去掉反射元数据表。这样可以减小模块体积，但任何通过反射访问类型的代码都无法正常执行。启用 `CCKWasmProjectDescriptor.enableReflection` 后，CCK 会移除此属性，使发布的模块完整支持反射，文件体积也会明显增大。

## Unity 事件重新绑定 [#unity-event-rewiring]

在 ``BuildScripts` 时，构建处理器还会扫描所有类型为 `PersistentCall` 的 `SerializedProperty`，即 Unity 序列化后的事件处理数据。对于指向 `WasmBehaviour` 实例的调用，处理器会将目标改为接替它的 `WasmRuntimeBehaviour`，并以字符串形式传入方法名。具体过程见 [Unity 事件重新绑定](unity-events-rewiring.md)。

## 构建产物 [#output]

| 输出 | 说明 |
|--------|-------------|
| `Assets/WasmModule.wasm` | 每次构建都会重新生成的模块二进制文件，请勿提交或手动编辑。 |
| 根 GameObject 上的 `WasmVMAnchor` | 保存脚本行为的元数据，并在运行时指向 WASM 模块。 |
| `{projectDirectory}/UnityEventRegister.cs` | 注册 UnityEvent 的持久化监听器，仅在文件内容变化时重写。 |
| `{projectDirectory}/WasmModule.csproj` | 仅在项目文件内容变化时重写。 |

## 常见构建与运行问题 [#common-issues]

构建进度一直停在 50% 时，通常是在首次安装 .NET SDK 或 WASI SDK。查看进度条文字，如果显示“Installing .NET SDK”，说明下载尚未完成。

`WasmModule` 中的类出现 `error CS0103`，是因为 csproj 通过 `Microsoft.NET.Sdk` 构建，独立于 Unity 的编译器，而 `UnityEngine.Object` 等类型来自 `WasmModule.props` 引入的适配程序集。代码使用的命名空间如果和这些程序集提供的不一致，即使在 Unity 编辑器中能通过编译，到这一步也会报错。

少数绑定仍会抛出 `NotImplementedException`，例如 `Player.SetOriginPosition`，具体见 [CVR 宿主函数](api/cvr-bindings.md)。如果某个调用能通过编译，却在道具或 avatar 上没有效果，说明该 API 仅限世界使用，可在[绑定列表](api/bindings-surface.mdx)中确认。

## 相关页面 [#related]

脚本的编写方式见[编写脚本](authoring.md)，构建完成后模块如何运行见[运行时生命周期](runtime-lifecycle.md)，调用超过时限后的处理方式见[限制](limits.md)。
