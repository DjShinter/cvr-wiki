---
title: "DebugAPI"
description: "Den globale værdi DebugAPI og dens RuntimeGizmos tegner linjer, pile, former, collidere, meshes og tekst fra hændelsen OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

Med `DebugAPI.RuntimeGizmos` kan du tegne figurer som linjer og kugler samt tekst i spillet, så du kan se, hvad dit script gør. Kald kun tegnemetoderne i en `OnDrawRuntimeGizmos()`-funktion. Slå eksperimentelle gizmoer og gizmoer af typen Lua til i spillets indstillinger for at se dem.

## Hvornår tegnes gizmoer?

Hvis dit script definerer en global `OnDrawRuntimeGizmos()`-funktion, registrerer komponenten en gizmo, mens den er slået til. Spillet kalder funktionen, hver gang det tegner gizmoer. Spilleren skal slå både eksperimentelle gizmoer og Lua-kategorien til i sine indstillinger for at se dem. Sørg derfor for, at spilmekanikken også virker uden gizmoerne.

Hvis du kalder en tegnemetode uden for `OnDrawRuntimeGizmos()`, får du en fejl.

## DebugAPI

| Egenskab | Beskrivelse |
| --- | --- |
| `RuntimeGizmos` | Objektet til at tegne gizmoer, som er beskrevet nedenfor. |

## RuntimeGizmos

### Egenskaber

| Navn | Beskrivelse |
| --- | --- |
| `Color : Color` | Standardfarve for tegnekald, hvor du udelader farven. |
| `Opacity : float` | Standardopacitet for tegnekald, hvor du udelader opaciteten. |

### Metoder

Hver metode har også to overbelastninger. De tager enten `Color` eller både `Color` og `opacity` som de sidste argumenter.

| Metode | Beskrivelse |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | En linje. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | En pil fra `from` til `to`. |
| `DrawSphere(Vector3 position, float radius)` | En kugle. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | En kasse. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | En cylinder. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | En kegle. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Et mesh. |
| `DrawCollider(Collider collider)` | Formen på én collider. |
| `DrawColliders(Collider[] colliders)` | Formen på hver af flere collidere. |
| `DrawText(Vector3 position, string text, float size)` | En tekstetiket. |

## Eksempel

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
