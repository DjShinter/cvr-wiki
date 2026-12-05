---
title: "DebugAPI"
description: "Den globala variabeln DebugAPI och dess RuntimeGizmos ritar linjer, pilar, former, colliders, meshar och text från händelsen OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

Med `DebugAPI.RuntimeGizmos` kan du rita till exempel linjer, sfärer och text medan spelet körs. Det hjälper dig att se vad skriptet gör. Anropa ritmetoderna enbart inifrån funktionen `OnDrawRuntimeGizmos()`. Aktivera både experimentella gizmos och kategorin för Lua-gizmos i spelinställningarna för att se dem.

## När gizmos ritas

Om du definierar den globala funktionen `OnDrawRuntimeGizmos()` i skriptet registrerar komponenten en gizmo för körtid så länge den är aktiverad. Spelet anropar funktionen varje gång det ritar gizmos. Det gör det bara om spelaren har aktiverat experimentella gizmos och Lua-kategorin i sina inställningar. Spelare som låter inställningarna vara avstängda ser aldrig dina gizmos. Se därför till att spelet går att spela även utan dem.

Anrop till en ritmetod utanför `OnDrawRuntimeGizmos()` ger ett fel.

## DebugAPI

| Egenskap | Beskrivning |
| --- | --- |
| `RuntimeGizmos` | Objektet som ritar gizmos och beskrivs nedan. |

## RuntimeGizmos

### Egenskaper

| Namn | Beskrivning |
| --- | --- |
| `Color : Color` | Standardfärg när ritanropet saknar färgargument. |
| `Opacity : float` | Standardvärde för opacitet när ritanropet saknar opacitetsargument. |

### Metoder

Varje metod har dessutom två överlagringar. De tar antingen `Color` eller både `Color` och `opacity` sist i argumentlistan.

| Metod | Beskrivning |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | En linje. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | En pil från `from` till `to`. |
| `DrawSphere(Vector3 position, float radius)` | En sfär. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Ett rätblock. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | En cylinder. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | En kon. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | En mesh. |
| `DrawCollider(Collider collider)` | Formen på en collider. |
| `DrawColliders(Collider[] colliders)` | Formerna på flera colliders. |
| `DrawText(Vector3 position, string text, float size)` | En textetikett. |

## Exempel

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
