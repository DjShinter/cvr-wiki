---
title: "DebugAPI"
description: "Pagguhit ng mga linya, arrow, hugis, collider, mesh at teksto gamit ang RuntimeGizmos ng global na DebugAPI sa event na OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "384fd560a15c"
---

Gumuguhit ang `DebugAPI.RuntimeGizmos` ng mga hugis at teksto para sa pag-debug habang tumatakbo ang laro, gaya ng mga linya at sphere. Nakakatulong ito upang makita ang ginagawa ng script, halimbawa kung saan patungo ang raycast, kung gaano kalaki ang trigger, o kung aling target ang pinili ng script. Tawagin lamang ang mga method nito sa pagguhit sa loob ng function na `OnDrawRuntimeGizmos()` at i-on ang mga experimental na gizmo ng laro upang makita ang mga guhit.

## Mga kondisyon sa pagguhit ng gizmo [#when-gizmos-are-drawn]

Magdeklara ng global na function na `OnDrawRuntimeGizmos()` sa top-level na code ng script. Habang naka-enable ang component, tinatawag ng laro ang function tuwing gumuguhit ito ng mga gizmo. Gaya ng bawat event, may limitasyon itong 1 segundo. Gumuguhit lamang ang laro ng mga gizmo para sa manlalarong nag-on ng mga experimental na gizmo sa mga setting (naka-off bilang default) at hindi nag-off ng uri ng gizmo para sa Lua (naka-on bilang default). Hindi makikita ng ibang manlalaro ang mga gizmo, kaya tiyaking hindi nakadepende rito ang gameplay.

Kapag tumawag ng method sa pagguhit sa ibang lugar, halimbawa sa `Update`, naglalabas ito ng error na `Invalid attempt to use RuntimeGizmos outside of the designated gizmos callback context.` at tumitigil ang script.

## DebugAPI [#debugapi]

| Property | Paglalarawan |
| --- | --- |
| `RuntimeGizmos` | Object para sa pagguhit ng mga gizmo na inilalarawan sa ibaba. |

## RuntimeGizmos [#runtimegizmos]

### Mga property [#properties]

| Pangalan | Paglalarawan |
| --- | --- |
| `Color : Color` | Default na kulay kapag walang kulay na ipinasa sa tawag sa pagguhit. |
| `Opacity : float` | Default na opacity kapag walang opacity na ipinasa sa tawag sa pagguhit. |

### Mga method [#methods]

May dalawa pang overload ang bawat method. Sa isa, `Color` ang idinaragdag na huling argument, at sa isa pa, `Color` at `opacity` ang idinaragdag na huling dalawang argument.

| Method | Paglalarawan |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Gumuguhit ng linya. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Gumuguhit ng arrow mula sa `from` hanggang sa `to`. |
| `DrawSphere(Vector3 position, float radius)` | Gumuguhit ng sphere. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Gumuguhit ng kahon. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Gumuguhit ng cylinder. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Gumuguhit ng cone. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Gumuguhit ng mesh. |
| `DrawCollider(Collider collider)` | Iginuguhit ang hugis ng isang collider. |
| `DrawColliders(Collider[] colliders)` | Iginuguhit ang mga hugis ng ilang collider. |
| `DrawText(Vector3 position, string text, float size)` | Gumuguhit ng teksto bilang label. |

## Halimbawa [#example]

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
