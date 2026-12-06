---
title: "WorldAPI"
description: "Toegang tot het ID en de afbeelding van de huidige wereld via de globale variabele WorldAPI en het World-object."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` geeft de wereld terug waarin de speler zich bevindt. Via deze API zijn alleen het ID en de afbeelding van die wereld op te vragen.

## Statische eigenschappen [#static-properties]

| Naam | Beschrijving |
| --- | --- |
| `CurrentWorld : World` | Het [World](#world)-object van de huidige wereld. |

## World [#world]

### Eigenschappen [#properties]

| Eigenschap | Beschrijving |
| --- | --- |
| `WorldID : string` | Het asset-ID van de wereld. |

### Afbeelding van de wereld [#world-picture]

| Methode | Beschrijving |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Vraagt de afbeelding van de wereld op. Geef `true` mee om een `Texture` te ontvangen in plaats van een `Texture2D`. |
| `callback(texture, worldId)` | De callback ontvangt de textuur (of `nil` als de download mislukt) en het ID van de wereld. |

Het aanvragen en verwerken van de afbeelding werkt zoals in het [voorbeeld met profiel- en avatarafbeeldingen](../examples/player-profile-picture).
