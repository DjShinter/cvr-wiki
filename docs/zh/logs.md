---
title: "游戏日志"
description: "ChilloutVR 日志文件（Player.log）的位置、游戏内的打开方式和日志内容，以及用于排查 CCK 构建问题的 Unity 编辑器日志。"
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "95a54ed3536a"
---

游戏中遇到 avatar 被屏蔽、世界无法加载或脚本运行异常等问题时，通常可以从游戏日志中找到原因。ChilloutVR 将所有日志写入 Unity 的标准游戏日志文件 `Player.log`，协助排查问题时通常也会先索取这份文件。

## 日志位置 [#where-the-log-is]

游戏将 `Player.log` 写入 Unity 的持久数据目录。对于 ChilloutVR，该目录是 `AppData\LocalLow` 下的 `ChilloutVR\ChilloutVR` 文件夹。

| 系统 | 文件夹 |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux（通过 Proton 运行） | 安装游戏的 Steam 库下的 `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` |

在 Windows 上，可直接将 `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` 粘贴到文件资源管理器的地址栏或「运行」对话框（Win+R）中。

每次启动游戏时都会新建 `Player.log`，并将上一次的日志重命名为 `Player-prev.log`。重启游戏前先保存日志。如果已经重启过一次，所需的日志仍保存在 `Player-prev.log` 中，再重启一次就会丢失。

## 游戏内的日志入口 [#opening-it-from-the-game]

打开主菜单，进入 Settings，选择 Support 分类，然后点击「Open Logs Folder」。在 Windows 上，文件资源管理器会打开并选中 `Player.log`（如果文件还不存在，则只打开文件夹）。通过 Proton 运行时，该按钮启动的是 Wine 自带的文件资源管理器，因此直接按上表的路径打开文件夹更快。

## 日志内容 [#what-is-in-it]

日志的前几行记录了游戏版本、当前运行的 Steam 分支及构建 ID，还有启动时使用的数据路径。报告问题时应附上这些信息，因为公开分支与 public-nightly 等需要主动加入的分支往往存在行为差异。

游戏自身记录的日志带有时间戳和写入日志的方法名，例如 `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.`。Unity 直接输出的日志没有时间戳，后面通常会附上几行堆栈跟踪。排查时优先查看错误和异常，在文件中搜索 `Exception` 或 `Error` 即可快速定位。

查找特定问题时，可使用以下关键字。

| 搜索关键字 | 对应的日志内容 |
| --- | --- |
| `[AssetFilter]` | 内容加载时的检查记录，包括何时开始过滤 avatar、道具或世界（`AF0000`）、过滤耗时（`AF0002`）以及未能移除的组件（`AF0004`）。 |
| `[Lua]` | Lua 脚本的输出和错误，后面会注明脚本所在对象的路径及脚本名称。 |
| `threw` | WASM 宿主函数在脚本中抛出了异常。[编译错误与调试](/wasm/errors-and-debugging/)介绍了这类日志的解读方法。 |

WASM 脚本调用 `Debug.Log`、`Debug.LogWarning` 和 `Debug.LogError` 写出的消息，以及 Lua 脚本调用 `print` 输出的消息，都会写入同一个文件。WASM 的这些消息没有专用标记，可在消息开头加上便于搜索的标记，例如 `[Door]`。

## 日志分享 [#sharing-a-log]

日志是纯文本，可用任意文本编辑器打开，也可直接附在错误报告或求助帖中。日志中可能含有用户名、已加载世界和其他内容的 ID，以及 Windows 用户文件夹路径，公开发布前应先浏览一遍。

## Unity 编辑器日志（CCK 构建） [#the-unity-editor-log-cck-builds]

使用 CCK 构建或上传时遇到的问题不会记录在 `Player.log` 中。这些问题会显示在 Unity 的 Console 窗口中，同时也会写入编辑器日志。

| 系统 | 编辑器日志 |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

与游戏日志一样，Unity 会将上一次运行的日志保存在同一目录下的 `Editor-prev.log` 中。编辑器崩溃的详细信息也会留在编辑器日志中，即使 Console 来不及显示。

## 相关页面 [#related]

Linux 上常见的 Proton 问题及解决方法见 [ChilloutVR 的 Linux 使用指南](/linux/)。遇到脚本问题时，[编译错误与调试](/wasm/errors-and-debugging/)介绍了 WASM 从构建到游戏内运行各阶段的错误排查方法，[Lua 脚本](/lua/)则介绍 Lua 脚本的编写方式。
