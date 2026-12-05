---
title: "DebugAPI"
description: "De globale variabele DebugAPI en RuntimeGizmos, waarmee je vanuit de gebeurtenis OnDrawRuntimeGizmos lijnen, pijlen, vormen, colliders, meshes en tekst tekent."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

Met `DebugAPI.RuntimeGizmos` teken je lijnen, bollen, tekst en andere hulpmiddelen in het spel om te zien wat je script doet. Roep de tekenmethoden alleen aan binnen een functie `OnDrawRuntimeGizmos()`. Zet in de experimentele instellingen van het spel zowel de gizmo's als de categorie voor Lua-gizmo's aan om ze te zien.

## Wanneer het spel gizmo's tekent

Als je script een globale functie `OnDrawRuntimeGizmos()` definieert, registreert de component een runtimegizmo zolang die aanstaat. Het spel roept deze functie telkens aan wanneer het gizmo's tekent. Dat doet het alleen als de speler zowel experimentele gizmo's als de categorie voor Lua-gizmo's heeft aangezet. Laat de werking van het spel dus niet afhangen van gizmo's, want met die instellingen uit ziet een speler ze niet.

Als je buiten `OnDrawRuntimeGizmos()` een tekenmethode aanroept, krijg je een foutmelding.

## DebugAPI

| Eigenschap | Beschrijving |
| --- | --- |
| `RuntimeGizmos` | Het object waarmee je gizmo's tekent, hieronder beschreven. |

## RuntimeGizmos

### Eigenschappen

| Naam | Beschrijving |
| --- | --- |
| `Color : Color` | Standaardkleur als je bij het tekenen geen kleur meegeeft. |
| `Opacity : float` | Standaarddekking als je bij het tekenen geen dekking meegeeft. |

### Methoden

Elke methode heeft ook twee overloads. Bij de ene geef je als laatste argument een `Color` mee, bij de andere een `Color` en een `opacity`.

| Methode | Beschrijving |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Een lijn. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Een pijl van `from` naar `to`. |
| `DrawSphere(Vector3 position, float radius)` | Een bol. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Een balk. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Een cilinder. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Een kegel. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Een mesh. |
| `DrawCollider(Collider collider)` | De vorm van één collider. |
| `DrawColliders(Collider[] colliders)` | De vormen van meerdere colliders. |
| `DrawText(Vector3 position, string text, float size)` | Een tekstlabel. |

## Voorbeeld

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
