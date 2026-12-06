---
title: "DebugAPI"
description: "Den globale verdien DebugAPI gir tilgang til RuntimeGizmos, som tegner linjer, piler, former, collidere, mesher og tekst ved hendelsen OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` tegner blant annet linjer, kuler og tekst mens spillet kjører, slik at du kan se hva et skript gjør. Bruk tegnemetodene bare inne i en `OnDrawRuntimeGizmos()`-funksjon, og aktiver både eksperimentelle gizmoer og Lua-kategorien i spillinnstillingene for å se det skriptet tegner.

## Tegning av gizmoer [#when-gizmos-are-drawn]

Når skriptet definerer en global `OnDrawRuntimeGizmos()`-funksjon, holder skriptkomponenten en gizmo registrert så lenge komponenten er aktivert. Spillet kaller funksjonen hver gang det tegner gizmoer, noe det bare gjør når spilleren har aktivert både eksperimentelle gizmoer og Lua-kategorien. Unngå derfor spillmekanikk som avhenger av gizmoene, siden spillere som lar innstillingene være avslått, aldri ser dem.

Kall til tegnemetoder utenfor `OnDrawRuntimeGizmos()` gir en feil.

## DebugAPI [#debugapi]

| Egenskap | Beskrivelse |
| --- | --- |
| `RuntimeGizmos` | Objektet som tegner gizmoer. Egenskapene og metodene er beskrevet nedenfor. |

## RuntimeGizmos [#runtimegizmos]

### Egenskaper [#properties]

| Navn | Beskrivelse |
| --- | --- |
| `Color : Color` | Fargen som brukes når tegnekallet ikke angir en farge. |
| `Opacity : float` | Opasiteten som brukes når tegnekallet ikke angir opasitet. |

### Metoder [#methods]

Hver metode har også to overlastede varianter, der de siste argumentene er henholdsvis `Color` alene og `Color` sammen med `opacity`.

| Metode | Beskrivelse |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Tegner en linje. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Tegner en pil fra `from` til `to`. |
| `DrawSphere(Vector3 position, float radius)` | Tegner en kule. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Tegner en boks. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Tegner en sylinder. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Tegner en kjegle. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Tegner en mesh. |
| `DrawCollider(Collider collider)` | Tegner formen til én collider. |
| `DrawColliders(Collider[] colliders)` | Tegner formene til flere collidere. |
| `DrawText(Vector3 position, string text, float size)` | Tegner en tekstetikett. |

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
