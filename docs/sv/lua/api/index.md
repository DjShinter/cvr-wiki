---
title: "API-referens för Lua"
description: "Översikt över ChilloutVR:s Lua-API med globala variabler och funktioner, händelser, spel-API:er, lagring, bindningar och behörighetsmodellen."
tags: [lua, api]
sourceHash: "528b7858f4f3"
---

Referensen omfattar allt som går att anropa från ett Lua-skript i ChilloutVR. En bra början för nya skriptare är [Globala variabler och funktioner](./globals), som beskriver vad skriptet får tillgång till utan `require`, och sedan [Händelser](./events), som beskriver vilka funktioner spelet anropar i skriptet. Om skriptet stoppas med ett fel vid ett anrop finns förklaringen oftast på sidan [Kontext och behörigheter](./context-and-permissions).

## Skriptets grunder [#script-basics]

| Sida | Innehåll |
| --- | --- |
| [Globala variabler och funktioner](./globals) | De globala variabler och funktioner som finns när skriptet startar, Bound Objects, modulerna och standardbiblioteket. |
| [Händelser](./events) | Funktioner för Unity-händelser och spelhändelser, startordning, tidsgränser och fel. |
| [Lua Behaviour](./lua-behaviour) | Den globala variabeln `Script` och anrop till andra skript. |
| [Kontext och behörigheter](./context-and-permissions) | Vilka spelare som kör skriptet, vad skriptet får ändra, anrop som bara ägaren får göra samt åtkomstfel. |

## Spel-API:er [#game-apis]

| Sida | Innehåll |
| --- | --- |
| [PlayerAPI](./player-api) | Spelare, kärnparametrar, rörelse och IK-styrning. |
| [AvatarAPI](./avatar-api) | Avatarer, skelettben, Animator-parametrar och bilder. |
| [InstancesAPI](./instances-api) | Den aktuella instansen. |
| [SpawnableAPI](./spawnable-api) | Props. |
| [WorldAPI](./world-api) | Den aktuella världen. |
| [DebugAPI](./debug-api) | Gizmos vid körtid. |
| [Storage](./storage) | Lokal lagring mellan körningar. |

## Bindningar [#bindings]

| Sida | Innehåll |
| --- | --- |
| [Bindningskatalogen](./bindings) | Hur Unity-typer fungerar i Lua, spel-API-objekten, komponentsökningar och modulerna `System`, `CVR` och `TextMeshPro`. |
| [UnityEngine-bindningar](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` och `UnityEngine.UI`. |
| [CCK- och RCC-bindningar](./bindings-cck) | `CVR.CCK` och `RCC`. |
