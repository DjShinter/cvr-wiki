---
title: "Getting Started with Lua"
description: "Set up a CCK project so VSCode and the LuaLS extension can edit ChilloutVR Lua scripts, and create your first script asset."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
---

Lua scripts for ChilloutVR are plain text files that you edit outside Unity. The editor the CCK supports is VSCode with the `sumneko.lua` (LuaLS) extension. Install both, then run *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* in Unity once per project.

## Install the tools

You need a working CCK project in Unity and [Visual Studio Code](https://code.visualstudio.com/) with the [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua) extension.

To test scripts in game you also need to be on the public-scripting or public-nightly Steam branch, because the default branch doesn't run scripts.

## Configure the project

You only need to do this once per project.

1. Close all VSCode windows, otherwise VSCode can overwrite the settings file while it has it open.
2. In the Unity Editor, run *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

The menu item adds the CCK's `LuaStubs/Common` folder to `Lua.workspace.library` in the project's `.vscode/settings.json`. It works as a toggle: running it again removes the entry, and the menu shows a check mark while the project is configured. After setup the CCK offers to open the extension page and the Lua docs.

:::note
In CCK 4.0.3 Preview.2 the `LuaStubs/Common` folder ships with only its `config.json` and an empty `library` folder, so LuaLS gets the folder but no API definitions, and autocomplete knows nothing about the game's API. For the actual API, use the [API Reference](/lua/api/) and the [Bindings Catalog](/lua/api/bindings/).
:::

## Open the project, not the file

Open the project folder (the one above `Assets`) in VSCode rather than individual `*.lua` files. LuaLS reads the workspace settings from that folder, and without them autocomplete and linting will not work.

## Create a script

Right-click a folder in the Project window and pick *Create* > *CVR Lua Script*. The new file, `NewLuaScript.lua` until you rename it, starts from the CCK template with empty `Start()` and `Update()` functions. Drag it into the Script Asset field of a `CVR Lua ClientBehaviour` component; the field only accepts `.lua` files.

Unity stores the script's text in the asset when it imports the file, and that stored text is what goes into your upload. After you edit a script in VSCode, switch back to Unity so it picks up the change before you build. The component's inspector shows the text it currently has, which is a quick way to check.

From here, continue with [Your First Script](/lua/hello-world/).
