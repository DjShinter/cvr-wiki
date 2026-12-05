---
title: "WorldAPI"
description: "Den globale verdien WorldAPI og World-objektet gir deg ID-en og bildet til verdenen du er i."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` gir deg verdenen du er i. Du kan bruke API-et til å hente ID-en og bildet til verdenen.

## Statiske egenskaper [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `CurrentWorld : World` | [World-objektet](#world) for verdenen du er i. |

## World

### Egenskaper

| Egenskap | Beskrivelse |
| --- | --- |
| `WorldID : string` | Verdenens ressurs-ID. |

### Verdensbilde

| Metode | Beskrivelse |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Ber om bildet til verdenen. Send inn `true` for å få en `Texture` i stedet for en `Texture2D`. |
| `callback(texture, worldId)` | Kalles med teksturen (eller `nil` hvis nedlastingen mislyktes) og verdenens ID. |

Fremgangsmåten er den samme som i [eksemplet med spillerprofil og avatarbilde](../examples/player-profile-picture).
