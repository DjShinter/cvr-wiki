---
title: "WorldAPI"
description: "Ang global na WorldAPI at ang World object para sa ID at larawan ng kasalukuyang world."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

Ang `WorldAPI.CurrentWorld` ang world na kinaroroonan mo. ID at larawan lang ng world ang makukuha mo sa API na ito.

## Mga static na property

| Pangalan | Paglalarawan |
| --- | --- |
| `CurrentWorld : World` | Ang kasalukuyang [World](#world). |

## World

### Mga property

| Property | Paglalarawan |
| --- | --- |
| `WorldID : string` | Asset ID ng world. |

### Larawan ng world

| Method | Paglalarawan |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Humihingi ng larawan ng world. Ipasa ang `true` para makatanggap ng `Texture` sa halip na `Texture2D`. |
| `callback(texture, worldId)` | Tinatawag kasama ang texture (o `nil` kung pumalya ang pag-download) at ang ID ng world. |

Pareho ang proseso sa [halimbawa ng larawan sa profile at larawan ng avatar ng manlalaro](../examples/player-profile-picture).
