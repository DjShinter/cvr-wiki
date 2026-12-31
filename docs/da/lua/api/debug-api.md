---
title: "DebugAPI"
description: "Den globale værdi DebugAPI og dens RuntimeGizmos til tegning af linjer, pile, figurer, collidere, mesh og tekst fra hændelsen OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "384fd560a15c"
---

`DebugAPI.RuntimeGizmos` tegner figurer til fejlfinding, f.eks. linjer, kugler og tekst, direkte i spillet. Det gør det muligt at se, hvad et script gør, f.eks. retningen på et raycast, størrelsen på en trigger eller hvilket mål scriptet har valgt. Kald kun tegnemetoderne inde i en funktion med navnet `OnDrawRuntimeGizmos()`, og slå eksperimentelle gizmoer til i spillet for at se resultatet.

## Visning af gizmoer [#when-gizmos-are-drawn]

Definér en global funktion med navnet `OnDrawRuntimeGizmos()` på øverste niveau i scriptet. Så længe komponenten er aktiv, kalder spillet funktionen, hver gang det tegner gizmoer. Som ved alle hændelser er tidsgrænsen 1 sekund. Spillet tegner kun gizmoer hos spillere, der har slået eksperimentelle gizmoer til i indstillingerne (slået fra som standard) og ikke har slået gizmoer af typen Lua fra (slået til som standard). Andre spillere ser dem aldrig, så lad spilmekanikken fungere uafhængigt af gizmoerne.

Kald til en tegnemetode andre steder, f.eks. i `Update`, udløser fejlen `Invalid attempt to use RuntimeGizmos outside of the designated gizmos callback context.` og stopper scriptet.

## DebugAPI [#debugapi]

| Egenskab | Beskrivelse |
| --- | --- |
| `RuntimeGizmos` | Objektet til tegning af gizmoer, som er beskrevet nedenfor. |

## RuntimeGizmos [#runtimegizmos]

### Egenskaber [#properties]

| Navn | Beskrivelse |
| --- | --- |
| `Color : Color` | Standardfarve for tegnekald, der ikke angiver en farve. |
| `Opacity : float` | Standardopacitet for tegnekald, der ikke angiver en opacitet. |

### Metoder [#methods]

Hver metode har desuden to overbelastninger, der tilføjer enten `Color` eller både `Color` og `opacity` som de sidste argumenter.

| Metode | Beskrivelse |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Tegner en linje. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Tegner en pil fra `from` til `to`. |
| `DrawSphere(Vector3 position, float radius)` | Tegner en kugle. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Tegner en kasse. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Tegner en cylinder. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Tegner en kegle. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Tegner et mesh. |
| `DrawCollider(Collider collider)` | Tegner formen på en enkelt collider. |
| `DrawColliders(Collider[] colliders)` | Tegner formerne på flere collidere. |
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
