---
title: "Skriptning i Lua"
description: "ChilloutVR kör Lua-skript på avatarer, props och världar med en modifierad MoonSharp-tolk. Du lägger till skripten med komponenten CVRLuaClientBehaviour."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR kör [Lua](https://lua.org/about.html) med en modifierad version av tolken [MoonSharp](https://moonsharp.org). Du lägger till ett skript på en avatar, prop eller värld med komponenten `CVRLuaClientBehaviour`. Varje klient som laddar innehållet kör skriptet.

Skript körs bara för spelare som har valt någon av Steam-grenarna public-scripting och public-nightly. Grenen public-scripting följer den stabila utgåvan. Standardgrenen public kör inga Lua- eller WASM-skript.

## Vad ett skript kan göra

Ett skript tar emot händelser av samma slag som i Unity (`Start`, `Update`, kollisioner och liknande) och spelhändelser från CVR, till exempel när en spelare ansluter, en avatar laddas eller anslutningen till en instans ändras. Du har också tillgång till globala API:er (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), lokal lagring mellan körningar via `Storage` och omslag för Unity- och CCK-typer som du laddar med `require(...)`. För varje medlem i ett omslag gäller behörighetsmodellen med fyra dimensioner som beskrivs i [Kontext och behörigheter](/lua/api/context-and-permissions/).

Skript körs bara på klienten. Varje spelare kör sitt eget exemplar, och det aktuella spelbygget saknar en nätverksmodul för Lua.

Namnet skrivs *Lua* och betyder måne på portugisiska. Det är ingen förkortning.

## Börja här

| Sida | Innehåll |
| --- | --- |
| [Kom igång](/lua/getting-started/) | Ställ in VSCode för ett CCK-projekt. |
| [Ditt första skript](/lua/hello-world/) | Skriv ett skript som skriver ut "Hello, world!" och ladda upp det på en prop. |
| [API-referens](/lua/api/) | Globala variabler och funktioner, händelser, bindningar och behörigheter. |
| [Säkerhetsråd](/lua/security/) | Vad ett skript på klienten kan skydda och var skyddet upphör. |
| [Skriv Lua-skript med AI-stöd](/lua/ai-assisted-authoring/) | Se till att skript skrivna av språkmodeller håller sig till de API:er som finns. |

## Exempel och recept

I [Exempelskript](/lua/examples/) hittar du kompletta skript för bland annat stråltest, lokal lagring mellan körningar och meshgenerering vid körtid. I [Recept](/lua/recipes/) finns korta kodexempel för vanliga uppgifter. I [Ändringsloggen](/lua/changelog/) ser du hur API:t har ändrats mellan spelversionerna.
