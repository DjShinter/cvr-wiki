---
title: "DebugAPI"
description: "Med RuntimeGizmos i den globale værdi DebugAPI kan Lua-scripts tegne linjer, pile, figurer, collidere, mesh og tekst, når spillet kalder OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` tegner blandt andet linjer, kugler og tekst direkte i spillet, så du kan se, hvad scriptet gør under kørsel. Kald kun tegnemetoderne fra funktionen `OnDrawRuntimeGizmos()`, og slå både eksperimentelle gizmoer og gizmoer af typen Lua til i spillets indstillinger for at se resultatet.

## Visning af gizmoer [#when-gizmos-are-drawn]

Hvis scriptet definerer en global funktion med navnet `OnDrawRuntimeGizmos()`, registrerer Lua-komponenten en gizmo under kørsel, så længe komponenten er slået til. Spillet kalder funktionen, hver gang det tegner gizmoer, hvilket kun sker hos spillere, der har slået både eksperimentelle gizmoer og Lua-kategorien til. Lad derfor spilmekanikken fungere uafhængigt af gizmoerne.

Kald til tegnemetoder uden for `OnDrawRuntimeGizmos()` giver en fejl.

## DebugAPI [#debugapi]

| Egenskab | Beskrivelse |
| --- | --- |
| `RuntimeGizmos` | Objekt med de tegnemetoder og egenskaber, der er beskrevet nedenfor. |

## RuntimeGizmos [#runtimegizmos]

### Egenskaber [#properties]

| Navn | Beskrivelse |
| --- | --- |
| `Color : Color` | Den farve, tegnemetoden bruger, hvis kaldet ikke angiver en farve. |
| `Opacity : float` | Den opacitet, tegnemetoden bruger, hvis kaldet ikke angiver en opacitet. |

### Metoder [#methods]

Hver metode har desuden to overbelastninger, der udvider argumentlisten med enten `Color` alene eller både `Color` og `opacity` til sidst.

| Metode | Beskrivelse |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Tegner en linje. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Tegner en pil fra `from` til `to`. |
| `DrawSphere(Vector3 position, float radius)` | Tegner en kugle. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Tegner en kasse. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Tegner en cylinder. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Tegner en kegle. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Tegner et mesh. |
| `DrawCollider(Collider collider)` | Tegner formen på én collider. |
| `DrawColliders(Collider[] colliders)` | Tegner formen på hver af de angivne collidere. |
| `DrawText(Vector3 position, string text, float size)` | Viser en tekstetiket. |

## Eksempel [#example]

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
