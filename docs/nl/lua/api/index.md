---
title: "Naslag voor de Lua-API"
description: "Overzicht van de Lua-API van ChilloutVR, met globale variabelen, gebeurtenissen, API's van het spel, opslag, bindings en het rechtenmodel."
tags: [lua, api]
sourceHash: "528b7858f4f3"
---

Dit naslagwerk behandelt alles wat een Lua-script in ChilloutVR kan aanroepen. Begin bij [Globale variabelen](./globals) voor wat in elk script beschikbaar is zonder `require`, gevolgd door [Gebeurtenissen](./events) voor de functies die het spel in het script aanroept. Als een aanroep een fout veroorzaakt waardoor het script stopt, is de verklaring meestal te vinden bij [Context en rechten](./context-and-permissions).

## Basisbegrippen voor scripts [#script-basics]

| Pagina | Inhoud |
| --- | --- |
| [Globale variabelen](./globals) | De globale variabelen waarmee elk script begint, Bound Objects, modules en de standaardbibliotheek. |
| [Gebeurtenissen](./events) | Gebeurtenisfuncties van Unity en het spel, opstartvolgorde, tijdslimieten en fouten. |
| [Lua-scriptinstantie](./lua-behaviour) | De globale variabele `Script` en aanroepen naar andere scripts. |
| [Context en rechten](./context-and-permissions) | Welke spelers het script uitvoeren, wat het script mag wijzigen, aanroepen die alleen de eigenaar mag doen en fouten bij geweigerde toegang. |

## API's van het spel [#game-apis]

| Pagina | Inhoud |
| --- | --- |
| [PlayerAPI](./player-api) | Spelers, kernparameters, beweging en IK-besturing. |
| [AvatarAPI](./avatar-api) | Avatars, bones, Animator-parameters en afbeeldingen. |
| [InstancesAPI](./instances-api) | De huidige instantie. |
| [SpawnableAPI](./spawnable-api) | Props. |
| [WorldAPI](./world-api) | De huidige wereld. |
| [DebugAPI](./debug-api) | Runtimegizmo's. |
| [Opslag](./storage) | Permanente lokale opslag. |

## Bindings [#bindings]

| Pagina | Inhoud |
| --- | --- |
| [Bindingsoverzicht](./bindings) | De werking van Unity-typen in Lua, de API-objecten van het spel, het opzoeken van componenten en de modules `System`, `CVR` en `TextMeshPro`. |
| [UnityEngine-bindings](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` en `UnityEngine.UI`. |
| [CCK- en RCC-bindings](./bindings-cck) | `CVR.CCK` en `RCC`. |
