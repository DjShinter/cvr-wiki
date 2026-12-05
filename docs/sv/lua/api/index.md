---
title: "Referens för Lua-API:t"
description: "Översikt över ChilloutVR:s Lua-API med globala variabler och funktioner, händelser, spel-API:er, lagring, bindningar och behörighetsmodellen."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Här hittar du allt du kan anropa från ett Lua-skript i ChilloutVR. Börja med [Globala variabler och funktioner](./globals) om du vill veta vad varje skript får utan `require`. Gå sedan till [Händelser](./events) för att se vilka funktioner CVR anropar i ditt skript. Om ett anrop kastar ett undantag och du undrar varför hittar du oftast svaret under [Kontext och behörigheter](./context-and-permissions).

## Grunderna för skript

| Sida | Innehåll |
| --- | --- |
| [Globala variabler och funktioner](./globals) | Förregistrerade globala variabler och funktioner, moduler och hjälpfunktioner. |
| [Händelser](./events) | Händelsefunktioner i Unity och CVR. |
| [Lua Behaviour](./lua-behaviour) | Den globala variabeln `Script` och hur du gör anrop till andra skript. |
| [Kontext och behörigheter](./context-and-permissions) | Åtkomstkontrollen i fyra dimensioner för varje medlem i ett omslag. |

## Spel-API:er

| Sida | Innehåll |
| --- | --- |
| [PlayerAPI](./player-api) | Spelare, kärnparametrar, rörelse och styrning av IK. |
| [AvatarAPI](./avatar-api) | Avatarer, skelettben, Animator-parametrar och bilder. |
| [InstancesAPI](./instances-api) | Den aktuella instansen. |
| [SpawnableAPI](./spawnable-api) | Props. |
| [WorldAPI](./world-api) | Den aktuella världen. |
| [DebugAPI](./debug-api) | Gizmos vid körtid. |
| [Storage](./storage) | Lokal lagring mellan körningar. |

## Bindningar

| Sida | Innehåll |
| --- | --- |
| [Bindningskatalogen](./bindings) | Hur omslagen fungerar, `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` och hjälpfunktionerna för komponenter. |
| [UnityEngine-bindningar](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` och `UnityEngine.UI`. |
| [CCK- och RCC-bindningar](./bindings-cck) | `CVR.CCK` och `RCC`. |
