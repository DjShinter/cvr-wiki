---
title: "SpawnableAPI"
description: "Proppene i instansen, med ID-er, spilleren som satte ut hver prop, og bilder via SpawnableAPI og Spawnable-objektet."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` gir en oversikt over proppene i instansen. Hvert [Spawnable-objekt](#spawnable) gir tilgang til proppens ID-er, rotobjektet og spilleren som satte ut proppen, og har en metode for å be om et bilde. Lua-API-et har ingen funksjoner for å sette ut eller slette propper, men skript kan reagere på begge deler med [hendelser for propper](./events#spawnable-events).

## Statiske egenskaper [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Alle proppene i instansen. |
| `MySpawnables : List<Spawnable>` | Proppene den lokale spilleren har satt ut. |
| `OthersSpawnables : List<Spawnable>` | Proppene spillere på andre klienter har satt ut. |

## Spawnable [#spawnable]

Et `Spawnable`-objekt kan hentes fra `SpawnableAPI` eller fra `Player.Spawnables` på et [Player-objekt](./player-api#player).

### Egenskaper [#properties]

| Egenskap | Beskrivelse |
| --- | --- |
| `SpawnableID : string` | Proppens ressurs-ID. |
| `SpawnableInstanceID : string` | ID-en som skiller denne instansen fra andre eksemplarer av samme prop. |
| `IsSpawnedByMe : bool` | Om den lokale spilleren satte ut proppen. |
| `Spawner : Player` | [Spilleren](./player-api#player) som satte ut proppen. |
| `RootGameObject : GameObject` | Proppens rotobjekt. |
| `RootTransform : Transform` | Transform-komponenten på proppens rotobjekt. |

Spillet regner rotobjektene til andre spilleres propper som eksternt innhold og gir dermed bare lesetilgang til dem. Regelen er beskrevet under [Kontekst og tillatelser](./context-and-permissions).

### Bilde av proppen [#spawnable-picture]

| Metode | Beskrivelse |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Ber om et bilde av proppen. Med `true` som andre argument får callbacken en `Texture` i stedet for en `Texture2D`. |
| `callback(texture, spawnableId)` | Mottar teksturen (eller `nil` hvis nedlastingen mislyktes) og proppens ID. |

[Eksemplet med profil- og avatarbilder](../examples/player-profile-picture) viser den samme fremgangsmåten.
