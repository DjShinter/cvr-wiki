---
title: "SpawnableAPI"
description: "Den globale verdien SpawnableAPI og Spawnable-objektet gir deg rekvisittlister, rekvisitt-ID-er, spilleren som satte ut rekvisitten og rekvisittbilder."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

Med `SpawnableAPI` får du en liste over rekvisittene i instansen. Fra hvert [Spawnable-objekt](#spawnable) kan du hente ID-ene, spilleren som satte ut rekvisitten og rotobjektet, og be om et bilde. Lua-API-et har ingen funksjoner for å sette ut eller slette rekvisitter, men med [rekvisitthendelsene](./events#spawnable-events) kan du reagere når det skjer.

## Statiske egenskaper [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Alle rekvisitter i instansen. |
| `MySpawnables : List<Spawnable>` | Rekvisitter den lokale spilleren har satt ut. |
| `OthersSpawnables : List<Spawnable>` | Rekvisitter andre spillere har satt ut. |

## Spawnable

Du får et `Spawnable`-objekt fra `SpawnableAPI` eller fra `Player.Spawnables` på et [Player-objekt](./player-api#player).

### Egenskaper

| Egenskap | Beskrivelse |
| --- | --- |
| `SpawnableID : string` | Rekvisittens ressurs-ID. |
| `SpawnableInstanceID : string` | ID-en til instansen som ble satt ut. Med den kan du skille flere eksemplarer av samme rekvisitt fra hverandre. |
| `IsSpawnedByMe : bool` | Om den lokale spilleren satte ut rekvisitten. |
| `Spawner : Player` | [Spilleren](./player-api#player) som satte ut rekvisitten. |
| `RootGameObject : GameObject` | Rekvisittens GameObject på rotnivå. |
| `RootTransform : Transform` | Rekvisittens Transform-komponent på rotnivå. |

Rotobjektene til andre spilleres rekvisitter regnes som eksternt innhold, så du har bare lesetilgang. Se [Kontekst og tillatelser](./context-and-permissions) for hvordan regelen fungerer.

### Rekvisittbilde

| Metode | Beskrivelse |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Ber om rekvisittbildet. Send inn `true` for å få en `Texture` i stedet for en `Texture2D`. |
| `callback(texture, spawnableId)` | Kalles med teksturen (eller `nil` hvis nedlastingen mislyktes) og rekvisittens ID. |

Fremgangsmåten er den samme som i [eksemplet med spillerprofil og avatarbilde](../examples/player-profile-picture).
