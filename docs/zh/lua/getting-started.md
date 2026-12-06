---
title: "Lua 开发环境配置"
description: "为 CCK 项目配置 VSCode 和 LuaLS 扩展，以便编辑 ChilloutVR 的 Lua 脚本。"
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

ChilloutVR 的 Lua 脚本采用纯文本格式，CCK 支持在装有 `sumneko.lua`（LuaLS）扩展的 VSCode 中编辑这些脚本。安装编辑器和扩展后，每个项目只需在 Unity 中通过 *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* 配置一次。

## 所需工具 [#install-the-tools]

1. 准备一个能在 Unity 中正常使用的 CCK 项目。
2. 安装 [Visual Studio Code](https://code.visualstudio.com/) 及其 [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua) 扩展。

## 项目配置 [#configure-the-project]

以下步骤在每个项目中只需执行一次。

1. 关闭所有 VSCode 窗口，以免 VSCode 在设置文件仍打开时覆盖其中的配置。
2. 依次选择 Unity 编辑器中的 *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*。

选择此菜单项后，CCK 会将 `LuaStubs/Common` 的文件夹路径写入项目的 `.vscode/settings.json`，列为 `Lua.workspace.library` 的一项。菜单项带勾时表示项目已配置，再选一次即可移除这条设置。配置完成后，CCK 会询问是否打开扩展页面和 Lua 文档。

:::note
CCK 4.0.2 Preview.3 随附的 `LuaStubs/Common` 只包含 `config.json` 和一个空的 `library` 文件夹，因此即使 LuaLS 能找到这个目录，也只能读到很少的 API 定义，甚至完全读不到。实际可用的接口见 [API 参考](/lua/api/)和[绑定目录](/lua/api/bindings/)。
:::

## VSCode 工作区 [#open-the-project-not-the-file]

在 VSCode 中打开项目文件夹（`Assets` 的上一级）。如果只打开单个 `*.lua` 文件，LuaLS 就无法从项目文件夹读取工作区设置，自动补全和代码检查也无法正常工作。

## 脚本创建 [#create-a-script]

在 Project 窗口中右键单击文件夹，依次选择 *Create* > *CVR Lua Script*。CCK 会用模板创建脚本文件，并在其中提供空的 `Start()` 和 `Update()` 函数。后续步骤见[第一个 Lua 脚本](/lua/hello-world/)。
