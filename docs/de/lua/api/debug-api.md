---
title: "DebugAPI"
description: "Die globale Variable DebugAPI stellt RuntimeGizmos bereit, um im Ereignis OnDrawRuntimeGizmos Linien, Pfeile, Formen, Collider, Meshes und Text zu zeichnen."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

Mit `DebugAPI.RuntimeGizmos` lassen sich Abläufe eines Skripts im laufenden Spiel sichtbar machen, etwa durch Linien, Kugeln oder Text. Die Zeichenmethoden dürfen nur innerhalb der Funktion `OnDrawRuntimeGizmos()` aufgerufen werden. Damit die Zeichnungen sichtbar sind, müssen in den experimentellen Spieleinstellungen sowohl die Gizmos als auch die Kategorie für Lua-Gizmos aktiviert sein.

## Voraussetzungen für die Anzeige von Gizmos [#when-gizmos-are-drawn]

Definiert ein Skript die globale Funktion `OnDrawRuntimeGizmos()`, registriert das Behaviour für die Dauer seiner Aktivierung ein Laufzeit-Gizmo. Das Spiel ruft die Funktion bei jedem Zeichnen der Gizmos auf, sofern der Spieler sowohl die experimentellen Gizmos als auch die Kategorie für Lua-Gizmos aktiviert hat. Da Spieler die Gizmos nur mit diesen Einstellungen sehen, darf der Spielablauf von ihrer Anzeige nicht abhängen.

Aufrufe von Zeichenmethoden außerhalb von `OnDrawRuntimeGizmos()` lösen einen Fehler aus.

## DebugAPI [#debugapi]

| Eigenschaft | Beschreibung |
| --- | --- |
| `RuntimeGizmos` | Objekt zum Zeichnen von Gizmos mit den unten beschriebenen Eigenschaften und Methoden. |

## RuntimeGizmos [#runtimegizmos]

### Eigenschaften [#properties]

| Name | Beschreibung |
| --- | --- |
| `Color : Color` | Farbe, die bei einem Zeichenaufruf ohne Farbangabe verwendet wird. |
| `Opacity : float` | Deckkraft, die bei einem Zeichenaufruf ohne eigene Angabe verwendet wird. |

### Methoden [#methods]

Für jede Methode gibt es zwei weitere Überladungen, die am Ende der Argumentliste entweder nur `Color` oder zusätzlich zu `Color` auch `opacity` erwarten.

| Methode | Beschreibung |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Linie |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Pfeil von `from` nach `to` |
| `DrawSphere(Vector3 position, float radius)` | Kugel |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Quader |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Zylinder |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Kegel |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Mesh |
| `DrawCollider(Collider collider)` | Form eines Colliders |
| `DrawColliders(Collider[] colliders)` | Formen mehrerer Collider |
| `DrawText(Vector3 position, string text, float size)` | Beschriftung |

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
