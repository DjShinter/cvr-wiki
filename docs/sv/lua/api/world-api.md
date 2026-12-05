---
title: "WorldAPI"
description: "Den globala variabeln WorldAPI och objektet World ger åtkomst till den aktuella världens ID och bild."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` representerar världen du befinner dig i. API:t ger dig två saker, världens ID och dess bild.

## Statiska egenskaper

| Namn | Beskrivning |
| --- | --- |
| `CurrentWorld : World` | Den aktuella [världen](#world). |

## World

### Egenskaper

| Egenskap | Beskrivning |
| --- | --- |
| `WorldID : string` | Världens resurs-ID. |

### Världsbild

| Metod | Beskrivning |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Begär världens bild. Ange `true` för att få en `Texture` i stället för en `Texture2D`. |
| `callback(texture, worldId)` | Anropas med texturen (eller `nil` om hämtningen misslyckades) och världens ID. |

Det fungerar på samma sätt som i [exemplet med profilbild och avatarbild](../examples/player-profile-picture).
