---
title: "DebugAPI"
description: "Den globale verdien DebugAPI og RuntimeGizmos, som tegner linjer, piler, former, collidere, mesher og tekst ved hendelsen OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "384fd560a15c"
---

`DebugAPI.RuntimeGizmos` tegner figurer som linjer, kuler og tekst mens spillet kjører. Det er nyttig under feilsøking, for eksempel for å se hvor en raycast går, hvor stort et triggervolum er eller hvilket mål skriptet valgte. Kall tegnemetodene bare inne i en `OnDrawRuntimeGizmos()`-funksjon, og aktiver eksperimentelle gizmoer i spillet for å se dem.

## Vilkår for tegning av gizmoer [#when-gizmos-are-drawn]

Definer en global `OnDrawRuntimeGizmos()`-funksjon på øverste nivå i skriptet. Så lenge komponenten er aktivert, kaller spillet funksjonen hver gang det tegner gizmoer. Som alle andre hendelser har den en tidsgrense på 1 sekund. Spillet tegner bare gizmoer for spillere som har aktivert eksperimentelle gizmoer i innstillingene (av som standard) og beholdt Lua-kategorien aktivert (på som standard). Ingen andre spillere ser dem, så sørg for at spillmekanikken fungerer uten gizmoene.

Kall til en tegnemetode andre steder, for eksempel i `Update`, utløser feilen `Invalid attempt to use RuntimeGizmos outside of the designated gizmos callback context.` og stopper skriptet.

## DebugAPI [#debugapi]

| Egenskap | Beskrivelse |
| --- | --- |
| `RuntimeGizmos` | Objektet som tegner gizmoer, beskrevet nedenfor. |

## RuntimeGizmos [#runtimegizmos]

### Egenskaper [#properties]

| Navn | Beskrivelse |
| --- | --- |
| `Color : Color` | Standardfarge for tegnemetoder der kallet ikke angir farge. |
| `Opacity : float` | Standardopasitet for tegnemetoder der kallet ikke angir opasitet. |

### Metoder [#methods]

Hver metode har også to overlastede varianter, med enten `Color` eller `Color` og `opacity` som siste argumenter.

| Metode | Beskrivelse |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | En linje. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | En pil fra `from` til `to`. |
| `DrawSphere(Vector3 position, float radius)` | En kule. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | En boks. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | En sylinder. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | En kjegle. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | En mesh. |
| `DrawCollider(Collider collider)` | Formen til én collider. |
| `DrawColliders(Collider[] colliders)` | Formene til flere collidere. |
| `DrawText(Vector3 position, string text, float size)` | En tekstetikett. |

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
