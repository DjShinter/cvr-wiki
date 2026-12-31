---
title: 快速入门
description: '编写、构建并运行第一个 ChilloutVR WASM 脚本，在游戏日志中输出一行 "Hello, world!"。'
tags: [wasm, quickstart, tutorial]
sourceHash: "b4f1d141b8e6"
---

本页介绍如何从空脚本开始，在游戏日志中输出一条消息。创建 `WasmBehaviour`，将其添加到世界中的对象上，通过 Build & Test 构建，再到日志中查找消息。有 Unity 脚本编写经验的话，除了首次下载工具所需的时间，整个过程只需几分钟。

## 准备工作 [#what-you-need]

ChilloutVR 必须使用 public-scripting 测试分支（public-nightly 也可以）。默认分支会移除所加载的所有世界、道具和 avatar 上的 WASM 脚本，因此脚本无法运行。Unity 项目中需要安装 ChilloutVR CCK 及其 WASM 脚本包，使用 Windows 或 Linux 上 2021.3.19f1 至 2022.3.61f1 版本的编辑器，并将构建目标设为 Windows。如果编辑器版本超出此范围，CCK 会拒绝构建并显示 "Unity version '...' is not supported."。在 Linux 上，按 [Linux](/linux) 页面的说明添加 Windows Build Support。WASM CCK 仍处于封闭测试阶段，不同发布版本之间的 API 也仍会发生变化。

首次构建时需要联网下载编译工具，耗时几分钟。后续构建只需几秒。

## 第 1 步：脚本创建 [#step-1-create-the-script]

在 Project 窗口中选择 Create > CVR Wasm Behavior (C#)，将文件命名为 `HelloWorld`。打开文件，在 `Start` 中加入一行日志输出代码。

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("[HelloWorld] Hello, world!");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

模板中有三处关键声明。`using WasmScripting;` 引入 `WasmBehaviour` 及相关特性。`: WasmBehaviour` 取代了脚本无法使用的 `MonoBehaviour`。必须保留 `partial`，因为构建时会生成类的另一部分定义。日志不会标明每行消息是由哪个脚本输出的，因此在消息开头加上 `[HelloWorld]` 标签可以方便查找。

## 第 2 步：添加脚本组件 [#step-2-put-it-in-your-content]

首次测试使用世界。当前游戏版本中，Build & Test 无法生成道具（ChilloutVR 显示 "Loading local test prop"，但没有道具出现），而 avatar 脚本几乎每次调用都会抛出异常（见 [avatar 脚本](permissions.md#avatar-scripts)）。如需测试道具脚本，上传道具后在游戏中生成。

1. 选择世界场景中的一个对象，空对象也可以。
2. 在 Inspector 窗口中选择 Add Component，搜索并添加 `HelloWorld`。

无需其他配置，CCK 会在构建时找到脚本。

## 第 3 步：构建与测试 [#step-3-build-and-test]

1. 打开 CCK 控制面板，选择要测试的世界。
2. 将构建模式切换为 Local Test，点击 Build & Test。
3. 等待首次构建完成，进度条会显示 "Installing .NET SDK"、"Installing WASI SDK" 和 "Installing CCK Wasm Module"。随后进入 "Compiling Wasm" 阶段，ChilloutVR 将启动并加载构建的内容。

如果构建失败，Unity 的 Console 中会有红色日志说明原因。参见[构建流程](build-pipeline.md#where-build-errors-appear)中的日志解读说明。

## 第 4 步：日志确认 [#step-4-find-your-message]

无需手动加入实例。ChilloutVR 会退出当前实例，将世界加载到只有本地玩家的本地测试实例，并显示 "Loading local test world"。世界加载完成后，脚本立即运行 `Start`。打开游戏日志，搜索 `[HelloWorld]`。

```text
[HelloWorld] Hello, world!
```

在 Windows 上，日志文件为 `Player.log`，位于 `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` 中。在 Proton 下，日志位于游戏 Proton 前缀内的对应文件夹 `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/`。在游戏中选择 Settings > Support > Open Logs Folder 即可打开该文件夹。每次启动游戏都会生成新的日志，因此应在重启前查看。[编译错误排查与运行时调试](errors-and-debugging.md)进一步说明了如何阅读日志。

## 后续阅读 [#what-to-read-next]

[编写 WASM 脚本](authoring.md)介绍脚本类的编写规则及脚本之间的协作方式。[事件](events.md)列出了脚本可响应的所有事件，如 `Update`、`OnPlayerJoined` 和触发器事件。[脚本的访问范围](permissions.md)解释某些调用抛出异常的原因。[脚本生命周期](runtime-lifecycle.md)介绍各阶段的执行时机及运行脚本的客户端。

[示例](/wasm/examples/)从此处的基础功能入手，逐步实现一套完整的竞速系统。[故障排查](troubleshooting.md)涵盖初次使用时的常见问题，包括首次构建时进度似乎停滞、类型在 Unity 中能编译但在构建时无法编译，以及脚本编译成功后运行时无效果。
