---
title: "Lua-konfiguration"
description: "Konfigurera ett CCK-projekt för redigering av ChilloutVR:s Lua-skript i VSCode med tillägget LuaLS och skapa en första skriptresurs."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "9325510391c0"
---

ChilloutVR:s Lua-skript är vanliga textfiler som redigeras utanför Unity. CCK har stöd för redigeraren VSCode med tillägget `sumneko.lua` (LuaLS). Installera båda och välj sedan *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* i Unity en gång per projekt.

## Installation av verktygen [#install-the-tools]

Ett fungerande CCK-projekt i Unity samt [Visual Studio Code](https://code.visualstudio.com/) med tillägget [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua) krävs.

För att testa skript i spelet krävs även Steam-grenen public-scripting eller public-nightly, eftersom standardgrenen inte kör skript.

## Projektkonfiguration [#configure-the-project]

Konfigurationen behöver bara göras en gång per projekt.

1. Stäng alla fönster i VSCode, eftersom redigeraren annars kan skriva över inställningsfilen medan den är öppen.
2. Välj *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* i Unity-redigeraren.

Menyvalet lägger till CCK:s mapp `LuaStubs/Common` under `Lua.workspace.library` i projektets `.vscode/settings.json`. Om samma alternativ väljs igen tas posten bort, och en bock vid menyvalet visar att projektet är konfigurerat. När konfigurationen är klar erbjuder CCK att öppna tilläggets sida och Lua-dokumentationen.

:::note
I CCK 4.0.3 Preview.2 levereras `LuaStubs/Common` med bara filen `config.json` och en tom mapp med namnet `library`. LuaLS får därför tillgång till mappen men inga API-definitioner, så spelets API saknas helt bland kodförslagen. Det faktiska API:et beskrivs i [API-referensen](/lua/api/) och [Bindningskatalogen](/lua/api/bindings/).
:::

## Projektmappen i VSCode [#open-the-project-not-the-file]

Öppna projektmappen (mappen som innehåller `Assets`) i VSCode i stället för enskilda `*.lua`-filer. LuaLS läser arbetsytans inställningar från den mappen, och utan dem fungerar varken kodförslag eller kodkontroll.

## Nytt Lua-skript [#create-a-script]

Högerklicka på en mapp i fönstret Project och välj *Create* > *CVR Lua Script*. Den nya filen, som heter `NewLuaScript.lua` tills den får ett nytt namn, skapas från CCK:s mall med de tomma funktionerna `Start()` och `Update()`. Dra filen till fältet Script Asset på en `CVR Lua ClientBehaviour`-komponent. Fältet accepterar bara `.lua`-filer.

Unity lagrar skriptets text i resursen när filen importeras, och det är den lagrade texten som följer med vid uppladdningen. Växla tillbaka till Unity efter redigering i VSCode så att Unity hinner läsa in ändringen innan innehållet byggs. I Inspector visas den text som komponenten för närvarande har, vilket gör det enkelt att kontrollera.

Fortsätt med [Det första Lua-skriptet](/lua/hello-world/).
