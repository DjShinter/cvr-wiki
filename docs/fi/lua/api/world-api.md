---
title: "WorldAPI"
description: "Globaali WorldAPI-muuttuja ja World-objekti, joilla saat nykyisen maailman tunnisteen ja kuvan."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` kertoo, missä maailmassa olet. Rajapinnasta saat maailman tunnisteen ja kuvan.

## Staattiset ominaisuudet

| Nimi | Kuvaus |
| --- | --- |
| `CurrentWorld : World` | Nykyisen maailman [World](#world)-objekti. |

## World

### Ominaisuudet

| Ominaisuus | Kuvaus |
| --- | --- |
| `WorldID : string` | Maailman resurssitunniste. |

### Maailman kuva

| Metodi | Kuvaus |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Pyytää maailman kuvan. Anna arvoksi `true`, jos haluat kuvan `Texture`-tyyppisenä `Texture2D`-tyypin sijaan. |
| `callback(texture, worldId)` | Funktio saa tekstuurin (tai arvon `nil`, jos lataus epäonnistui) ja maailman tunnisteen. |

Pyyntö toimii samalla tavalla kuin esimerkissä [Pelaajaprofiili ja avatarin kuva](../examples/player-profile-picture).
