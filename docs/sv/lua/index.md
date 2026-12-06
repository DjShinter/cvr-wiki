---
title: "Lua-skript i ChilloutVR"
description: "ChilloutVR kör Lua-skript med en modifierad MoonSharp-tolk. Skripten kopplas till avatarer, props och världar med komponenten CVRLuaClientBehaviour."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

För att köra [Lua](https://lua.org/about.html) använder ChilloutVR en modifierad version av tolken [MoonSharp](https://moonsharp.org). Ett skript kopplas till en avatar, prop eller värld med komponenten `CVRLuaClientBehaviour` och körs av varje klient som läser in innehållet.

För att skripten ska köras behöver spelaren själv välja Steam-grenen public-scripting, som följer den stabila utgåvan, eller public-nightly. Standardgrenen public kör varken Lua- eller WASM-skript.

## Skriptens funktioner och åtkomst [#what-a-script-can-do]

Ett skript tar emot samma slags händelser som i Unity, däribland `Start`, `Update` och kollisioner. Det tar också emot spelhändelser från CVR när exempelvis en spelare ansluter, en avatar läses in eller anslutningen till en instans ändras. Skriptet har tillgång till globala API:er (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) och lokal lagring mellan körningar via `Storage`. Det kan även läsa in bindningar till Unity- och CCK-typer med `require(...)`. Åtkomsten till varje medlem i en sådan bindning kontrolleras enligt modellen med fyra dimensioner som beskrivs i [Kontext och behörigheter](/lua/api/context-and-permissions/).

Varje spelare kör sin egen kopia av skriptet lokalt på klienten. Den aktuella spelbuilden saknar en nätverksmodul för Lua.

Språkets namn skrivs *Lua*, som ett ord med stor begynnelsebokstav, och betyder måne på portugisiska.

## Guider och referenser [#start-here]

| Sida | Ämne |
| --- | --- |
| [Lua-konfiguration](/lua/getting-started/) | Inställningar för VSCode i ett CCK-projekt. |
| [Det första Lua-skriptet](/lua/hello-world/) | Skriptning och uppladdning av en prop som skriver ut ”Hello, world!”. |
| [API-referens](/lua/api/) | Globala variabler och funktioner, händelser, bindningar och behörigheter. |
| [Säkerhetsråd för Lua-skript](/lua/security/) | Vilket skydd ett skript på klienten kan ge och vilka gränser skyddet har. |
| [AI-stöd för Lua-skript](/lua/ai-assisted-authoring/) | Hur skript skrivna av språkmodeller kan hållas inom de API:er som finns. |

## Exempel och recept [#examples-and-recipes]

Bland [exempelskripten](/lua/examples/) finns kompletta skript för bland annat stråltest, lokal lagring mellan körningar och meshgenerering vid körning, medan [recepten](/lua/recipes/) innehåller korta kodexempel för vanliga uppgifter. Ändringar i API:t mellan spelversionerna finns samlade i [ändringsloggen](/lua/changelog/).
