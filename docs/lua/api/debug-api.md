---
title: "DebugAPI"
description: "The DebugAPI global and its RuntimeGizmos drawer: lines, arrows, shapes, colliders, meshes and text drawn from the OnDrawRuntimeGizmos event."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
---

`DebugAPI.RuntimeGizmos` draws debug shapes such as lines, spheres and text in the running game, which helps when you need to see what a script is doing: where a raycast goes, how big a trigger is, which target it picked. Call its draw methods only inside an `OnDrawRuntimeGizmos()` function, and turn on the game's experimental gizmos to see them.

## When gizmos are drawn

Define a global `OnDrawRuntimeGizmos()` function at the top level of your script. While the component is enabled, the game calls it every time it draws gizmos, and like every event it has a 1 second limit. The game only draws gizmos for a player who has turned on experimental gizmos in the settings (off by default) and has not turned off the Lua gizmo type (on by default). Everyone else never sees them, so keep gizmos out of anything gameplay depends on.

Calling a draw method anywhere else, for example in `Update`, raises `Invalid attempt to use RuntimeGizmos outside of the designated gizmos callback context.` and stops the script.

## DebugAPI

| Property | Description |
| --- | --- |
| `RuntimeGizmos` | The gizmo drawer described below. |

## RuntimeGizmos

### Properties

| Name | Description |
| --- | --- |
| `Color : Color` | Default colour for draw calls that don't pass one. |
| `Opacity : float` | Default opacity for draw calls that don't pass one. |

### Methods

Each method also has two overloads that add a `Color`, or a `Color` and an `opacity`, as the last arguments.

| Method | Description |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | A line. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | An arrow from `from` to `to`. |
| `DrawSphere(Vector3 position, float radius)` | A sphere. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | A box. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | A cylinder. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | A cone. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | A mesh. |
| `DrawCollider(Collider collider)` | The shape of one collider. |
| `DrawColliders(Collider[] colliders)` | The shapes of several colliders. |
| `DrawText(Vector3 position, string text, float size)` | A text label. |

## Example

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
