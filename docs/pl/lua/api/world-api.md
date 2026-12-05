---
title: "WorldAPI"
description: "Globalny obiekt WorldAPI i obiekt World. Identyfikator i obraz bieżącego świata."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` wskazuje świat, w którym jesteś. To API udostępnia tylko identyfikator i obraz świata.

## Właściwości statyczne

| Nazwa | Opis |
| --- | --- |
| `CurrentWorld : World` | Obiekt [World](#world) bieżącego świata. |

## World

### Właściwości

| Właściwość | Opis |
| --- | --- |
| `WorldID : string` | Identyfikator zasobu świata. |

### Obraz świata

| Metoda | Opis |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Żąda pobrania obrazu świata. Przekaż `true`, jeśli chcesz otrzymać `Texture` zamiast `Texture2D`. |
| `callback(texture, worldId)` | Funkcja otrzymuje teksturę (lub `nil`, jeśli pobieranie się nie powiodło) oraz identyfikator świata. |

Działa to tak samo jak w [przykładzie ze zdjęciem profilowym gracza i obrazem awatara](../examples/player-profile-picture).
