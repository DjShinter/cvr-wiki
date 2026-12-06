---
title: "API-referanse for Lua"
description: "Referanse for Lua-API-et i ChilloutVR, fra globale verdier og hendelser til spill-API-er, lagring, bindinger og tillatelsesmodellen."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Referansen dekker alt et Lua-skript kan kalle i ChilloutVR. Hvis du ikke har brukt API-et før, kan du begynne med [globale verdier](./globals) for å se hva alle skript har tilgang til uten `require`, og deretter lese om [hendelser](./events), som forklarer hvilke funksjoner CVR kaller i skriptet. Hvis et kall kaster et unntak og årsaken er uklar, finner du som regel forklaringen under [Kontekst og tillatelser](./context-and-permissions).

## Grunnbegreper for skript [#script-basics]

| Side | Innhold |
| --- | --- |
| [Globale verdier](./globals) | Globale verdier som er registrert på forhånd, moduler og hjelpefunksjoner. |
| [Hendelser](./events) | Funksjoner som kalles ved hendelser i Unity og CVR. |
| [Skriptkomponent for Lua](./lua-behaviour) | Den globale verdien `Script` og kall mellom skript. |
| [Kontekst og tillatelser](./context-and-permissions) | Tilgangskontroll langs fire akser for hvert innpakket medlem. |

## Spill-API-er [#game-apis]

| Side | Innhold |
| --- | --- |
| [PlayerAPI](./player-api) | Spillere, kjerneparametere, bevegelse og IK-styring. |
| [AvatarAPI](./avatar-api) | Avatarer, bein, Animator-parametere og bilder. |
| [InstancesAPI](./instances-api) | Gjeldende instans. |
| [SpawnableAPI](./spawnable-api) | Propper. |
| [WorldAPI](./world-api) | Gjeldende verden. |
| [DebugAPI](./debug-api) | Gizmoer som tegnes mens spillet kjører. |
| [Storage](./storage) | Lokal, varig lagring. |

## Bindinger [#bindings]

| Side | Innhold |
| --- | --- |
| [Bindingsoversikt](./bindings) | Virkemåten til innpakningene, `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` og hjelpefunksjoner for komponenter. |
| [Bindinger for UnityEngine](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` og `UnityEngine.UI`. |
| [Bindinger for CCK og RCC](./bindings-cck) | `CVR.CCK` og `RCC`. |
