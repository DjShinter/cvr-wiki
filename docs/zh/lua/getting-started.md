---
title: "Lua 开发环境配置"
description: "为 CCK 项目配置 VSCode 和 LuaLS 扩展，以便编辑 ChilloutVR 的 Lua 脚本，并创建第一个脚本资源。"
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "9325510391c0"
---

ChilloutVR 的 Lua 脚本是纯文本文件，需要在 Unity 以外的编辑器中编辑。CCK 支持使用装有 `sumneko.lua`（LuaLS）扩展的 VSCode。安装编辑器和扩展后，在 Unity 中依次选择 *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*，每个项目只需配置一次。

## 所需工具 [#install-the-tools]

准备一个能在 Unity 中正常使用的 CCK 项目，并安装 [Visual Studio Code](https://code.visualstudio.com/) 及其 [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua) 扩展。

要在游戏中测试脚本，还需切换到 Steam 的 public-scripting 或 public-nightly 分支，因为默认分支不运行脚本。

## 项目配置 [#configure-the-project]

以下步骤在每个项目中只需执行一次。

1. 关闭所有 VSCode 窗口，以免 VSCode 在设置文件仍打开时覆盖其中的配置。
2. 依次选择 Unity Editor 中的 *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*。

此菜单项会将 CCK 的 `LuaStubs/Common` 文件夹添加到 `Lua.workspace.library` 中，该设置位于项目的 `.vscode/settings.json`。再次选择即可移除该条目。菜单项带勾时表示项目已配置。配置完成后，CCK 会询问是否打开扩展页面和 Lua 文档。

:::note
CCK 4.0.3 Preview.2 随附的 `LuaStubs/Common` 文件夹只有 `config.json` 和一个空的 `library` 文件夹。因此，LuaLS 虽然能找到该文件夹，却无法获得 API 定义，自动补全也无法识别游戏的 API。实际可用的 API 见 [API 参考](/lua/api/)和[绑定目录](/lua/api/bindings/)。
:::

## VSCode 工作区 [#open-the-project-not-the-file]

在 VSCode 中打开项目文件夹（`Assets` 的上一级），不要仅打开单个 `*.lua` 文件。LuaLS 会从项目文件夹中读取工作区设置，缺少这些设置时，自动补全和代码检查都无法正常工作。

## 脚本创建 [#create-a-script]

在 Project 窗口中右键单击文件夹，依次选择 *Create* > *CVR Lua Script*。新建文件默认名为 `NewLuaScript.lua`，由 CCK 根据模板创建，其中包含空的 `Start()` 和 `Update()` 函数。将文件拖入 `CVR Lua ClientBehaviour` 组件的 Script Asset 字段，该字段仅接受 `.lua` 文件。

Unity 导入文件时会将脚本的文本保存在资源中，上传的也是这份已保存的文本。在 VSCode 中修改脚本后，先切回 Unity，让 Unity 在构建前识别变更。组件的 Inspector 窗口会显示当前保存的脚本文本，可在此快速确认。

接下来参阅[第一个 Lua 脚本](/lua/hello-world/)。
