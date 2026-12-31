---
title: "DebugAPI"
description: "全局对象 DebugAPI 及其 RuntimeGizmos 绘制接口，可在 OnDrawRuntimeGizmos 事件中绘制线段、箭头、形状、碰撞体、网格和文本。"
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "384fd560a15c"
---

`DebugAPI.RuntimeGizmos` 可以在游戏运行时绘制线段、球体和文字等调试用的辅助标记，便于观察射线检测的方向、触发器的大小、脚本选中的目标等。绘制方法只能在 `OnDrawRuntimeGizmos()` 函数中调用。启用游戏中的实验性辅助标记后，即可查看绘制结果。

## 辅助标记的绘制条件 [#when-gizmos-are-drawn]

在脚本的顶层定义全局函数 `OnDrawRuntimeGizmos()`。组件处于启用状态时，游戏每次绘制辅助标记都会调用该函数。与其他事件一样，该事件也有 1 秒的执行时间限制。只有玩家在设置中启用了实验性辅助标记（默认关闭），且没有关闭 Lua 类别的辅助标记（默认开启），游戏才会为该玩家绘制这些标记。其他玩家始终看不到，因此不应让游戏玩法依赖这些标记。

在其他位置（例如 `Update`）调用绘制方法时，会产生错误 `Invalid attempt to use RuntimeGizmos outside of the designated gizmos callback context.` 并停止脚本。

## DebugAPI [#debugapi]

| 属性 | 说明 |
| --- | --- |
| `RuntimeGizmos` | 下文介绍的辅助标记绘制接口。 |

## RuntimeGizmos [#runtimegizmos]

### 属性 [#properties]

| 名称 | 说明 |
| --- | --- |
| `Color : Color` | 未传入颜色时使用的默认颜色。 |
| `Opacity : float` | 未传入不透明度时使用的默认不透明度。 |

### 方法 [#methods]

每个方法还提供两个重载，分别在参数列表末尾增加 `Color`，或同时增加 `Color` 和 `opacity`。

| 方法 | 说明 |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | 线段。 |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | 从 `from` 指向 `to` 的箭头。 |
| `DrawSphere(Vector3 position, float radius)` | 球体。 |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | 长方体。 |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | 圆柱体。 |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | 圆锥体。 |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | 网格。 |
| `DrawCollider(Collider collider)` | 单个碰撞体的形状。 |
| `DrawColliders(Collider[] colliders)` | 多个碰撞体的形状。 |
| `DrawText(Vector3 position, string text, float size)` | 文本标签。 |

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
