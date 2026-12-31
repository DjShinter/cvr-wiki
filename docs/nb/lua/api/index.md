---
title: "API-referanse for Lua"
description: "Oversikt over Lua-API-et i ChilloutVR, med globale verdier, hendelser, spill-API-er, lagring, bindinger og tillatelsesmodellen."
tags: [lua, api]
sourceHash: "528b7858f4f3"
---

Denne referansen dekker alt et Lua-skript i ChilloutVR kan kalle. Hvis du er ny med API-et, kan du begynne med [Globale verdier](./globals) for å se hva alle skript har tilgang til uten `require`, og deretter [Hendelser](./events) for å se hvilke funksjoner spillet kaller i skriptet. Hvis et kall gir en feil og skriptet stopper, finner du som regel forklaringen under [Kontekst og tillatelser](./context-and-permissions).

## Grunnbegreper for skript [#script-basics]

| Side | Innhold |
| --- | --- |
| [Globale verdier](./globals) | Globale verdier alle skript har ved oppstart, Bound Objects, moduler og standardbiblioteket. |
| [Hendelser](./events) | Hendelsesfunksjoner for Unity og spillet, oppstartsrekkefølge, tidsgrenser og feil. |
| [Skriptkomponent for Lua](./lua-behaviour) | Den globale verdien `Script` og kall til andre skript. |
| [Kontekst og tillatelser](./context-and-permissions) | Hvilke spillere som kjører skriptet, hva det kan endre, kall som bare eieren kan gjøre, og tilgangsfeil. |

## Spill-API-er [#game-apis]

| Side | Innhold |
| --- | --- |
| [PlayerAPI](./player-api) | Spillere, kjerneparametere, bevegelse og IK-styring. |
| [AvatarAPI](./avatar-api) | Avatarer, bein, Animator-parametere og bilder. |
| [InstancesAPI](./instances-api) | Gjeldende instans. |
| [SpawnableAPI](./spawnable-api) | Propper. |
| [WorldAPI](./world-api) | Gjeldende verden. |
| [DebugAPI](./debug-api) | Gizmoer under kjøring. |
| [Storage](./storage) | Lokal og varig lagring. |

## Bindinger [#bindings]

| Side | Innhold |
| --- | --- |
| [Bindingsoversikt](./bindings) | Hvordan Unity-typer fungerer i Lua, spill-API-objekter, oppslag av komponenter og modulene `System`, `CVR` og `TextMeshPro`. |
| [Bindinger for UnityEngine](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` og `UnityEngine.UI`. |
| [Bindinger for CCK og RCC](./bindings-cck) | `CVR.CCK` og `RCC`. |
