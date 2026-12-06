---
title: "WorldAPI"
description: "Über die globale Variable WorldAPI und das zugehörige World-Objekt lassen sich die ID und das Bild der aktuellen Welt abrufen."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` liefert das Objekt der Welt, in der sich der lokale Spieler gerade befindet. Über diese API lassen sich ausschließlich die ID der Welt und das Weltbild abrufen.

## Statische Eigenschaften [#static-properties]

| Name | Beschreibung |
| --- | --- |
| `CurrentWorld : World` | Die [Welt](#world), in der sich der lokale Spieler befindet. |

## Welt [#world]

### Eigenschaften [#properties]

| Eigenschaft | Beschreibung |
| --- | --- |
| `WorldID : string` | Asset-ID der Welt. |

### Weltbild [#world-picture]

| Methode | Beschreibung |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Fordert das Weltbild an. Mit `true` als zweitem Argument erhält der Callback eine `Texture` statt einer `Texture2D`. |
| `callback(texture, worldId)` | Dem Callback werden die Textur (bei fehlgeschlagenem Download `nil`) und die ID der Welt übergeben. |

Der Ablauf entspricht dem [Beispiel zu Spielerprofil und Avatarbild](../examples/player-profile-picture).
