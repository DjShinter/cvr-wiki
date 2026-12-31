---
title: "DebugAPI"
description: "Die globale Variable DebugAPI mit RuntimeGizmos zum Zeichnen von Linien, Pfeilen, Formen, Collidern, Meshes und Text aus dem Ereignis OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "384fd560a15c"
---

Mit `DebugAPI.RuntimeGizmos` lassen sich Formen wie Linien und Kugeln sowie Text zum Debugging im laufenden Spiel zeichnen. So wird beispielsweise sichtbar, wohin ein Raycast verläuft, wie groß ein Trigger ist oder welches Ziel ein Skript ausgewählt hat. Die Zeichenmethoden dürfen ausschließlich innerhalb einer Funktion `OnDrawRuntimeGizmos()` aufgerufen werden. Zur Anzeige müssen die experimentellen Gizmos in den Spieleinstellungen aktiviert sein.

## Voraussetzungen für die Anzeige von Gizmos [#when-gizmos-are-drawn]

Die globale Funktion `OnDrawRuntimeGizmos()` wird auf oberster Ebene des Skripts definiert. Solange die Komponente aktiviert ist, ruft das Spiel sie bei jedem Zeichnen der Gizmos auf. Wie für alle Ereignisse gilt dabei ein Zeitlimit von einer Sekunde. Das Spiel zeichnet die Gizmos nur für Spieler, die in den Einstellungen die experimentellen Gizmos aktiviert (standardmäßig deaktiviert) und die Kategorie für Lua-Gizmos nicht deaktiviert haben (standardmäßig aktiviert). Da die übrigen Spieler keine Gizmos sehen, darf der Spielablauf nicht von deren Anzeige abhängen.

Der Aufruf einer Zeichenmethode an anderer Stelle, etwa in `Update`, löst den Fehler `Invalid attempt to use RuntimeGizmos outside of the designated gizmos callback context.` aus und beendet das Skript.

## DebugAPI [#debugapi]

| Eigenschaft | Beschreibung |
| --- | --- |
| `RuntimeGizmos` | Das im Folgenden beschriebene Objekt zum Zeichnen von Gizmos. |

## RuntimeGizmos [#runtimegizmos]

### Eigenschaften [#properties]

| Name | Beschreibung |
| --- | --- |
| `Color : Color` | Standardfarbe für Zeichenaufrufe ohne eigene Farbangabe. |
| `Opacity : float` | Standarddeckkraft für Zeichenaufrufe ohne eigene Angabe. |

### Methoden [#methods]

Für jede Methode gibt es zwei weitere Überladungen mit zusätzlichen Argumenten am Ende der Argumentliste, entweder `Color` allein oder `Color` und `opacity`.

| Methode | Beschreibung |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Linie. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Pfeil von `from` nach `to`. |
| `DrawSphere(Vector3 position, float radius)` | Kugel. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Quader. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Zylinder. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Kegel. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Mesh. |
| `DrawCollider(Collider collider)` | Form eines einzelnen Colliders. |
| `DrawColliders(Collider[] colliders)` | Formen mehrerer Collider. |
| `DrawText(Vector3 position, string text, float size)` | Beschriftung. |

## Beispiel [#example]

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
