---
title: "SpawnableAPI"
description: "Den globale værdi SpawnableAPI og objektet Spawnable giver adgang til instansens props, deres id'er og billeder samt oplysninger om, hvem der spawnede dem."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` viser, hvilke props der findes i instansen. Hvert [Spawnable](#spawnable)-objekt giver adgang til proppens id'er og rodobjekt samt til den spiller, der spawnede proppen. Objektet kan også bruges til at anmode om et billede af proppen. Lua-API'et har ingen funktioner til at spawne eller slette props, men scripts kan reagere på begge dele via [prophændelser](./events#spawnable-events).

## Statiske egenskaber [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Alle props i instansen. |
| `MySpawnables : List<Spawnable>` | De props, den lokale spiller har spawnet. |
| `OthersSpawnables : List<Spawnable>` | De props, andre spillere end den lokale har spawnet. |

## Spawnable [#spawnable]

Et `Spawnable`-objekt fås enten fra `SpawnableAPI` eller fra egenskaben `Player.Spawnables` på et [Player](./player-api#player)-objekt.

### Egenskaber [#properties]

| Egenskab | Beskrivelse |
| --- | --- |
| `SpawnableID : string` | Proppens asset-id. |
| `SpawnableInstanceID : string` | Id'et for den spawnede instans, så flere eksemplarer af samme prop kan skelnes fra hinanden. |
| `IsSpawnedByMe : bool` | Angiver, om den lokale spiller spawnede proppen. |
| `Spawner : Player` | Den [spiller](./player-api#player), der spawnede proppen. |
| `RootGameObject : GameObject` | Det GameObject, der udgør proppens rodobjekt. |
| `RootTransform : Transform` | Rodobjektets transform. |

Rodobjekterne for andre spilleres props regnes som eksternt indhold, så scripts har kun læseadgang til dem. Reglen er beskrevet under [Kontekst og tilladelser](./context-and-permissions).

### Billede af proppen [#spawnable-picture]

| Metode | Beskrivelse |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Anmoder om et billede af proppen. Angiv `true` for at modtage en `Texture`. Standardtypen er `Texture2D`. |
| `callback(texture, spawnableId)` | Callbacken modtager teksturen og proppens id. Hvis hentningen mislykkes, er teksturargumentet `nil`. |

Billedet hentes på samme måde som i eksemplet [Spillerprofil og avatarbillede](../examples/player-profile-picture).
