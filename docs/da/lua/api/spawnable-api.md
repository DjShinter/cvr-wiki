---
title: "SpawnableAPI"
description: "Med den globale værdi SpawnableAPI og objektet Spawnable kan du finde props og hente deres id'er, billeder og oplysninger om, hvem der spawnede dem."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

Med `SpawnableAPI` kan du finde de props, der er i instansen. For hvert [Spawnable](#spawnable)-objekt kan du læse objektets id'er, se, hvem der spawnede proppen, få fat i rodobjektet og anmode om et billede. Lua-API'et har ingen funktioner til at spawne eller slette props. Hvis dit script skal reagere, når det sker, kan du bruge [Spawnable-hændelser](./events#spawnable-events).

## Statiske egenskaber

| Navn | Beskrivelse |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Alle props i instansen. |
| `MySpawnables : List<Spawnable>` | Props, som den lokale spiller har spawnet. |
| `OthersSpawnables : List<Spawnable>` | Props, som andre spillere har spawnet. |

## Spawnable

Du får et `Spawnable`-objekt gennem `SpawnableAPI` eller gennem `Player.Spawnables` på et [Player](./player-api#player)-objekt.

### Egenskaber

| Egenskab | Beskrivelse |
| --- | --- |
| `SpawnableID : string` | Proppens asset-id. |
| `SpawnableInstanceID : string` | Id'et for den spawnede instans. Brug det til at skelne mellem flere eksemplarer af samme prop. |
| `IsSpawnedByMe : bool` | Om den lokale spiller spawnede proppen. |
| `Spawner : Player` | Den [spiller](./player-api#player), der spawnede proppen. |
| `RootGameObject : GameObject` | Proppens rodobjekt. |
| `RootTransform : Transform` | Proppens rodtransform. |

Rodobjekterne for andre spilleres props regnes som eksternt indhold. Du har læseadgang til dem. Se reglen under [Kontekst og tilladelser](./context-and-permissions).

### Billede af proppen

| Metode | Beskrivelse |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Anmoder om proppens billede. Angiv `true` for at få en `Texture` i stedet for en `Texture2D`. |
| `callback(texture, spawnableId)` | Kaldes med teksturen og proppens id. Hvis billedet ikke kunne hentes, er teksturen `nil`. |

Det fungerer på samme måde som i eksemplet [Spillerprofil og avatarbillede](../examples/player-profile-picture).
