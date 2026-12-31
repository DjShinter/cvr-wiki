---
title: "SpawnableAPI"
description: "Den globale værdi SpawnableAPI og objektet Spawnable giver adgang til lister over props, deres id'er, spilleren, der spawnede dem, og billeder af dem."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "a4798356247b"
---

`SpawnableAPI` giver en liste over instansens props. Hvert [Spawnable](#spawnable)-objekt giver adgang til proppens id'er, spilleren, der spawnede den, og rodobjektet. Det kan også anmode om et billede af proppen. API'et kan ikke spawne props, men scriptet kan reagere på spawninger og sletninger via [prophændelser](./events#spawnable-events).

Et propscript kan fjerne sin egen prop. Indlæs CCK-modulet med `require("CVR.CCK")`, find proppens `CVRSpawnable`-komponent med `gameObject.GetComponentInParent("ABI.CCK.Components.CVRSpawnable")`, og kald `Delete()` på komponenten. På klienten hos den spiller, der spawnede proppen, sletter kaldet proppen for alle. På andre klienter skjuler det kun proppen for den pågældende spiller.

## Statiske egenskaber [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Alle props i instansen. |
| `MySpawnables : List<Spawnable>` | Props spawnet af den lokale spiller. |
| `OthersSpawnables : List<Spawnable>` | Props spawnet af andre spillere. |

## Spawnable [#spawnable]

Et `Spawnable`-objekt kommer enten fra `SpawnableAPI` eller fra `Player.Spawnables` på et [Player](./player-api#player)-objekt.

### Egenskaber [#properties]

| Egenskab | Beskrivelse |
| --- | --- |
| `SpawnableID : string` | Proppens asset-id. |
| `SpawnableInstanceID : string` | Id'et for den spawnede instans, som gør det muligt at skelne mellem flere eksemplarer af samme prop. |
| `IsSpawnedByMe : bool` | Om den lokale spiller har spawnet proppen. |
| `Spawner : Player` | Den [spiller](./player-api#player), der spawnede proppen. |
| `RootGameObject : GameObject` | Proppens GameObject på rodniveau. |
| `RootTransform : Transform` | Proppens rodtransform. |

Andre spilleres props har rodobjekter, der regnes som eksternt indhold, så scriptet har kun læseadgang til dem. Se reglen under [Kontekst og tilladelser](./context-and-permissions).

### Billede af proppen [#spawnable-picture]

| Metode | Beskrivelse |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Anmoder om et billede af proppen. Angiv `true` for at modtage en `Texture` frem for en `Texture2D`. |
| `callback(texture, spawnableId)` | Kaldes med teksturen (eller `nil`, hvis hentningen mislykkedes) og proppens id. |

Det fungerer som i eksemplet [Spillerprofil og avatarbillede](../examples/player-profile-picture).
