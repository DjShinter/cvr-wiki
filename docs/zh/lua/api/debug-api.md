---
title: "DebugAPI"
description: "全局对象 DebugAPI 及其 RuntimeGizmos 绘制接口，可在 OnDrawRuntimeGizmos 事件中绘制线段、箭头、形状、碰撞体、网格和文字。"
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` 可以在游戏运行时画出线段、球体和文字等辅助标记，方便你观察脚本在做什么。只在 `OnDrawRuntimeGizmos()` 函数内调用绘制方法。要看到这些标记，请在游戏的实验性设置中启用辅助标记，再启用 Lua 类别。

## 绘制时机

如果脚本定义了全局函数 `OnDrawRuntimeGizmos()`，脚本组件会在启用期间注册一个运行时辅助标记。每次绘制辅助标记时，游戏都会调用这个函数。只有玩家在自己的设置中启用了实验性辅助标记和 Lua 类别，游戏才会绘制这些标记。关闭设置的玩家看不到标记，所以别让玩法依赖它们。

在 `OnDrawRuntimeGizmos()` 之外调用任何绘制方法都会报错。

## DebugAPI

| 属性 | 说明 |
| --- | --- |
| `RuntimeGizmos` | 用于绘制辅助标记的接口，见下文。 |

## RuntimeGizmos

### 属性

| 名称 | 说明 |
| --- | --- |
| `Color : Color` | 绘制调用未指定颜色时使用的默认颜色。 |
| `Opacity : float` | 绘制调用未指定不透明度时使用的默认不透明度。 |

### 方法

每个方法还有两个重载，可以在参数末尾追加一个 `Color`，或者同时追加 `Color` 和 `opacity`。

| 方法 | 说明 |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | 绘制线段。 |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | 绘制从 `from` 指向 `to` 的箭头。 |
| `DrawSphere(Vector3 position, float radius)` | 绘制球体。 |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | 绘制长方体。 |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | 绘制圆柱体。 |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | 绘制圆锥体。 |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | 绘制网格。 |
| `DrawCollider(Collider collider)` | 绘制单个碰撞体的形状。 |
| `DrawColliders(Collider[] colliders)` | 绘制多个碰撞体的形状。 |
| `DrawText(Vector3 position, string text, float size)` | 绘制文字标签。 |

## 示例

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
