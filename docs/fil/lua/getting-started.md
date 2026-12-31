---
title: "Pagsisimula sa Lua"
description: "Pag-set up ng CCK project para sa pag-edit ng mga Lua script ng ChilloutVR sa VSCode gamit ang LuaLS extension, at paggawa ng unang script asset."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "9325510391c0"
---

Mga plain text file ang mga Lua script ng ChilloutVR na ine-edit sa labas ng Unity. VSCode na may extension na `sumneko.lua` (LuaLS) ang editor na sinusuportahan ng CCK. I-install ang dalawa, saka piliin ang *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* sa Unity nang isang beses sa bawat project.

## Mga kinakailangang tool [#install-the-tools]

Kailangan ang gumaganang CCK project sa Unity at [Visual Studio Code](https://code.visualstudio.com/) na may extension na [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

Para masubukan ang mga script sa laro, kailangan ding gamitin ang public-scripting o public-nightly na Steam branch dahil hindi nagpapatakbo ng mga script ang default na branch.

## Pag-set up ng project [#configure-the-project]

Isang beses lamang kailangan itong gawin sa bawat project.

1. Isara ang lahat ng window ng VSCode dahil maaari nitong mapatungan ang settings file habang nakabukas pa ito.
2. Sa Unity Editor, piliin ang *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

Idinaragdag ng opsyon sa menu ang folder na `LuaStubs/Common` ng CCK sa `Lua.workspace.library` sa loob ng `.vscode/settings.json` ng project. Toggle ang opsyon, kaya inaalis nito ang entry kapag pinili muli. May check mark sa menu habang naka-set up ang project. Pagkatapos ng pag-set up, nag-aalok ang CCK na buksan ang pahina ng extension at ang dokumentasyon ng Lua.

:::note
Sa CCK 4.0.3 Preview.2, ang tanging laman ng folder na `LuaStubs/Common` ay ang `config.json` nito at ang folder na `library` na walang laman. Nakukuha ng LuaLS ang folder pero wala itong nakukuhang depinisyon ng API, kaya hindi alam ng autocomplete ang API ng laro. Para sa aktuwal na API, gamitin ang [Reperensiya ng Lua API](/lua/api/) at ang [Katalogo ng mga binding](/lua/api/bindings/).
:::

## Pagbukas ng buong project sa VSCode [#open-the-project-not-the-file]

Sa VSCode, buksan ang folder ng project (ang folder sa itaas ng `Assets`) sa halip na buksan nang paisa-isa ang mga `*.lua` file. Sa folder na iyon binabasa ng LuaLS ang mga setting ng workspace, at kung wala ang mga ito, hindi gagana ang autocomplete at linting.

## Paggawa ng script [#create-a-script]

Sa Project window, i-right-click ang isang folder at piliin ang *Create* > *CVR Lua Script*. Ang bagong file, na pinangalanang `NewLuaScript.lua` hanggang palitan ang pangalan nito, ay nagmumula sa template ng CCK na may mga function na `Start()` at `Update()` na walang laman. I-drag ito sa field na Script Asset ng component na `CVR Lua ClientBehaviour`. Mga `.lua` file lamang ang tinatanggap ng field.

Kapag ini-import ng Unity ang file, sine-save nito ang teksto ng script sa asset, at ang naka-save na tekstong iyon ang kasama sa upload. Pagkatapos mag-edit ng script sa VSCode, bumalik sa Unity upang makuha nito ang pagbabago bago mag-build. Makikita sa Inspector ng component ang kasalukuyang teksto nito, kaya madali itong masuri.

Pagkatapos nito, magpatuloy sa [Hello World sa Lua](/lua/hello-world/).
