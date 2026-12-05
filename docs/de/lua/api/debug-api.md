---
title: "DebugAPI"
description: "Mit RuntimeGizmos aus der globalen Variable DebugAPI zeichnest du im Ereignis OnDrawRuntimeGizmos Linien, Pfeile, Formen, Collider, Meshes und Text."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` zeichnet im laufenden Spiel Linien, Kugeln und Text. So kannst du beim Debugging sehen, was dein Skript gerade macht. Rufe die Zeichenmethoden nur innerhalb einer Funktion namens `OnDrawRuntimeGizmos()` auf. Aktiviere in den experimentellen Spieleinstellungen die Gizmos und die Kategorie für Lua-Gizmos, damit du sie siehst.

## Wann das Spiel Gizmos zeichnet

Wenn dein Skript eine globale Funktion namens `OnDrawRuntimeGizmos()` definiert, registriert das Behaviour ein Laufzeit-Gizmo, solange es aktiviert ist. Das Spiel ruft die Funktion bei jedem Zeichnen der Gizmos auf. Es zeichnet sie nur, wenn der Spieler in seinen Einstellungen sowohl die experimentellen Gizmos als auch die Kategorie für Lua aktiviert hat. Wer die Einstellungen deaktiviert lässt, sieht deine Gizmos nie. Verwende sie deshalb nur für Dinge, von denen der Spielablauf unabhängig ist.

Wenn du eine Zeichenmethode außerhalb von `OnDrawRuntimeGizmos()` aufrufst, löst das einen Fehler aus.

## DebugAPI

| Eigenschaft | Beschreibung |
| --- | --- |
| `RuntimeGizmos` | Stellt die folgenden Eigenschaften und Methoden zum Zeichnen von Gizmos bereit. |

## RuntimeGizmos

### Eigenschaften

| Name | Beschreibung |
| --- | --- |
| `Color : Color` | Standardfarbe für Zeichenaufrufe ohne Farbangabe. |
| `Opacity : float` | Standarddeckkraft für Zeichenaufrufe ohne Angabe der Deckkraft. |

### Methoden

Jede Methode hat zwei weitere Überladungen. Als letzte Argumente kannst du entweder nur `Color` oder sowohl `Color` als auch `opacity` übergeben.

| Methode | Beschreibung |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Zeichnet eine Linie. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Zeichnet einen Pfeil von `from` nach `to`. |
| `DrawSphere(Vector3 position, float radius)` | Zeichnet eine Kugel. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Zeichnet einen Quader. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Zeichnet einen Zylinder. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Zeichnet einen Kegel. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Zeichnet ein Mesh. |
| `DrawCollider(Collider collider)` | Zeichnet die Form eines Colliders. |
| `DrawColliders(Collider[] colliders)` | Zeichnet die Formen mehrerer Collider. |
| `DrawText(Vector3 position, string text, float size)` | Zeichnet eine Textbeschriftung. |

## Beispiel

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
