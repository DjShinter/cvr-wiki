---
title: "Lua-konfiguration"
description: "Konfiguration av CCK-projekt för redigering av ChilloutVR:s Lua-skript i VSCode med LuaLS."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

ChilloutVR:s Lua-skript sparas som vanliga textfiler, och CCK har stöd för att redigera dem i VSCode med tillägget `sumneko.lua` (LuaLS). Installera redigeraren och tillägget och välj sedan *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* i Unity en gång per projekt.

## Förutsättningar [#install-the-tools]

1. Utgå från ett fungerande CCK-projekt i Unity.
2. Installera [Visual Studio Code](https://code.visualstudio.com/) med tillägget [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Projektkonfiguration [#configure-the-project]

Det räcker att konfigurera varje projekt en gång.

1. Stäng alla fönster i VSCode så att redigeraren inte kan skriva över inställningsfilen om den är öppen.
2. Välj *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* i Unity-redigeraren.

Menyvalet registrerar CCK:s mapp `LuaStubs/Common` under `Lua.workspace.library` i projektets `.vscode/settings.json`. En bock vid menyvalet visar att projektet är konfigurerat. Om samma alternativ väljs igen tas posten bort. När konfigurationen är klar kan tilläggets sida och Lua-dokumentationen öppnas direkt från CCK.

:::note
I CCK 4.0.2 Preview.3 levereras `LuaStubs/Common` med bara filen `config.json` och en tom mapp med namnet `library`. LuaLS får därför tillgång till mappen, men där finns få eller inga API-definitioner att läsa in. Vilka funktioner och typer som faktiskt är tillgängliga framgår av [API-referensen](/lua/api/) och [Bindningskatalogen](/lua/api/bindings/).
:::

## Projektmappen i VSCode [#open-the-project-not-the-file]

Öppna projektmappen i VSCode, alltså mappen som innehåller `Assets`, så att LuaLS kan läsa arbetsytans inställningar. Om enskilda `*.lua`-filer öppnas direkt kommer LuaLS inte åt de inställningar som krävs för kodförslag och kodkontroll.

## Nytt Lua-skript [#create-a-script]

Högerklicka i fönstret Project på mappen där skriptet ska ligga och välj *Create* > *CVR Lua Script*. CCK skapar då en fil från sin mall med de tomma funktionerna `Start()` och `Update()`. Nästa steg beskrivs i [Det första Lua-skriptet](/lua/hello-world/).
