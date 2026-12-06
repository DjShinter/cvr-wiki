---
title: "WorldAPI"
description: "Access sa ID at larawan ng kasalukuyang world gamit ang global na WorldAPI at ang World object."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

Tinutukoy ng `WorldAPI.CurrentWorld` ang world na kinaroroonan ng lokal na manlalaro. ID at larawan lamang ng world ang makukuha sa API na ito.

## Mga static na property [#static-properties]

| Pangalan | Paglalarawan |
| --- | --- |
| `CurrentWorld : World` | Kasalukuyang [World](#world). |

## World [#world]

### Mga property [#properties]

| Pangalan | Paglalarawan |
| --- | --- |
| `WorldID : string` | Asset ID ng world. |

### Larawan ng world [#world-picture]

| Pangalan | Paglalarawan |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Humihiling ng larawan ng world. Ipasa ang `true` upang `Texture` ang matanggap sa halip na `Texture2D`. |
| `callback(texture, worldId)` | Tumatanggap ang callback ng texture (o `nil` kung nabigo ang pag-download) at ng ID ng world. |

Ipinapakita ang parehong proseso sa halimbawang [Larawan sa Profile at Larawan ng Avatar](../examples/player-profile-picture).
