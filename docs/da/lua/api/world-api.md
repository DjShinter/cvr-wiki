---
title: "WorldAPI"
description: "Den globale værdi WorldAPI og objektet World giver adgang til den aktuelle verdens id og billede."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` repræsenterer den verden, den lokale spiller befinder sig i. API'et giver kun adgang til verdenens id og billede.

## Statiske egenskaber [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `CurrentWorld : World` | Objektet for den aktuelle [verden](#world). |

## World [#world]

### Egenskaber [#properties]

| Egenskab | Beskrivelse |
| --- | --- |
| `WorldID : string` | Den aktuelle verdens asset-id. |

### Billede af verdenen [#world-picture]

| Metode | Beskrivelse |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Anmoder om et billede af verdenen. Angiv `true` for at modtage en `Texture`. Standardtypen er `Texture2D`. |
| `callback(texture, worldId)` | Callbacken modtager teksturen og verdenens id. Hvis hentningen mislykkes, er teksturargumentet `nil`. |

Billedet hentes på samme måde som i eksemplet [Spillerprofil og avatarbillede](../examples/player-profile-picture).
