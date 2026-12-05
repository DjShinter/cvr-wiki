---
title: "Lua API-reference"
description: "Oversigt over ChilloutVRs Lua API med globale værdier, hændelser, spillets API'er, lager, bindinger og tilladelser."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Her kan du slå alt op, hvad et Lua-script i ChilloutVR kan kalde. Hvis du er ny, så læs først [Globale værdier](./globals) for at se, hvad alle scripts får adgang til uden `require`. Læs derefter [Hændelser](./events) for at se, hvilke funktioner spillet kalder i dit script. Hvis et kald udløser en undtagelse, kan du som regel finde årsagen under [Kontekst og tilladelser](./context-and-permissions).

## Grundlæggende om scripts

| Side | Indhold |
| --- | --- |
| [Globale værdier](./globals) | Globale værdier, der er registreret på forhånd, moduler og hjælpefunktioner. |
| [Hændelser](./events) | Hændelsesfunktioner i Unity og ChilloutVR. |
| [Lua-komponenten](./lua-behaviour) | Den globale værdi `Script` og kald til andre scripts. |
| [Kontekst og tilladelser](./context-and-permissions) | Adgangskontrol langs fire akser for hvert medlem i en wrapper. |

## Spillets API'er

| Side | Indhold |
| --- | --- |
| [PlayerAPI](./player-api) | Spillere, kerneparametre, bevægelse og styring af IK. |
| [AvatarAPI](./avatar-api) | Avatarer, knogler, Animator-parametre og billeder. |
| [InstancesAPI](./instances-api) | Den aktuelle instans. |
| [SpawnableAPI](./spawnable-api) | Props. |
| [WorldAPI](./world-api) | Den aktuelle verden. |
| [DebugAPI](./debug-api) | Gizmoer under kørsel. |
| [Lager](./storage) | Lokal lagring. |

## Bindinger

| Side | Indhold |
| --- | --- |
| [Bindingskatalog](./bindings) | Sådan virker wrappere, samt en oversigt over `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` og hjælpefunktionerne til komponentopslag. |
| [UnityEngine-bindinger](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` og `UnityEngine.UI`. |
| [Bindinger til CCK og RCC](./bindings-cck) | `CVR.CCK` og `RCC`. |
