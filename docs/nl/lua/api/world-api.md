---
title: "WorldAPI"
description: "Met de globale variabele WorldAPI en het World-object vraag je de ID en de afbeelding van de huidige wereld op."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` geeft je de wereld waarin je bent. Via deze API kun je alleen de ID en de afbeelding van de wereld opvragen.

## Statische eigenschappen

| Naam | Beschrijving |
| --- | --- |
| `CurrentWorld : World` | Het huidige [World](#world)-object. |

## World

### Eigenschappen

| Eigenschap | Beschrijving |
| --- | --- |
| `WorldID : string` | De asset-ID van de wereld. |

### Afbeelding van de wereld

| Methode | Beschrijving |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Vraagt de afbeelding van de wereld op. Geef `true` mee om een `Texture` te krijgen in plaats van een `Texture2D`. |
| `callback(texture, worldId)` | Wordt aangeroepen met de textuur (of `nil` als de download is mislukt) en de ID van de wereld. |

Dit werkt hetzelfde als in het [voorbeeld met profiel- en avatarafbeeldingen](../examples/player-profile-picture).
