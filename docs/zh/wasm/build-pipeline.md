---
title: 构建流程
description: "Build & Test 或 Build & Upload 时的 WASM 构建流程、首次构建安装的内容、构建错误解读及 Debug 和 Release 构建。"
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "6bd203f7a9c0"
---

每次使用 CCK 构建世界、道具或 avatar 时，无论在 CCK 控制面板中点击 Build & Test 还是 Build & Upload，都会编译脚本。本页介绍脚本的构建流程、首次构建时安装的工具、构建失败时的排查方法，以及 CCK Wasm Project Descriptor 中的设置。

## 构建流程 [#what-happens-when-you-build]

CCK 在内容的副本上执行构建，原场景中的脚本和设置会保留。

1. 收集内容中的所有脚本组件，包括激活和非激活对象上的组件，以及项目描述符中 Included Scripts 列出的脚本。
2. 保存各脚本在 Inspector 中的字段值（见[序列化](serialization.md)），并重新绑定以脚本为目标的 UnityEvent 调用（见[从 Unity 事件调用脚本](unity-events-rewiring.md)）。
3. 安装缺失或版本过旧的构建工具。
4. 将收集到的所有脚本文件一同编译为一个模块。进度条会显示“Compiling Wasm”和“Compiling Scripts”。
5. 将生成的模块导入为 `Assets/WasmModule.wasm`（“Importing Compiled Wasm Module”），并与内容一同打包。

不含脚本的内容会跳过编译步骤。构建成功后，Build & Test 会启动 ChilloutVR 并在本地加载内容，Build & Upload 则会继续上传。

## 首次构建 [#the-first-build]

在一台计算机上首次构建时，CCK 会将三项工具下载到 CVRBuildTools 文件夹中，后续构建会重复使用这些工具：

| 文件夹 | 内容 | 下载来源 |
| --- | --- | --- |
| `local-dotnet` | .NET SDK 10.0.100-preview.5.25277.114，编译器 | `dot.net` |
| `wasi-sdk` | WASI SDK 25.0，WebAssembly 工具链 | `github.com` |
| `CCKWasmModule` | CCK WASM 模块 0.0.86，提供脚本编译时使用的 Unity 和 CVR API | `files.chilloutvr.net` |

Windows 上的文件夹为 `%LOCALAPPDATA%\ChilloutVR\CVRBuildTools`，Linux 上则为 `~/.local/share/ChilloutVR/CVRBuildTools`。下载时，进度条会显示“Installing .NET SDK”、“Installing WASI SDK”和“Installing CCK Wasm Module”。首次编译还会下载编译器所需的包：WebAssembly 编译器来自 Microsoft 在 `pkgs.dev.azure.com` 上的 `dotnet-experimental` 包源，其余来自 `nuget.org`。因此首次构建需要几分钟，并且需要能访问这两个站点的互联网连接。如果 CCK 更新后指定了较新的工具版本，下次构建会重新下载。CCK 仅在 Windows 和 Linux 编辑器中安装这些工具。

安装失败时，Console 会显示 `Failed to install .NET SDK 10.0.100-preview.5.25277.114`、`Failed to install WASI SDK 25.0` 或 `Failed to install latest CCK Wasm Module`，并附上失败原因。确认编辑器能够访问上述站点，删除 CVRBuildTools 内安装失败的工具文件夹，再次构建。如果首次编译在还原包时失败，还应确认编辑器能够访问 `pkgs.dev.azure.com` 和 `nuget.org`。

## 构建错误的位置 [#where-build-errors-appear]

编译器报出的错误会以红色文字显示在 Unity 的 Console 中，每个问题占一行，格式如下：

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code 1.
```

`: error` 前面是文件名及行号和列号，后面是错误 ID 和消息。随后构建会因 `WasmCompilationException` 而中止，该异常会重复显示编译器的输出。标题为“Script Compilation Failed”的对话框只会显示“Check logs for more info”，因此应向上滚动查找红色错误行。黄色警告行不会中止构建。

Unity 也会编译脚本，使用的是完整的 Unity API。WASM 编译使用的 CCK WASM 模块只开放其中一部分 API，因此即使代码能通过 Unity 编译，也可能在此处失败。最常见的是沙箱中不存在某个类型或成员，导致 `CS0103` 或 `CS0246`。有些错误会指向构建时生成的文件，如 `Door.WasmBehaviour.g.cs`，原因通常是脚本中的声明，例如 `public readonly` 字段（`CS0192`）或基类中的 `private` 事件方法（`CS0122`）。[编译错误与调试](errors-and-debugging.md)解释了常见错误 ID，[脚本验证器](validator.mdx)则可以在无需 Unity 构建的情况下报告相同的错误。

如果编译成功但模块无法导入，构建会因 `FileNotFoundException: Compiled wasm module Assets/WasmModule.wasm was not found or failed to import.` 而中止。

## Debug 和 Release 构建配置 [#debug-and-release-builds]

| 构建配置 | 使用条件 | 结果 |
| --- | --- | --- |
| Release | Build & Test 和 Build & Upload，且未启用 Enable Debugging | 模块体积较小，运行较快。异常文本不含堆栈跟踪。 |
| Debug | 启用项目描述符中的 Enable Debugging，或使用 CCK 的编辑器测试模式（始终使用 Debug） | 模块体积较大，运行较慢。脚本记录的异常会列出调用经过的各个方法、对应的文件和行号，并引用当时正在执行的语句。 |

Debug 构建有一项可观察到的行为差异：`try` 块内抛出的每个异常都会被另一个异常包装后传入 `catch` 子句，原始异常保存在 `InnerException` 中。因此，`catch (FormatException)` 这类指定异常类型的子句在 Debug 构建中始终无法匹配，包装异常的 `Message` 也不同于原始消息。捕获 `Exception` 后读取 `e.GetBaseException()`，在两种构建配置下都能得到相同的异常（见[脚本的运行方式](architecture.md#when-your-script-throws)）。

排查异常时启用 Enable Debugging，上传前再关闭。

## 反射 [#reflection]

构建时默认移除模块中的反射元数据，以减小体积，因此 `Type.GetType`、`GetMethod`、`Activator.CreateInstance` 等调用无法正常工作。启用项目描述符中的 Enable Reflection 可以保留元数据，但模块体积会明显增大。

## 项目描述符 [#project-descriptor]

CCK Wasm Project Descriptor 是可选组件。需要其中的设置时，在内容根对象（即带有 CVR World、CVR Spawnable 或 CVR Avatar 的对象）上选择 Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor 来添加组件。该组件仅保留在编辑器中，不会上传。

| 字段 | 用途 |
| --- | --- |
| Enable Debugging | 构建 Debug 模块（见上文）。 |
| Enable Reflection | 保留模块中的反射元数据。 |
| Included Scripts | 即使内容中没有对象挂载这些脚本，也会将相应文件编译进模块。每项都有复选框，可取消勾选以排除该项。 |
| Project Defines | 用于 `#if` 的额外编译常量，每项都有复选框。 |
| External Project Path | 自定义 C# 项目所在的文件夹，构建时使用该项目代替自动生成的项目（见下文）。 |

将无需作为组件使用的辅助类加入 Included Scripts。当前游戏版本中，使用 `AddComponent<T>()` 在运行时添加自定义脚本类会抛出异常，因此应预先将这类脚本添加到对象上。要快速添加脚本，可在 Project 窗口中选中脚本，选择 Assets > ChilloutVR > Add To Wasm Project Descriptor，再选择相应的内容。如果缺少项目描述符，CCK 会自动添加。

Project Defines 中的编译常量名称只保留字母、数字和下划线。名称应以字母或下划线开头：当前 CCK 如果需要删除开头的字符，也会从末尾删除相同数量的字符。构建时自动添加的内容类型编译常量见[编译常量](authoring.md#compile-defines)。

## 外部项目路径 [#external-project-path]

需要使用 NuGet 包或自定义项目结构时，设置 External Project Path。CCK 会在该文件夹中运行 `dotnet publish`，无需生成项目文件。CCK 不会将场景中的脚本添加到该项目。还原包时采用自定义 NuGet 设置以及 `WasmModule.props` 提供的两个包源，即 `nuget.org` 和 `pkgs.dev.azure.com` 上的 `dotnet-experimental` 包源。每次构建前，CCK 会将 `UnityEventRegister.cs` 写入该文件夹，构建后要求模块出现在 Unity 项目的 `Assets/WasmModule.wasm`。

因此，自定义项目必须导入 CCK WASM 模块的 `WasmModule.props`，将程序集名称保持为 `WasmModule`，将 `WasmOutputPath` 设为 Unity 项目的 `Assets` 文件夹，自行设置内容类型编译常量，并将 `UnityEventRegister.cs` 与内容实际使用的脚本类一同编译。构建时会按类名为脚本类编号，因此如果项目中多出一个内容未使用的 `WasmBehaviour` 类，游戏就会创建错误的脚本。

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

点击 Generate Project 按钮后，选择一个文件夹，CCK 会在其中生成可作为起点的 `WasmModule.csproj`。该项目已设置输出路径和导入项，保留反射，但不包含内容类型编译常量或脚本列表。没有脚本列表的项目会编译所在文件夹内的所有 `.cs` 文件，包括 `UnityEventRegister.cs`。

## 详细 WASM 构建日志 [#verbose-wasm-build]

CCK 控制面板的 Settings 选项卡中有 Verbose Wasm Build 开关。启用后，编译器输出的每一行都会显示在 Console 中，同时编译器会在项目文件夹中写入二进制构建日志（`msbuild.binlog`）。自动生成的项目存放在 Unity 项目的 `Library/CCKWasmBuilds/` 下，所在文件夹以 CCK 为每个内容分配的 ID 命名。

## 构建产物 [#build-output]

| 输出 | 说明 |
| --- | --- |
| `Assets/WasmModule.wasm` | 上次构建的内容对应的模块。每次构建都会覆盖该文件，因此不要手动编辑，也不要将其纳入版本控制。 |
| `Library/CCKWasmBuilds/<id>/WasmModule.csproj` | 自动生成的项目。仅在文件内容变化时重写。 |
| `Library/CCKWasmBuilds/<id>/UnityEventRegister.cs` | 根据脚本的 UnityEvent 字段生成。仅在文件内容变化时重写。 |

## 相关页面 [#related]

[编写 WASM 脚本](authoring.md)介绍脚本的编写方法，[编译错误与调试](errors-and-debugging.md)介绍各错误 ID 和游戏日志，[故障排查](troubleshooting.md)介绍首次构建时常见的问题。
