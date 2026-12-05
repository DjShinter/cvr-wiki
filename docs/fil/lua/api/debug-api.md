---
title: "DebugAPI"
description: "Ang global na DebugAPI at ang RuntimeGizmos nito para gumuhit ng mga linya, arrow, hugis, collider, mesh at text mula sa event na OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

Gumuguhit ang `DebugAPI.RuntimeGizmos` ng mga linya, sphere, text at iba pang debug visual habang tumatakbo ang laro para makita mo kung ano ang ginagawa ng script mo. Tawagin lang ang mga draw method nito sa loob ng function na `OnDrawRuntimeGizmos()`. Para makita ang mga guhit, i-enable ang experimental na gizmo settings ng laro pati ang kategorya ng Lua gizmo.

## Kailan iginuguhit ang mga gizmo

Kapag may global function na `OnDrawRuntimeGizmos()` ang script mo, nagrerehistro ang behaviour ng runtime gizmo habang naka-enable ito. Tinatawag ng laro ang function tuwing gumuguhit ito ng gizmo, at ginagawa lang ito kapag naka-enable ang experimental gizmos at ang kategorya ng Lua gizmo sa settings ng manlalaro. Kapag naka-off ang mga setting na iyon, walang makikitang gizmo ang manlalaro. Siguraduhing gumagana ang gameplay kahit wala ang mga gizmo.

Magkaka-error kung tatawag ka ng draw method sa labas ng `OnDrawRuntimeGizmos()`.

## DebugAPI

| Property | Paglalarawan |
| --- | --- |
| `RuntimeGizmos` | Ang object na ginagamit para gumuhit ng mga gizmo na inilalarawan sa ibaba. |

## RuntimeGizmos

### Mga property

| Pangalan | Paglalarawan |
| --- | --- |
| `Color : Color` | Default na kulay kapag walang ipinasa sa draw call. |
| `Opacity : float` | Default na opacity kapag walang ipinasa sa draw call. |

### Mga method

May dalawa pang overload ang bawat method. Ang isa ay nagdaragdag ng `Color` sa dulo ng mga argument. Ang isa naman ay nagdaragdag ng `Color` at `opacity`.

| Method | Paglalarawan |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Isang linya. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Arrow mula sa `from` papuntang `to`. |
| `DrawSphere(Vector3 position, float radius)` | Isang sphere. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Isang kahon. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Isang cylinder. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Isang cone. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Isang mesh. |
| `DrawCollider(Collider collider)` | Hugis ng isang collider. |
| `DrawColliders(Collider[] colliders)` | Mga hugis ng ilang collider. |
| `DrawText(Vector3 position, string text, float size)` | Isang text label. |

## Halimbawa

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
