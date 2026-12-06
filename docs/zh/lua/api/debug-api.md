---
title: "DebugAPI"
description: "全局对象 DebugAPI 及其 RuntimeGizmos 绘制接口，可在 OnDrawRuntimeGizmos 事件中绘制线段、箭头、几何形状、碰撞体、网格和文字。"
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` 可以在游戏运行时绘制线段、球体和文字等辅助标记，便于观察脚本的行为。绘制方法只能在 `OnDrawRuntimeGizmos()` 函数内调用，在游戏的实验性设置中启用辅助标记及其 Lua 类别后，即可看到绘制结果。

## 绘制与显示条件 [#when-gizmos-are-drawn]

如果脚本定义了全局函数 `OnDrawRuntimeGizmos()`，脚本组件会在启用期间注册一个运行时辅助标记，游戏每次绘制辅助标记时都会调用该函数。只有玩家在本地同时启用了实验性辅助标记和 Lua 类别，游戏才会绘制这些标记。部分玩家因此看不到标记，游戏玩法不应依赖它们。

任何绘制方法在 `OnDrawRuntimeGizmos()` 之外调用都会报错。

## DebugAPI [#debugapi]

| 属性 | 说明 |
| --- | --- |
| `RuntimeGizmos` | 运行时辅助标记的绘制接口，见下节。 |

## RuntimeGizmos [#runtimegizmos]

### 属性 [#properties]

| 名称 | 说明 |
| --- | --- |
| `Color : Color` | 调用绘制方法时未传入颜色，则使用此值。 |
| `Opacity : float` | 调用绘制方法时未传入不透明度，则使用此值。 |

### 方法 [#methods]

每个绘制方法还有两个重载，一个在参数列表末尾加上 `Color`，另一个则在末尾加上 `Color` 和 `opacity`。

| 方法 | 绘制结果 |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | 线段 |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | 从 `from` 指向 `to` 的箭头 |
| `DrawSphere(Vector3 position, float radius)` | 球体 |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | 长方体 |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | 圆柱体 |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | 圆锥体 |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | 网格 |
| `DrawCollider(Collider collider)` | 单个碰撞体的形状 |
| `DrawColliders(Collider[] colliders)` | 多个碰撞体各自的形状 |
| `DrawText(Vector3 position, string text, float size)` | 文本标签 |

## 示例 [#example]

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
