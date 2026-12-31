---
title: "SpawnableAPI"
description: "De globale variabele SpawnableAPI en het Spawnable-object: proplijsten, identificatie van props, de speler die een prop heeft gespawnd en propafbeeldingen."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "a4798356247b"
---

`SpawnableAPI` geeft een overzicht van de props in de instantie. Via elke [Spawnable](#spawnable) zijn de ID's, de speler die de prop heeft gespawnd, het hoofdobject en de afbeelding op te vragen. Met deze API is het niet mogelijk props te spawnen, maar via de [propgebeurtenissen](./events#spawnable-events) kan een script reageren op het spawnen en verwijderen van props.

Een propscript kan de eigen prop verwijderen. Laad de CCK-module met `require("CVR.CCK")`, zoek de component `CVRSpawnable` van de prop met `gameObject.GetComponentInParent("ABI.CCK.Components.CVRSpawnable")` en roep daarop `Delete()` aan. Op de client van de speler die de prop heeft gespawnd, verdwijnt de prop daardoor voor iedereen. Op elke andere client wordt de prop alleen voor die speler verborgen.

## Statische eigenschappen [#static-properties]

| Naam | Beschrijving |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Alle props in de instantie. |
| `MySpawnables : List<Spawnable>` | Props die de lokale speler heeft gespawnd. |
| `OthersSpawnables : List<Spawnable>` | Props die andere spelers hebben gespawnd. |

## Spawnable [#spawnable]

Een `Spawnable` is beschikbaar via `SpawnableAPI` of via `Player.Spawnables` op een [Player](./player-api#player).

### Eigenschappen [#properties]

| Eigenschap | Beschrijving |
| --- | --- |
| `SpawnableID : string` | De asset-ID van de prop. |
| `SpawnableInstanceID : string` | ID van dit gespawnde exemplaar, waarmee verschillende exemplaren van dezelfde prop te onderscheiden zijn. |
| `IsSpawnedByMe : bool` | Geeft aan of de lokale speler de prop heeft gespawnd. |
| `Spawner : Player` | De [Player](./player-api#player) die de prop heeft gespawnd. |
| `RootGameObject : GameObject` | Het hoofdobject van de prop. |
| `RootTransform : Transform` | De Transform van het hoofdobject van de prop. |

De hoofdobjecten van props van andere spelers gelden als externe content. Een script kan ze dus wel uitlezen, maar niet wijzigen. [Context en rechten](./context-and-permissions) licht deze regel toe.

### Propafbeelding [#spawnable-picture]

| Methode | Beschrijving |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Vraagt de propafbeelding op. Geef `true` mee om een `Texture` in plaats van een `Texture2D` te ontvangen. |
| `callback(texture, spawnableId)` | Wordt aangeroepen met de textuur (of `nil` als het downloaden is mislukt) en de ID van de prop. |

Dit werkt op dezelfde manier als in het [voorbeeld voor profiel- en avatarafbeeldingen](../examples/player-profile-picture).
