---
title: "WorldAPI"
description: "Med den globale værdi WorldAPI og objektet World får du adgang til den aktuelle verdens id og billede."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` giver dig den verden, du befinder dig i. Det eneste, du kan hente fra API'et, er verdens id og billede.

## Statiske egenskaber

| Navn | Beskrivelse |
| --- | --- |
| `CurrentWorld : World` | Den aktuelle [verden](#world). |

## World

### Egenskaber

| Egenskab | Beskrivelse |
| --- | --- |
| `WorldID : string` | Verdens asset-id. |

### Billede af verdenen

| Metode | Beskrivelse |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Anmoder om verdens billede. Angiv `true` for at få en `Texture` i stedet for en `Texture2D`. |
| `callback(texture, worldId)` | Kaldes med teksturen og verdens id. Hvis billedet ikke kunne hentes, er teksturen `nil`. |

Det fungerer på samme måde som i eksemplet [Spillerprofil og avatarbillede](../examples/player-profile-picture).
