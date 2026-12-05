---
title: "DebugAPI"
description: "Den globale verdien DebugAPI og RuntimeGizmos, som tegner linjer, piler, former, kolliderere, mesh og tekst fra OnDrawRuntimeGizmos-hendelsen."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` tegner blant annet linjer, kuler og tekst mens spillet kjører, så du kan se hva skriptet gjør. Kall tegnemetodene bare inne i en `OnDrawRuntimeGizmos()`-funksjon. For å se det som tegnes, må du slå på både eksperimentelle gizmoer og Lua-kategorien i spillinnstillingene.

## Når gizmoer tegnes

Hvis skriptet definerer en global `OnDrawRuntimeGizmos()`-funksjon, registrerer skriptkomponenten en gizmo så lenge komponenten er aktivert. Spillet kaller funksjonen hver gang det tegner gizmoer. Det skjer bare hvis spilleren har slått på både eksperimentelle gizmoer og Lua-kategorien i innstillingene. Spillere som lar innstillingene være avslått, ser aldri gizmoene dine, så pass på at spillmekanikken ikke er avhengig av dem.

Hvis du kaller en tegnemetode utenfor `OnDrawRuntimeGizmos()`, får du en feil.

## DebugAPI

| Egenskap | Beskrivelse |
| --- | --- |
| `RuntimeGizmos` | Objektet som tegner gizmoene, beskrevet nedenfor. |

## RuntimeGizmos

### Egenskaper

| Navn | Beskrivelse |
| --- | --- |
| `Color : Color` | Standardfarge for tegnekall der du utelater fargen. |
| `Opacity : float` | Standard opasitet for tegnekall der du utelater opasiteten. |

### Metoder

Hver metode har også to overlastinger. Du kan legge til `Color`, eller `Color` og `opacity`, til slutt i argumentlista.

| Metode | Beskrivelse |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | En linje. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | En pil fra `from` til `to`. |
| `DrawSphere(Vector3 position, float radius)` | En kule. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | En boks. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | En sylinder. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | En kjegle. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Et mesh. |
| `DrawCollider(Collider collider)` | Formen til én kolliderer. |
| `DrawColliders(Collider[] colliders)` | Formene til flere kolliderere. |
| `DrawText(Vector3 position, string text, float size)` | En tekstetikett. |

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
