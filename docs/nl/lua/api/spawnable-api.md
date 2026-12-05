---
title: "SpawnableAPI"
description: "Met de globale variabele SpawnableAPI en het Spawnable-object kun je props in de instantie opzoeken en hun ID's en afbeeldingen opvragen en zien wie ze heeft gespawnd."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

Met `SpawnableAPI` vraag je de props in de instantie op. Via elk [Spawnable](#spawnable)-object krijg je de ID's, de speler die de prop heeft gespawnd en het hoofdobject. Je kunt ook de afbeelding van de prop opvragen. De Lua-API biedt geen functies om props te spawnen of te verwijderen. Via [Gebeurtenissen voor spawnables](./events#spawnable-events) kun je wel reageren als dat gebeurt.

## Statische eigenschappen

| Naam | Beschrijving |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Alle props in de instantie. |
| `MySpawnables : List<Spawnable>` | Props die de lokale speler heeft gespawnd. |
| `OthersSpawnables : List<Spawnable>` | Props die andere spelers hebben gespawnd. |

## Spawnable

Je krijgt een `Spawnable` via `SpawnableAPI` of via `Player.Spawnables` op een [Player](./player-api#player).

### Eigenschappen

| Eigenschap | Beschrijving |
| --- | --- |
| `SpawnableID : string` | De asset-ID van de prop. |
| `SpawnableInstanceID : string` | ID van deze gespawnde instantie. Hiermee houd je meerdere exemplaren van dezelfde prop uit elkaar. |
| `IsSpawnedByMe : bool` | Of de lokale speler de prop heeft gespawnd. |
| `Spawner : Player` | De [Player](./player-api#player) die de prop heeft gespawnd. |
| `RootGameObject : GameObject` | Het hoofdobject van de prop. |
| `RootTransform : Transform` | De transform van het hoofdobject van de prop. |

De hoofdobjecten van props van andere spelers gelden als externe content. Je hebt er alleen leestoegang toe. Zie [Context en rechten](./context-and-permissions) voor de precieze regel.

### Afbeelding van de prop

| Methode | Beschrijving |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Vraagt de afbeelding van de prop op. Geef `true` mee om een `Texture` te krijgen in plaats van een `Texture2D`. |
| `callback(texture, spawnableId)` | Wordt aangeroepen met de textuur (of `nil` als de download is mislukt) en de ID van de prop. |

Dit werkt hetzelfde als in het [voorbeeld met profiel- en avatarafbeeldingen](../examples/player-profile-picture).
