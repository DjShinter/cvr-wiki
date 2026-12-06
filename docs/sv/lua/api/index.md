---
title: "API-referens för Lua"
description: "Översikt över ChilloutVR:s Lua-API med globala variabler och funktioner, händelser, spel-API:er, lagring, bindningar och behörighetsmodellen."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Referensen beskriver allt som går att anropa från ett Lua-skript i ChilloutVR. För den som är ny i API:t ger [Globala variabler och funktioner](./globals) först en överblick över vad skriptet kommer åt utan `require`, och [Händelser](./events) visar sedan vilka funktioner spelet anropar i skriptet. När orsaken till ett undantag är oklar finns förklaringen oftast under [Kontext och behörigheter](./context-and-permissions).

## Skriptets grunder [#script-basics]

| Sida | Innehåll |
| --- | --- |
| [Globala variabler och funktioner](./globals) | Globala variabler och funktioner som redan är registrerade, samt moduler och hjälpfunktioner. |
| [Händelser](./events) | Funktioner för Unity-händelser och spelhändelser i ChilloutVR. |
| [Lua Behaviour](./lua-behaviour) | Den globala variabeln `Script` och anrop till andra skript. |
| [Kontext och behörigheter](./context-and-permissions) | De fyra dimensioner som kontrolleras vid åtkomst till varje medlem i ett omslag. |

## Spel-API:er [#game-apis]

| Sida | Innehåll |
| --- | --- |
| [PlayerAPI](./player-api) | Spelare, kärnparametrar, rörelse och IK-styrning. |
| [AvatarAPI](./avatar-api) | Avatarer, skelettben, Animator-parametrar och bilder. |
| [InstancesAPI](./instances-api) | Den aktuella instansen. |
| [SpawnableAPI](./spawnable-api) | Props. |
| [WorldAPI](./world-api) | Den aktuella världen. |
| [DebugAPI](./debug-api) | Gizmos som ritas vid körtid. |
| [Storage](./storage) | Lokal lagring mellan körningar. |

## Bindningar [#bindings]

| Sida | Innehåll |
| --- | --- |
| [Bindningskatalogen](./bindings) | Omslagens funktion, `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` och hjälpfunktioner för komponenter. |
| [UnityEngine-bindningar](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` och `UnityEngine.UI`. |
| [CCK- och RCC-bindningar](./bindings-cck) | `CVR.CCK` och `RCC`. |
