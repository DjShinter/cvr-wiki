---
title: "Lua-API-reference"
description: "Oversigt over ChilloutVRs Lua-API med globale værdier og funktioner, hændelser, spillets API'er, lager, bindinger og tilladelsesmodellen."
tags: [lua, api]
sourceHash: "528b7858f4f3"
---

Referencen dækker alt, hvad et Lua-script i ChilloutVR kan kalde. Hvis du er ny i Lua-API'et, så begynd med [Globale værdier og funktioner](./globals), som beskriver, hvad alle scripts har adgang til uden `require`. Fortsæt med [Hændelser](./events), som beskriver de funktioner, spillet kalder i scriptet. Hvis et kald udløser en fejl, så scriptet stopper, finder du som regel forklaringen under [Kontekst og tilladelser](./context-and-permissions).

## Grundbegreber for scripts [#script-basics]

| Side | Indhold |
| --- | --- |
| [Globale værdier og funktioner](./globals) | Globale værdier og funktioner, som alle scripts starter med, Bound Objects, modulerne og standardbiblioteket. |
| [Hændelser](./events) | Hændelsesfunktioner fra Unity og spillet, startrækkefølge, tidsgrænser og fejl. |
| [Lua-komponenten](./lua-behaviour) | Den globale værdi `Script` og kald til funktioner i andre scripts. |
| [Kontekst og tilladelser](./context-and-permissions) | Hos hvilke spillere scriptet kører, hvad det må ændre, kald forbeholdt ejeren og adgangsfejl. |

## Spillets API'er [#game-apis]

| Side | Indhold |
| --- | --- |
| [PlayerAPI](./player-api) | Spillere, kerneparametre, bevægelse og IK-styring. |
| [AvatarAPI](./avatar-api) | Avatarer, knogler, Animator-parametre og billeder. |
| [InstancesAPI](./instances-api) | Den aktuelle instans. |
| [SpawnableAPI](./spawnable-api) | Props. |
| [WorldAPI](./world-api) | Den aktuelle verden. |
| [DebugAPI](./debug-api) | Gizmoer under kørsel. |
| [Lager](./storage) | Lokal vedvarende lagring. |

## Bindinger [#bindings]

| Side | Indhold |
| --- | --- |
| [Bindingskatalog](./bindings) | Unity-typernes adfærd i Lua, spillets API-objekter, komponentopslag og modulerne `System`, `CVR` og `TextMeshPro`. |
| [UnityEngine-bindinger](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` og `UnityEngine.UI`. |
| [Bindinger til CCK og RCC](./bindings-cck) | `CVR.CCK` og `RCC`. |
