---
title: "DebugAPI"
description: "Den globala variabeln DebugAPI ger tillgång till RuntimeGizmos, som ritar linjer, pilar, former, colliders, meshar och text vid händelsen OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` ritar till exempel linjer, sfärer och text medan spelet körs, så att det går att se vad ett skript gör. Ritmetoderna får bara anropas inifrån `OnDrawRuntimeGizmos()`, och för att gizmos ska visas behöver både experimentella gizmos och Lua-kategorin vara aktiverade i spelinställningarna.

## Villkor för visning av gizmos [#when-gizmos-are-drawn]

Om skriptet definierar den globala funktionen `OnDrawRuntimeGizmos()` registrerar skriptkomponenten en gizmo vid körtid så länge komponenten är aktiverad. Spelet anropar funktionen varje gång det ritar gizmos, vilket bara sker om spelaren har aktiverat experimentella gizmos och Lua-kategorin. Den som har lämnat inställningarna avstängda ser aldrig skriptets gizmos, så spelmekaniken behöver fungera även utan dem.

Om en ritmetod anropas utanför `OnDrawRuntimeGizmos()` uppstår ett fel.

## DebugAPI [#debugapi]

| Egenskap | Beskrivning |
| --- | --- |
| `RuntimeGizmos` | Objektet som ritar gizmos. Dess egenskaper och metoder beskrivs nedan. |

## RuntimeGizmos [#runtimegizmos]

### Egenskaper [#properties]

| Namn | Beskrivning |
| --- | --- |
| `Color : Color` | Färgen som används om ritanropet inte anger någon färg. |
| `Opacity : float` | Opaciteten som används om ritanropet inte anger någon opacitet. |

### Metoder [#methods]

Varje metod har också två överlagringar, en med `Color` som sista argument och en med `Color` och `opacity` som de två sista argumenten.

| Metod | Beskrivning |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | En linje. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | En pil från `from` till `to`. |
| `DrawSphere(Vector3 position, float radius)` | En sfär. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Ett rätblock. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | En cylinder. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | En kon. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | En mesh. |
| `DrawCollider(Collider collider)` | En colliders form. |
| `DrawColliders(Collider[] colliders)` | Formerna hos flera colliders. |
| `DrawText(Vector3 position, string text, float size)` | En textetikett. |

## Exempel [#example]

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
