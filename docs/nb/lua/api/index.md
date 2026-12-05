---
title: "API-referanse for Lua"
description: "Oversikt over Lua-API-et i ChilloutVR, med globale verdier, hendelser, spill-API-er, lagring, bindinger og tilgangsregler."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Her finner du en referanse for alt du kan kalle fra et Lua-skript i ChilloutVR. Hvis du er ny, kan du starte med [globale verdier](./globals) for å se hva alle skript får uten `require`, og så lese om [hendelser](./events) for å se hvilke funksjoner CVR kaller i skriptet ditt. Hvis et kall gir et unntak og du er usikker på årsaken, finner du som regel svaret under [Kontekst og tillatelser](./context-and-permissions).

## Grunnleggende om skript

| Side | Innhold |
| --- | --- |
| [Globale verdier](./globals) | Forhåndsregistrerte globale verdier, moduler og hjelpefunksjoner. |
| [Hendelser](./events) | Hendelsesfunksjoner i Unity og CVR. |
| [Lua Behaviour](./lua-behaviour) | Den globale verdien `Script` og kall til andre skript. |
| [Kontekst og tillatelser](./context-and-permissions) | Tilgangskontrollen som sjekker fire akser for hvert innpakket medlem. |

## Spill-API-er

| Side | Innhold |
| --- | --- |
| [PlayerAPI](./player-api) | Spillere, kjerneparametere, bevegelse og IK-styring. |
| [AvatarAPI](./avatar-api) | Avatarer, bein, Animator-parametere og bilder. |
| [InstancesAPI](./instances-api) | Gjeldende instans. |
| [SpawnableAPI](./spawnable-api) | Rekvisitter. |
| [WorldAPI](./world-api) | Gjeldende verden. |
| [DebugAPI](./debug-api) | Gizmoer som tegnes mens spillet kjører. |
| [Storage](./storage) | Lokal, vedvarende lagring. |

## Bindinger

| Side | Innhold |
| --- | --- |
| [Bindingsoversikt](./bindings) | Hvordan innpakningene fungerer, `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` og hjelpefunksjoner for komponentoppslag. |
| [Bindinger for UnityEngine](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` og `UnityEngine.UI`. |
| [Bindinger for CCK og RCC](./bindings-cck) | `CVR.CCK` og `RCC`. |
