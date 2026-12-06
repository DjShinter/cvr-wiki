---
title: "SpawnableAPI"
description: "De globale variabele SpawnableAPI geeft toegang tot de props in de instantie. Per Spawnable zijn de ID's, de afbeelding en de speler die de prop heeft gespawnd op te vragen."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` geeft een overzicht van de props in de instantie. Bij elke [Spawnable](#spawnable) kan een script de ID's, de speler die de prop heeft gespawnd en het hoofdobject uitlezen en de afbeelding opvragen. De Lua-API heeft geen functies om props te spawnen of te verwijderen, maar via [Gebeurtenissen voor spawnables](./events#spawnable-events) kunnen scripts wel op beide handelingen reageren.

## Statische eigenschappen [#static-properties]

| Naam | Beschrijving |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Alle props die zich in de instantie bevinden. |
| `MySpawnables : List<Spawnable>` | De props die de lokale speler heeft gespawnd. |
| `OthersSpawnables : List<Spawnable>` | De props die andere spelers hebben gespawnd. |

## Spawnable [#spawnable]

Een script krijgt een `Spawnable` via `SpawnableAPI` of via de eigenschap `Player.Spawnables` van een [Player](./player-api#player).

### Eigenschappen [#properties]

| Eigenschap | Beschrijving |
| --- | --- |
| `SpawnableID : string` | Het asset-ID van de prop. |
| `SpawnableInstanceID : string` | Met dit ID is het gespawnde exemplaar te onderscheiden van andere exemplaren van dezelfde prop. |
| `IsSpawnedByMe : bool` | Geeft aan of de lokale speler de prop heeft gespawnd. |
| `Spawner : Player` | De [Player](./player-api#player) die deze prop heeft gespawnd. |
| `RootGameObject : GameObject` | Het GameObject dat als hoofdobject van de prop dient. |
| `RootTransform : Transform` | De Transform van het hoofdobject. |

De hoofdobjecten van props van andere spelers gelden als externe content, waardoor scripts er alleen leestoegang toe hebben. [Context en rechten](./context-and-permissions) beschrijft de bijbehorende regel.

### Afbeelding van de prop [#spawnable-picture]

| Methode | Beschrijving |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Vraagt de afbeelding van de prop op. Geef `true` mee om een `Texture` te ontvangen in plaats van een `Texture2D`. |
| `callback(texture, spawnableId)` | De callback ontvangt de textuur (of `nil` als de download mislukt) en het ID van de prop. |

Het aanvragen en verwerken van de afbeelding werkt zoals in het [voorbeeld met profiel- en avatarafbeeldingen](../examples/player-profile-picture).
