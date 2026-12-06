---
title: "DebugAPI"
description: "Lijnen, pijlen, vormen, colliders, meshes en tekst tekenen via RuntimeGizmos in de globale variabele DebugAPI, vanuit de gebeurtenis OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` tekent onder meer lijnen, bollen en tekst in het spel, zodat zichtbaar wordt wat een script doet. Roep de tekenmethoden alleen aan binnen een functie `OnDrawRuntimeGizmos()` en schakel in de experimentele spelinstellingen zowel de gizmo's als de categorie voor Lua-gizmo's in om de tekeningen te zien.

## Weergave van gizmo's [#when-gizmos-are-drawn]

Als een script een globale functie `OnDrawRuntimeGizmos()` definieert, registreert de bijbehorende component een runtimegizmo zolang de component is ingeschakeld. Het spel roept de functie telkens aan wanneer het gizmo's tekent. Het tekent ze alleen als de speler zowel de experimentele gizmo's als de categorie voor Lua-gizmo's heeft ingeschakeld. Laat de gameplay daarom niet afhangen van gizmo's, want spelers die deze instellingen uit laten staan, krijgen ze nooit te zien.

Een aanroep van een tekenmethode buiten `OnDrawRuntimeGizmos()` leidt tot een fout.

## DebugAPI [#debugapi]

| Eigenschap | Beschrijving |
| --- | --- |
| `RuntimeGizmos` | Het hieronder beschreven object dat de gizmo's tekent. |

## RuntimeGizmos [#runtimegizmos]

### Eigenschappen [#properties]

| Naam | Beschrijving |
| --- | --- |
| `Color : Color` | Kleur die geldt als de aanroep geen kleur opgeeft. |
| `Opacity : float` | Dekking die geldt als de aanroep geen dekking opgeeft. |

### Methoden [#methods]

Elke methode heeft twee extra overloads die argumenten aan het eind toevoegen. De ene voegt een `Color` toe, de andere een `Color` en een `opacity`.

| Methode | Beschrijving |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Tekent een lijn. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Tekent een pijl van `from` naar `to`. |
| `DrawSphere(Vector3 position, float radius)` | Tekent een bol. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Tekent een balk. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Tekent een cilinder. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Tekent een kegel. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Tekent een mesh. |
| `DrawCollider(Collider collider)` | Tekent de vorm van één collider. |
| `DrawColliders(Collider[] colliders)` | Tekent de vormen van meerdere colliders. |
| `DrawText(Vector3 position, string text, float size)` | Tekent een tekstlabel. |

## Voorbeeld [#example]

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
