---
title: "WorldAPI"
description: "Globaali WorldAPI-muuttuja ja World-objekti tarjoavat nykyisen maailman tunnisteen ja kuvan."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` edustaa maailmaa, jossa paikallinen pelaaja on. Rajapinnalla voi ainoastaan lukea maailman tunnisteen tai pyytää sen kuvan.

## Staattiset ominaisuudet [#static-properties]

| Nimi | Kuvaus |
| --- | --- |
| `CurrentWorld : World` | Nykyisen maailman [World](#world)-objekti. |

## World [#world]

### Ominaisuudet [#properties]

| Ominaisuus | Kuvaus |
| --- | --- |
| `WorldID : string` | Maailman resurssitunniste. |

### Maailman kuva [#world-picture]

| Metodi | Kuvaus |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Pyytää maailman kuvan. Anna arvoksi `true`, jos haluat kuvan `Texture`-tyyppisenä `Texture2D`-tyypin sijaan. |
| `callback(texture, worldId)` | Funktio saa tekstuurin (tai arvon `nil`, jos lataus epäonnistui) ja maailman tunnisteen. |

Kuva pyydetään samalla tavalla kuin esimerkissä [Pelaajan profiilikuva ja avatarin kuva](../examples/player-profile-picture).
