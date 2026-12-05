---
title: "Lua API-naslag"
description: "Overzicht van de Lua-API van ChilloutVR, met globale variabelen, gebeurtenissen, API's van het spel, opslag, bindings en toegangsrechten."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Hier vind je alles wat je vanuit een Lua-script in ChilloutVR kunt aanroepen. Begin bij [Globale variabelen](./globals) om te zien wat elk script zonder `require` krijgt. Onder [Gebeurtenissen](./events) vind je de functies die CVR in je script aanroept. Krijg je een uitzondering bij een aanroep en weet je niet waarom, kijk dan bij [Context en rechten](./context-and-permissions).

## Basis van scripts

| Pagina | Inhoud |
| --- | --- |
| [Globale variabelen](./globals) | Vooraf geregistreerde globale variabelen, modules en hulpfuncties. |
| [Gebeurtenissen](./events) | Gebeurtenisfuncties van Unity en CVR. |
| [Lua Behaviour](./lua-behaviour) | De globale variabele `Script` en het aanroepen van functies in andere scripts. |
| [Context en rechten](./context-and-permissions) | De toegangscontrole op vier assen voor elk lid van een wrapper. |

## API's van het spel

| Pagina | Inhoud |
| --- | --- |
| [PlayerAPI](./player-api) | Spelers, kernparameters, beweging en aansturing van IK. |
| [AvatarAPI](./avatar-api) | Avatars, bones, Animator-parameters en afbeeldingen. |
| [InstancesAPI](./instances-api) | De huidige instantie. |
| [SpawnableAPI](./spawnable-api) | Props. |
| [WorldAPI](./world-api) | De huidige wereld. |
| [DebugAPI](./debug-api) | Runtimegizmo's. |
| [Opslag](./storage) | Permanente lokale opslag. |

## Bindings

| Pagina | Inhoud |
| --- | --- |
| [Bindingsoverzicht](./bindings) | De werking van wrappers, `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` en de hulpfuncties voor componenten. |
| [UnityEngine-bindings](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` en `UnityEngine.UI`. |
| [CCK- en RCC-bindings](./bindings-cck) | `CVR.CCK` en `RCC`. |
