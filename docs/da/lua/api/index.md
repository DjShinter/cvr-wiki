---
title: "Lua-API-reference"
description: "Oversigt over globale værdier og funktioner, hændelser, spillets API'er, lager, bindinger og tilladelsesmodellen i ChilloutVRs Lua-API."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Referencen dækker alt, hvad et Lua-script i ChilloutVR kan kalde. Hvis Lua-API'et er nyt for dig, så begynd med [Globale værdier og funktioner](./globals), hvor du kan se, hvad et script har adgang til uden `require`. Fortsæt med [Hændelser](./events) for at se, hvilke funktioner spillet selv kalder i scriptet. Hvis et kald udløser en undtagelse, står forklaringen som regel under [Kontekst og tilladelser](./context-and-permissions).

## Grundbegreber for scripts [#script-basics]

| Side | Indhold |
| --- | --- |
| [Globale værdier og funktioner](./globals) | Forhåndsregistrerede globale værdier samt moduler og hjælpefunktioner. |
| [Hændelser](./events) | Funktioner, der håndterer hændelser fra Unity og ChilloutVR. |
| [Lua-komponenten](./lua-behaviour) | Den globale værdi `Script` og kald til funktioner i andre scripts. |
| [Kontekst og tilladelser](./context-and-permissions) | Adgangskontrol langs fire akser for hvert medlem i en wrapper. |

## Spillets API'er [#game-apis]

| Side | Indhold |
| --- | --- |
| [PlayerAPI](./player-api) | Spilleroplysninger, kerneparametre, bevægelse og IK-styring. |
| [AvatarAPI](./avatar-api) | Adgang til avatarer og deres knogler, Animator-parametre og billeder. |
| [InstancesAPI](./instances-api) | Oplysninger om den aktuelle instans. |
| [SpawnableAPI](./spawnable-api) | Adgang til props. |
| [WorldAPI](./world-api) | Oplysninger om den aktuelle verden. |
| [DebugAPI](./debug-api) | Visning af gizmoer under kørsel. |
| [Lager](./storage) | Vedvarende lokal lagring. |

## Bindinger [#bindings]

| Side | Indhold |
| --- | --- |
| [Bindingskatalog](./bindings) | Gennemgang af wrappere, oversigt over `_CVRSpecial`, `System`, `CVR` og `TextMeshPro` samt hjælpefunktioner til komponentopslag. |
| [UnityEngine-bindinger](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` og `UnityEngine.UI`. |
| [Bindinger til CCK og RCC](./bindings-cck) | `CVR.CCK` og `RCC`. |
