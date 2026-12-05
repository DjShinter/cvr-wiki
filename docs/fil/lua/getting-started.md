---
title: "Pagsisimula sa Lua"
description: "I-set up ang CCK project para makapag-edit ka ng mga ChilloutVR Lua script sa VSCode gamit ang LuaLS extension."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Mga plain text file ang mga Lua script para sa ChilloutVR. VSCode na may extension na `sumneko.lua` (LuaLS) ang editor na sinusuportahan ng CCK. I-install ang dalawa, saka patakbuhin ang *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* sa Unity nang isang beses sa bawat project.

## I-install ang mga tool

1. Maghanda ng gumaganang CCK project sa Unity.
2. I-install ang [Visual Studio Code](https://code.visualstudio.com/) at ang [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua) na extension.

## I-set up ang project

Isang beses mo lang itong kailangang gawin sa bawat project.

1. Isara ang lahat ng window ng VSCode para maiwasan nitong ma-overwrite ang settings file habang bukas pa iyon sa editor.
2. Sa Unity Editor, piliin ang *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

Idinadagdag ng menu item ang folder na `LuaStubs/Common` ng CCK sa `Lua.workspace.library` sa `.vscode/settings.json` ng project. Toggle ito. Kapag pinili mo ulit, aalisin nito ang entry. May check mark sa menu habang naka-set up ang project. Pagkatapos ng setup, itatanong ng CCK kung gusto mong buksan ang page ng extension at ang dokumentasyon ng Lua.

:::note
Sa CCK 4.0.2 Preview.3, dalawa lang ang laman ng `LuaStubs/Common`, ang `config.json` at ang folder na `library` na walang laman. Nakikita ng LuaLS ang folder pero kakaunti o wala itong nakukuhang API definition. Para makita kung ano talaga ang magagamit mo sa API, tingnan ang [Reperensiya ng API](/lua/api/) at ang [Katalogo ng mga Binding](/lua/api/bindings/).
:::

## Buksan ang buong project

Sa VSCode, buksan ang folder ng project (ang folder sa itaas ng `Assets`) para ma-edit ang mga `*.lua` file. Doon binabasa ng LuaLS ang settings ng workspace. Kailangan nito ang mga setting na iyon para gumana ang autocomplete at linting.

## Gumawa ng script

I-right-click ang isang folder sa Project window at piliin ang *Create* > *CVR Lua Script*. Gagamitin ng bagong file ang template ng CCK na may mga function na `Start()` at `Update()` na wala pang laman. Pagkatapos, sundan ang [Una Mong Script](/lua/hello-world/).
