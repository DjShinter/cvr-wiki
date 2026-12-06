---
title: "WorldAPI"
description: "ID og bilde for den gjeldende verdenen, tilgjengelig gjennom den globale verdien WorldAPI og World-objektet."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` viser til verdenen spilleren befinner seg i. API-et gir bare tilgang til verdenens ID og bilde.

## Statiske egenskaper [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `CurrentWorld : World` | [World-objektet](#world) for den gjeldende verdenen. |

## World [#world]

### Egenskaper [#properties]

| Egenskap | Beskrivelse |
| --- | --- |
| `WorldID : string` | Verdenens ressurs-ID. |

### Bilde av verdenen [#world-picture]

| Metode | Beskrivelse |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Ber om et bilde av verdenen. Med `true` som andre argument får callbacken en `Texture` i stedet for en `Texture2D`. |
| `callback(texture, worldId)` | Mottar teksturen (eller `nil` hvis nedlastingen mislyktes) og verdenens ID. |

[Eksemplet med profil- og avatarbilder](../examples/player-profile-picture) viser den samme fremgangsmåten.
