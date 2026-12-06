---
title: "Pagsisimula sa Lua"
description: "Pag-set up ng CCK project para sa pag-edit ng mga Lua script ng ChilloutVR sa VSCode gamit ang LuaLS extension."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Nasa mga plain text file ang mga Lua script ng ChilloutVR, at para sa pag-edit ng mga ito, sinusuportahan ng CCK ang VSCode na may extension na `sumneko.lua` (LuaLS). Matapos i-install ang editor at ang extension, piliin ang *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* sa Unity nang isang beses sa bawat project.

## Mga kinakailangang tool [#install-the-tools]

1. Tiyaking may gumaganang CCK project sa Unity.
2. I-install ang [Visual Studio Code](https://code.visualstudio.com/) kasama ang extension na [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Pag-set up ng project [#configure-the-project]

Isang beses lamang kailangan ang pag-set up sa bawat project.

1. Isara ang lahat ng window ng VSCode upang hindi mapatungan ng editor ang settings file habang nakabukas pa ito.
2. Piliin sa Unity Editor ang *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

Kapag pinili ang opsyon, idinaragdag ng CCK ang folder nitong `LuaStubs/Common` sa `Lua.workspace.library` sa loob ng `.vscode/settings.json` ng project. Toggle ang opsyon, kaya inaalis nito ang entry kapag muli itong pinili. May check mark sa menu habang naka-set up ang project, at pagkatapos ng pag-set up, nag-aalok ang CCK na buksan ang pahina ng extension at ang dokumentasyon ng Lua.

:::note
Sa CCK 4.0.2 Preview.3, ang tanging laman ng `LuaStubs/Common` ay ang `config.json` at ang folder na `library` na walang laman. Nakikita ng LuaLS ang folder, ngunit kakaunti o walang depinisyon ng API na nakukuha rito. Nasa [Reperensiya ng Lua API](/lua/api/) at [Katalogo ng mga Binding](/lua/api/bindings/) ang aktuwal na saklaw ng API.
:::

## Pagbukas ng project sa VSCode [#open-the-project-not-the-file]

Sa VSCode, buksan ang buong folder ng project (ang folder na naglalaman ng `Assets`). Iwasang buksan nang paisa-isa ang mga `*.lua` file dahil sa folder ng project binabasa ng LuaLS ang mga setting ng workspace na kailangan para gumana ang autocomplete at linting.

## Paggawa ng script [#create-a-script]

Sa window na Project, i-right-click ang isang folder at piliin ang *Create* > *CVR Lua Script*. Gagawa ang CCK ng file mula sa template na may mga function na `Start()` at `Update()` na wala pang laman. Pagkatapos, magpatuloy sa [Hello World sa Lua](/lua/hello-world/).
