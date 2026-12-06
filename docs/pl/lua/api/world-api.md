---
title: "WorldAPI"
description: "Identyfikator i obraz bieżącego świata dostępne przez globalny obiekt WorldAPI i typ World."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` reprezentuje świat, w którym przebywa lokalny gracz, i udostępnia wyłącznie jego identyfikator oraz obraz.

## Właściwości statyczne [#static-properties]

| Nazwa | Opis |
| --- | --- |
| `CurrentWorld : World` | Bieżący świat reprezentowany przez obiekt [World](#world). |

## World [#world]

### Właściwości [#properties]

| Właściwość | Opis |
| --- | --- |
| `WorldID : string` | Identyfikator zasobu bieżącego świata. |

### Obraz świata [#world-picture]

| Metoda | Opis |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Zleca pobranie obrazu świata. Przekaż `true`, aby otrzymać obiekt typu `Texture` zamiast `Texture2D`. |
| `callback(texture, worldId)` | Funkcja obsługi otrzymuje teksturę (lub `nil`, jeśli pobieranie się nie powiedzie) oraz identyfikator świata. |

Pobieranie przebiega tak samo jak w [przykładzie ze zdjęciem profilowym gracza i obrazem avatara](../examples/player-profile-picture).
