---
title: "游戏日志"
description: "ChilloutVR 游戏日志的保存位置、游戏内打开入口和日志内容，以及用于排查 CCK 构建问题的 Unity 编辑器日志。"
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

无论是 avatar 显示为已屏蔽、世界加载失败，还是脚本运行异常，通常都能在游戏日志中找到线索。ChilloutVR 将所有运行日志都写入 Unity 的标准游戏日志文件 `Player.log`，协助排查问题的人通常会先索取这份文件。

## 日志位置 [#where-the-log-is]

游戏将 `Player.log` 写入 Unity 的持久数据目录，也就是 `ChilloutVR\ChilloutVR` 文件夹，该文件夹位于 `AppData\LocalLow` 下。

| 系统 | 日志目录 |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux（通过 Proton 运行） | 安装了 ChilloutVR 的 Steam 库下的 `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` |

在 Windows 上，可将 `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` 直接粘贴到文件资源管理器的地址栏，也可按 Win+R 打开「运行」对话框后粘贴该路径。

每次启动时，游戏都会新建 `Player.log`，并将上一次运行的日志重命名为 `Player-prev.log`，因此应在重启游戏前保存所需的日志。如果已重启过一次，所需的会话日志仍在 `Player-prev.log` 中，再启动一次游戏就会覆盖这份日志。

## 游戏内的日志入口 [#opening-it-from-the-game]

打开主菜单，在 Settings 中选择 Support，再点击「Open Logs Folder」。在 Windows 上，系统会打开文件资源管理器并选中 `Player.log`，文件尚未生成时则只打开所在文件夹。在 Proton 下，该按钮会打开 Wine 自带的资源管理器，因此直接按上表中的路径在桌面的文件管理器中打开目录更快。

## 日志内容 [#what-is-in-it]

日志开头几行记录了当前运行的游戏版本、Steam 分支和构建 ID，以及启动时采用的数据路径。常规公开分支与需要主动加入的分支（如 public-nightly）在运行时的表现往往不同，报告问题时应附上这些信息。

由游戏自身的日志记录器写入的每行都带有时间戳和方法名，例如 `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.`。Unity 直接写入的日志行没有时间戳，后面常跟着几行堆栈跟踪。排查时优先查看错误和异常，搜索 `Exception` 或 `Error` 即可快速定位相关条目。

查找特定类型的日志时，可搜索下表中的标记。

| 搜索关键字 | 对应的日志内容 |
| --- | --- |
| `[AssetFilter]` | 加载内容时的检查记录，包括何时开始过滤 avatar、道具或世界（`AF0000`）、过滤耗时（`AF0002`）、未能移除的组件（`AF0004`），以及尝试恢复旧版内容的着色器（`AF0010`）。 |
| `[Lua]` | Lua 脚本的输出和错误，条目末尾会注明脚本所在对象的路径及脚本名称。 |
| `threw` | 表示 WASM 宿主函数在脚本中抛出了异常，条目的解读方法见[编译错误与调试](/wasm/errors-and-debugging/)。 |

WASM 脚本通过 `Debug.Log`、`Debug.LogWarning` 和 `Debug.LogError` 写出的消息，与 Lua 脚本通过 `print` 输出的消息都保存在同一份日志中。由于 WASM 的这些输出没有专用标记，可在消息开头加上便于搜索的标记，例如 `[Door]`。

## 日志分享 [#sharing-a-log]

日志采用纯文本格式，可用任意文本编辑器打开，也可直接附在错误报告或求助帖中。公开发布前，先浏览一遍日志，其中可能包含用户名、已加载的世界及其他内容的 ID，以及 Windows 用户文件夹路径。

## Unity 编辑器日志（CCK 构建） [#the-unity-editor-log-cck-builds]

使用 CCK 构建或上传时，相关问题会显示在 Unity 的 Console 窗口中，同时写入 Unity 编辑器日志，`Player.log` 中则没有这些记录。

| 系统 | 编辑器日志 |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

与游戏日志一样，Unity 会在同一目录下保留上一次运行的编辑器日志，文件名为 `Editor-prev.log`。编辑器崩溃时，Console 来不及显示的详细信息也会记录在编辑器日志中。

## 相关页面 [#related]

Proton 下常见问题的解决方法见 [ChilloutVR 的 Linux 使用指南](/linux/)。遇到脚本问题时，可参阅[编译错误与调试](/wasm/errors-and-debugging/)，按阶段排查 WASM 脚本从构建到游戏内运行的错误。Lua 脚本的编写方法见 [Lua 脚本](/lua/)。
