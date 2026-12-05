---
title: "Kom igång med Lua"
description: "Ställ in ett CCK-projekt så att du kan redigera Lua-skript för ChilloutVR i VSCode med tillägget LuaLS."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Lua-skript för ChilloutVR är vanliga textfiler. CCK stöder redigering i VSCode med tillägget `sumneko.lua` (LuaLS). Installera båda och kör sedan *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* i Unity en gång per projekt.

## Installera verktygen

1. Se till att du har ett fungerande CCK-projekt i Unity.
2. Installera [Visual Studio Code](https://code.visualstudio.com/) och tillägget [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Ställ in projektet

Du behöver bara göra det här en gång per projekt.

1. Stäng alla VSCode-fönster så att VSCode inte skriver över inställningsfilen medan den är öppen.
2. Välj *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* i Unity.

Menyvalet lägger till CCK-mappen `LuaStubs/Common` i `Lua.workspace.library` i projektets `.vscode/settings.json`. Välj samma alternativ igen om du vill ta bort posten. Så länge projektet är inställt visas en bock vid alternativet. Efter inställningen erbjuder CCK dig att öppna tilläggets sida och Lua-dokumentationen.

:::note
I CCK 4.0.2 Preview.3 innehåller `LuaStubs/Common` bara filen `config.json` och en tom `library`-mapp. LuaLS hittar därför mappen men får få eller inga API-definitioner. Vilka funktioner och typer du kan använda framgår av [API-referensen](/lua/api/) och [Bindningskatalogen](/lua/api/bindings/).
:::

## Öppna hela projektmappen

Öppna projektmappen (mappen ovanför `Assets`) i VSCode. LuaLS läser arbetsytans inställningar från den mappen. Om du bara öppnar enskilda `*.lua`-filer saknas inställningarna som behövs för automatisk komplettering och kodkontroll.

## Skapa ett skript

Högerklicka på en mapp i fönstret Project och välj *Create* > *CVR Lua Script*. Den nya filen utgår från CCK:s mall och innehåller de tomma funktionerna `Start()` och `Update()`. Fortsätt med [Ditt första skript](/lua/hello-world/).
