---
title: "WorldAPI"
description: "Den globala variabeln WorldAPI ger tillgång till den aktuella världens ID och bild via ett objekt av typen World."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` representerar den värld där den lokala spelaren befinner sig. Via API:t går det att läsa världens ID och begära dess bild.

## Statiska egenskaper [#static-properties]

| Namn | Beskrivning |
| --- | --- |
| `CurrentWorld : World` | Den aktuella [världen](#world). |

## World [#world]

### Egenskaper [#properties]

| Egenskap | Beskrivning |
| --- | --- |
| `WorldID : string` | Världens resurs-ID. |

### Världsbild [#world-picture]

| Metod | Beskrivning |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Begär världens bild. Om det andra argumentet är `true` får återanropet en `Texture` i stället för en `Texture2D`. |
| `callback(texture, worldId)` | Tar emot texturen och världens ID. Om hämtningen misslyckas skickas `nil` i stället för texturen. |

Bildhämtningen fungerar på samma sätt som i [exemplet med profilbild och avatarbild](../examples/player-profile-picture).
