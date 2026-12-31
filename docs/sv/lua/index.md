---
title: "Lua-skript i ChilloutVR"
description: "ChilloutVR kör Lua-skript på avatarer, props och i världar med en modifierad MoonSharp-tolk. Skripten kopplas till komponenten CVR Lua ClientBehaviour."
tags: [lua, overview]
sourceHash: "3cf935876c5e"
---

ChilloutVR kör [Lua](https://lua.org/about.html)-skript med en modifierad version av tolken [MoonSharp](https://www.moonsharp.org/). En `.lua`-fil kopplas till en avatar, prop eller värld med komponenten `CVR Lua ClientBehaviour`, varefter innehållet laddas upp med CCK. Lua passar för enkla beteenden som reagerar på spelare och händelser, exempelvis en dörr som öppnas för ägaren, en prop som följer spelaren eller en värld som sparar en inställning.

## Skriptens körning [#where-scripts-run]

Skript körs bara för spelare som själva har valt Steam-grenen public-scripting, som följer den stabila utgåvan, eller public-nightly. Standardgrenen public tar bort Lua-komponenter från allt innehåll, så innehållet behöver fungera även utan skriptet.

Varje spelare kör en egen kopia av skriptet på sin dator. Den aktuella spelbuilden saknar nätverksstöd för Lua, så kopiorna på olika datorer kan inte kommunicera med varandra. Vilka spelare som kör skriptet beror på innehållstypen:

| Innehåll | Vem kör skriptet? |
| --- | --- |
| Avatar | Som standard bara spelaren som bär avataren. Avmarkera "Run only for Avatar's Wearer" på komponenten för att skriptet ska köras på alla klienter som läser in avataren. |
| Prop | Som standard bara spelaren som spawnade propen. Avmarkera "Run only for Prop's Spawner" för att skriptet ska köras på alla klienter som läser in propen. |
| Värld | Alla spelare i världen. |

Spelare kan dessutom blockera avatar- och propskript via filtret Scripts i inställningarna för innehållsfilter. Som standard körs bara skript på innehåll som bärs eller har spawnats av vänner. Eget innehåll räknas också som en väns innehåll. Världsskript kan inte blockeras på det sättet. Mer information finns under [Kontext och behörigheter](/lua/api/context-and-permissions/).

## Skriptens funktioner och åtkomst [#what-a-script-can-do]

Ett skript definierar funktioner som spelet anropar vid Unity-händelser som `Start`, `Update` och kollisioner, samt vid spelhändelser som när en spelare ansluter, en avatar läses in eller instansens anslutning ändras. I funktionerna finns tillgång till spelets globala API:er (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), lokal lagring mellan körningar via `Storage` och Unity- och CCK-typer som läses in med `require(...)`.

Ett skript kan läsa nästan allt i scenen. Egenskaper kan bara ändras på objekt inom det egna innehållet, och samma begränsning gäller de flesta metoder som ändrar något. Några fungerar även på annat innehåll, exempelvis `AudioSource.Play`, `Rigidbody.AddForce`, materialändringar via `renderer.material` och anrop till andra skript. Vissa anrop fungerar bara för innehållets ägare eller för en viss innehållstyp. Ett otillåtet anrop orsakar ett fel som stoppar skriptet. Spelarna får inget meddelande om felet, men det går att hitta i spelloggen eller i Lua-konsolen i huvudmenyn.

Skript kan inte fånga fel eftersom `pcall` och `xpcall` saknas. Kontrollera därför värden före användning, exempelvis med `IsValid`. Ett stoppat skript förblir stoppat tills innehållet läses in igen. Tolken följer Lua 5.2, så använd biblioteket `bit32` i stället för bitoperatorerna i Lua 5.3. Sidan [Globala variabler och funktioner](/lua/api/globals#standard-library) visar vilka delar av standardbiblioteket som finns tillgängliga.

Namnet skrivs *Lua* och betyder måne på portugisiska. Det är ingen förkortning.

## Guider och referenser [#start-here]

| Sida | Ämne |
| --- | --- |
| [Lua-konfiguration](/lua/getting-started/) | Konfiguration av VSCode för ett CCK-projekt. |
| [Det första Lua-skriptet](/lua/hello-world/) | Skriptning, uppladdning och testning av en prop som skriver ut "Hello, world!". |
| [API-referens](/lua/api/) | Globala variabler och funktioner, händelser, spel-API:er, bindningar och behörigheter. |
| [Säkerhetsråd för Lua-skript](/lua/security/) | Vilket skydd skript på klienten kan ge och vilka gränser skyddet har. |
| [AI-stöd för Lua-skript](/lua/ai-assisted-authoring/) | Hur skript skrivna av språkmodeller hålls inom de API:er som faktiskt finns. |

## Exempel och recept [#examples-and-recipes]

Bland [exemplen](/lua/examples/) finns kompletta skript med tillhörande konfiguration, från stråltest och lokal lagring mellan körningar till meshgenerering vid körning. [Recepten](/lua/recipes/) innehåller korta kodexempel för vanliga uppgifter. Ändringar i API:t mellan spelversionerna finns i [ändringsloggen](/lua/changelog/).
