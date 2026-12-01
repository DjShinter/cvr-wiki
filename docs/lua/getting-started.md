---
title: "Getting Started with Lua"
description: "Set up a CCK project so VSCode and the LuaLS extension can edit ChilloutVR Lua scripts."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
---

Lua scripts for ChilloutVR are plain text files, and the editor the CCK supports is VSCode with the `sumneko.lua` (LuaLS) extension. Install both, then run *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* in Unity once per project.

## Install the tools

1. A working CCK project in Unity.
2. [Visual Studio Code](https://code.visualstudio.com/) with the [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua) extension.

## Configure the project

You only need to do this once per project.

1. Close all VSCode windows, otherwise VSCode can overwrite the settings file while it has it open.
2. In the Unity Editor, run *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

The menu item adds the CCK's `LuaStubs/Common` folder to `Lua.workspace.library` in the project's `.vscode/settings.json`. It works as a toggle: running it again removes the entry, and the menu shows a check mark while the project is configured. After setup the CCK offers to open the extension page and the Lua docs.

:::note
In CCK 4.0.2 Preview.3 the `LuaStubs/Common` folder ships with only its `config.json` and an empty `library` folder, so LuaLS gets the folder but few or no API definitions. For the actual API surface, use the [API Reference](/lua/api/) and the [Bindings Catalog](/lua/api/bindings/).
:::

## Open the project, not the file

Open the project folder (the one above `Assets`) in VSCode rather than individual `*.lua` files. LuaLS reads the workspace settings from that folder, and without them autocomplete and linting will not work.

## Create a script

Right-click a folder in the Project window and pick *Create* > *CVR Lua Script*. The new file starts from the CCK template with empty `Start()` and `Update()` functions. From there, continue with [Your First Script](/lua/hello-world/).
