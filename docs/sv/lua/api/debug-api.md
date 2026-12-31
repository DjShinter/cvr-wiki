---
title: "DebugAPI"
description: "Den globala variabeln DebugAPI och dess RuntimeGizmos, som ritar linjer, pilar, former, colliders, meshar och text vid händelsen OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "384fd560a15c"
---

`DebugAPI.RuntimeGizmos` ritar former som linjer och sfärer samt text vid felsökning medan spelet körs. Det gör det möjligt att se vad skriptet gör, till exempel vilken väg ett stråltest tar, hur stor en utlösarvolym är eller vilket mål skriptet valde. Ritmetoderna får bara anropas inifrån funktionen `OnDrawRuntimeGizmos()`. Aktivera experimentella gizmos i spelet för att se dem.

## Villkor för visning av gizmos [#when-gizmos-are-drawn]

Definiera den globala funktionen `OnDrawRuntimeGizmos()` på skriptets översta nivå. Så länge komponenten är aktiverad anropar spelet funktionen varje gång det ritar gizmos. Liksom för alla händelser är tidsgränsen en sekund. Spelet visar bara gizmos för spelare som har aktiverat experimentella gizmos i inställningarna (avstängt som standard) och inte har stängt av Lua-kategorin för gizmos (aktiverad som standard). Övriga spelare ser dem aldrig, så spelmekaniken får inte vara beroende av gizmos.

Ett anrop till en ritmetod någon annanstans, till exempel i `Update`, ger felet `Invalid attempt to use RuntimeGizmos outside of the designated gizmos callback context.` och stoppar skriptet.

## DebugAPI [#debugapi]

| Egenskap | Beskrivning |
| --- | --- |
| `RuntimeGizmos` | Objektet som ritar gizmos och beskrivs nedan. |

## RuntimeGizmos [#runtimegizmos]

### Egenskaper [#properties]

| Namn | Beskrivning |
| --- | --- |
| `Color : Color` | Standardfärg för ritanrop som inte anger någon färg. |
| `Opacity : float` | Standardopacitet för ritanrop som inte anger någon opacitet. |

### Metoder [#methods]

Varje metod har även två överlagringar där `Color` respektive `Color` och `opacity` läggs till sist i argumentlistan.

| Metod | Beskrivning |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | En linje. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | En pil från `from` till `to`. |
| `DrawSphere(Vector3 position, float radius)` | En sfär. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Ett rätblock. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | En cylinder. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | En kon. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | En mesh. |
| `DrawCollider(Collider collider)` | Formen hos en collider. |
| `DrawColliders(Collider[] colliders)` | Formerna hos flera colliders. |
| `DrawText(Vector3 position, string text, float size)` | En textetikett. |

## Exempel [#example]

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
