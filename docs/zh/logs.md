---
title: "游戏日志"
description: "了解 ChilloutVR 把日志写在哪里、如何从游戏内打开、日志里有哪些信息，以及如何查阅 CCK 构建时的 Unity 编辑器日志。"
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

游戏出问题时，无论是角色被屏蔽、世界加载失败，还是脚本运行异常，通常都能从游戏日志找到线索。ChilloutVR 把这些信息都写入 Unity 标准的游戏运行日志 `Player.log`。别人帮你排查时，通常会先请你提供这个文件。

## 日志在哪里

游戏会把 `Player.log` 写入 Unity 的持久数据目录。对 ChilloutVR 来说，这个目录是 `ChilloutVR\ChilloutVR` 文件夹，位于 `AppData\LocalLow` 下。

| 系统 | 文件夹 |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux（使用 Proton） | 游戏所在 Steam 库中的 `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` |

在 Windows 上，你可以把 `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` 直接粘贴到文件资源管理器的地址栏，或粘贴到用 Win+R 打开的「运行」窗口。

每次启动游戏都会新建一份 `Player.log`，并把上一次的日志重命名为 `Player-prev.log`。请在重启游戏之前拿到日志。如果你已经重启过一次，要找的那次日志还在 `Player-prev.log` 里。再重启一次，它就会被覆盖。

## 从游戏内打开日志

打开主菜单，进入 Settings，选择 Support 分类，再点击「Open Logs Folder」。在 Windows 上，文件资源管理器会打开并选中 `Player.log`。如果文件还没生成，就只打开文件夹。在 Proton 下，这个按钮会启动 Wine 自带的资源管理器，直接按上表路径打开文件夹会更快。

## 日志里有什么

开头几行记录了游戏版本、当前使用的 Steam 分支和构建 ID，以及启动时使用的数据路径。报告问题时请附上这些信息，因为公开分支和需要主动加入的分支（如 public-nightly）经常有不同的表现。

游戏自身记录的日志行带有时间戳和写入该行的方法名，例如 `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` 由 Unity 直接写入的日志行没有时间戳，后面通常跟着几行堆栈跟踪。排查时先看错误和异常，在文件里搜索 `Exception` 或 `Error` 就能快速找到它们。

要查找特定问题，可以搜索下面这些标记。

| 搜索内容 | 能找到什么 |
| --- | --- |
| `[AssetFilter]` | 加载时的内容检查，包括角色、道具或世界何时开始过滤（`AF0000`）、过滤耗时（`AF0002`）、无法移除的组件（`AF0004`），以及尝试恢复旧版内容的着色器（`AF0010`）。 |
| `[Lua]` | Lua 脚本的输出和错误，后面跟着脚本所在对象的路径和脚本名称。 |
| `threw` | WASM 宿主函数在脚本中抛出了异常。[编译错误与调试](/wasm/errors-and-debugging/)介绍了怎么读这些日志。 |

WASM 脚本的 `Debug.Log`、`Debug.LogWarning` 和 `Debug.LogError`，以及 Lua 脚本的 `print`，都会写到同一个文件里。WASM 的这几种输出没有专用标记，你可以在消息开头加上容易搜索的标记，例如 `[Door]`。

## 分享日志

日志是纯文本，你可以用任何文本编辑器打开，也可以直接附在错误报告或求助帖里。日志可能包含你的用户名、你加载过的世界和内容的 ID，以及 Windows 用户文件夹的路径。公开发布前，先浏览一遍。

## Unity 编辑器日志（CCK 构建） [#the-unity-editor-log-cck-builds]

用 CCK 构建或上传时遇到的问题不会写入 `Player.log`。你可以在 Unity 的 Console 中看到这些问题，Unity 也会把它们写入编辑器日志。

| 系统 | 编辑器日志 |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

和游戏运行日志一样，Unity 会把上一次的编辑器日志保存在同一目录下，文件名为 `Editor-prev.log`。编辑器日志还会记录崩溃详情，编辑器崩溃时，Console 来不及显示这些信息。

## 相关页面

[在 Linux 上使用 ChilloutVR](/linux/)介绍了常见 Proton 问题的解决方法。如果遇到脚本问题，[编译错误与调试](/wasm/errors-and-debugging/)会带你排查 WASM 从构建到游戏内运行的错误，[Lua 栏目](/lua/)则介绍了 Lua 脚本编写。
