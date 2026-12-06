---
title: "DebugAPI"
description: "Pagguhit ng mga linya, arrow, hugis, collider, mesh at teksto gamit ang RuntimeGizmos ng global na DebugAPI sa event na OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

Habang tumatakbo ang laro, gumuguhit ang `DebugAPI.RuntimeGizmos` ng mga linya, sphere, teksto at iba pang pantulong sa pag-debug upang makita ang ginagawa ng script. Sa loob lamang ng function na `OnDrawRuntimeGizmos()` maaaring tawagin ang mga method sa pagguhit. Lilitaw ang mga guhit kapag naka-enable ang mga experimental na gizmo ng laro pati ang kategorya para sa mga gizmo ng Lua.

## Mga kondisyon sa pagguhit ng gizmo [#when-gizmos-are-drawn]

Kung may global na function na `OnDrawRuntimeGizmos()` ang script, nagrerehistro ang behaviour ng runtime gizmo habang naka-enable ito. Tinatawag ng laro ang function tuwing gumuguhit ito ng mga gizmo, na nangyayari lamang kapag naka-enable sa mga setting ng manlalaro ang mga experimental na gizmo at ang kategorya para sa mga gizmo ng Lua. Kapag naka-off ang mga setting na iyon, walang makikitang mga gizmo ang manlalaro, kaya kailangang gumana ang gameplay kahit wala ang mga guhit.

Naglalabas ng error ang laro kapag tinawag ang isang method sa pagguhit sa labas ng `OnDrawRuntimeGizmos()`.

## DebugAPI [#debugapi]

| Property | Paglalarawan |
| --- | --- |
| `RuntimeGizmos` | Object para sa pagguhit ng mga gizmo. Nasa ibaba ang mga property at method nito. |

## RuntimeGizmos [#runtimegizmos]

### Mga property [#properties]

| Pangalan | Paglalarawan |
| --- | --- |
| `Color : Color` | Default na kulay kapag walang kulay na ipinasa sa draw call. |
| `Opacity : float` | Default na opacity kapag walang opacity na ipinasa sa draw call. |

### Mga method [#methods]

May dalawa pang overload ang bawat method. Sa isa, `Color` ang huling argument, at sa isa pa, `Color` at `opacity` ang huling dalawang argument.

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
