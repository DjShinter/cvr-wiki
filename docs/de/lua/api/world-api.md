---
title: "WorldAPI"
description: "Über die globale Variable WorldAPI und das World-Objekt fragst du die ID und das Bild der aktuellen Welt ab."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` steht für die Welt, in der du gerade bist. Über dieses Objekt kannst du ihre ID abfragen und ihr Bild anfordern.

## Statische Eigenschaften

| Name | Beschreibung |
| --- | --- |
| `CurrentWorld : World` | Die aktuelle [Welt](#world). |

## Welt [#world]

### Eigenschaften

| Eigenschaft | Beschreibung |
| --- | --- |
| `WorldID : string` | Asset-ID der Welt. |

### Weltbild

| Methode | Beschreibung |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Fordert das Weltbild an. Übergib `true`, wenn du eine `Texture` statt einer `Texture2D` brauchst. |
| `callback(texture, worldId)` | Erhält die Textur und die ID der Welt. Falls der Download fehlschlägt, erhält die Funktion anstelle der Textur `nil`. |

Der Aufruf funktioniert genauso wie im [Beispiel zu Spielerprofil und Avatarbild](../examples/player-profile-picture).
