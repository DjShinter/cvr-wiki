---
title: "Naslag voor de Lua-API"
description: "Naslag voor de Lua-API van ChilloutVR, met globale variabelen, gebeurtenissen, API's van het spel, opslag, bindings en het rechtenmodel."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Dit naslagwerk behandelt alles wat een Lua-script in ChilloutVR kan aanroepen. Begin bij [Globale variabelen](./globals) voor wat standaard in elk script beschikbaar is zonder `require`, en ga dan naar [Gebeurtenissen](./events) voor de functies die CVR in het script aanroept. Als een aanroep om onduidelijke redenen tot een uitzondering leidt, staat de verklaring meestal bij [Context en rechten](./context-and-permissions).

## Basisbegrippen voor scripts [#script-basics]

| Pagina | Inhoud |
| --- | --- |
| [Globale variabelen](./globals) | Globale variabelen die vooraf zijn geregistreerd, modules en hulpfuncties. |
| [Gebeurtenissen](./events) | Afhandelingsfuncties voor gebeurtenissen van Unity en CVR. |
| [Lua-scriptinstantie](./lua-behaviour) | De globale variabele `Script` en aanroepen naar andere scripts. |
| [Context en rechten](./context-and-permissions) | Toegangscontrole op vier assen voor elk API-element van een wrapper. |

## API's van het spel [#game-apis]

| Pagina | Inhoud |
| --- | --- |
| [PlayerAPI](./player-api) | Spelers, kernparameters, beweging en IK-besturing. |
| [AvatarAPI](./avatar-api) | Avatars met hun bones, Animator-parameters en afbeeldingen. |
| [InstancesAPI](./instances-api) | Gegevens over de huidige instantie. |
| [SpawnableAPI](./spawnable-api) | Gegevens over props. |
| [WorldAPI](./world-api) | Gegevens over de huidige wereld. |
| [DebugAPI](./debug-api) | Runtimegizmo's in het spel. |
| [Opslag](./storage) | Gegevens permanent lokaal bewaren. |

## Bindings [#bindings]

| Pagina | Inhoud |
| --- | --- |
| [Bindingsoverzicht](./bindings) | De werking van wrappers, plus `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` en de hulpfuncties voor componenten. |
| [UnityEngine-bindings](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` en `UnityEngine.UI`. |
| [CCK- en RCC-bindings](./bindings-cck) | `CVR.CCK` en `RCC`. |
