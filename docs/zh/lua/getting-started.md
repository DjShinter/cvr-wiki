---
title: "Lua 入门"
description: "配置 CCK 项目，以便用 VSCode 和 LuaLS 扩展编辑 ChilloutVR Lua 脚本。"
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

ChilloutVR 的 Lua 脚本是纯文本文件。CCK 支持使用装有 `sumneko.lua`（LuaLS）扩展的 VSCode 来编辑脚本。装好 VSCode 和扩展后，在 Unity 中依次选择 *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*。每个项目只需设置一次。

## 安装工具

1. 准备一个能正常使用的 Unity CCK 项目。
2. 安装 [Visual Studio Code](https://code.visualstudio.com/)，并在其中安装 [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua) 扩展。

## 配置项目

每个项目只需配置一次。

1. 关闭所有 VSCode 窗口，以免 VSCode 在设置文件仍处于打开状态时覆盖它。
2. 在 Unity 编辑器中依次选择 *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*。

这个菜单项会将 CCK 的 `LuaStubs/Common` 文件夹添加到项目 `.vscode/settings.json` 的 `Lua.workspace.library` 中。菜单项带勾表示项目已经配置，再选一次就会移除这条配置。配置完成后，CCK 会询问是否打开扩展页面和 Lua 文档。

:::note
在 CCK 4.0.2 Preview.3 中，`LuaStubs/Common` 文件夹只包含 `config.json` 和一个空的 `library` 文件夹。LuaLS 能找到这个文件夹，但几乎读不到 API 定义。要确认有哪些 API 可用，请查阅 [API 参考](/lua/api/)和[绑定目录](/lua/api/bindings/)。
:::

## 打开整个项目

在 VSCode 中打开项目文件夹（`Assets` 的上一级），再从项目里打开 `*.lua` 文件。LuaLS 从项目文件夹读取工作区设置。缺少这些设置时，自动补全和代码检查都无法工作。

## 创建脚本

在 Project 窗口中右键单击一个文件夹，然后依次选择 *Create* > *CVR Lua Script*。CCK 会按模板创建文件，其中包含空的 `Start()` 和 `Update()` 函数。接下来可以跟着[你的第一个脚本](/lua/hello-world/)继续操作。
