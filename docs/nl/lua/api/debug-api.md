---
title: "DebugAPI"
description: "De globale variabele DebugAPI en RuntimeGizmos voor het tekenen van lijnen, pijlen, vormen, colliders, meshes en tekst vanuit de gebeurtenis OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "384fd560a15c"
---

`DebugAPI.RuntimeGizmos` tekent vormen zoals lijnen, bollen en tekst tijdens het spelen. Dat helpt bij het onderzoeken van het gedrag van een script, bijvoorbeeld waar een raycast naartoe gaat, hoe groot een trigger is of welk doelobject het script heeft gekozen. Roep de tekenmethoden alleen aan binnen een functie `OnDrawRuntimeGizmos()` en schakel de experimentele gizmo's in de spelinstellingen in om ze zichtbaar te maken.

## Weergave van gizmo's [#when-gizmos-are-drawn]

Definieer een globale functie `OnDrawRuntimeGizmos()` op het hoogste niveau van het script. Zolang de component is ingeschakeld, roept het spel de functie telkens aan wanneer het gizmo's tekent. Net als bij elke gebeurtenis geldt een tijdslimiet van 1 seconde. Het spel tekent gizmo's alleen voor spelers die in de instellingen de experimentele gizmo's hebben ingeschakeld (standaard uit) en de categorie voor Lua-gizmo's niet hebben uitgeschakeld (standaard aan). Andere spelers zien ze nooit. Laat de gameplay daarom nergens afhangen van gizmo's.

Een aanroep van een tekenmethode op een andere plaats, bijvoorbeeld in `Update`, geeft de fout `Invalid attempt to use RuntimeGizmos outside of the designated gizmos callback context.` en stopt het script.

## DebugAPI [#debugapi]

| Eigenschap | Beschrijving |
| --- | --- |
| `RuntimeGizmos` | Het hieronder beschreven object dat de gizmo's tekent. |

## RuntimeGizmos [#runtimegizmos]

### Eigenschappen [#properties]

| Naam | Beschrijving |
| --- | --- |
| `Color : Color` | Standaardkleur voor tekenaanroepen zonder opgegeven kleur. |
| `Opacity : float` | Standaarddekking voor tekenaanroepen zonder opgegeven dekking. |

### Methoden [#methods]

Elke methode heeft ook twee overloads die als laatste argumenten een `Color` of een `Color` en een `opacity` toevoegen.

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
