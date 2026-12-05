---
title: "DebugAPI"
description: "Глобальный объект DebugAPI и его RuntimeGizmos. Из обработчика OnDrawRuntimeGizmos можно рисовать линии, стрелки, фигуры, коллайдеры, меши и подписи."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` рисует линии, сферы, подписи и другие отладочные гизмо прямо в игре. По ним удобно следить за тем, что делает скрипт. Вызывайте методы отрисовки только внутри функции `OnDrawRuntimeGizmos()`. Чтобы увидеть гизмо, включите в экспериментальных настройках игры отрисовку гизмо и категорию Lua.

## Когда игра рисует гизмо

Если в скрипте определена глобальная функция `OnDrawRuntimeGizmos()`, компонент регистрирует гизмо на время, пока он включён. Игра вызывает эту функцию при каждой отрисовке гизмо, если игрок включил в настройках экспериментальные гизмо и категорию Lua. При выключенных настройках игроки их не увидят, поэтому игровой процесс должен работать и без них.

Вызов метода отрисовки за пределами `OnDrawRuntimeGizmos()` приводит к ошибке.

## DebugAPI

| Свойство | Описание |
| --- | --- |
| `RuntimeGizmos` | Объект с методами отрисовки гизмо, описанными ниже. |

## RuntimeGizmos

### Свойства

| Имя | Описание |
| --- | --- |
| `Color : Color` | Цвет по умолчанию, если при отрисовке цвет не указан. |
| `Opacity : float` | Непрозрачность по умолчанию, если при отрисовке она не указана. |

### Методы

У каждого метода есть ещё две перегрузки. В одной последним аргументом передаётся `Color`, в другой последними аргументами передаются `Color` и `opacity`.

| Метод | Описание |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Отрезок. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Стрелка от `from` до `to`. |
| `DrawSphere(Vector3 position, float radius)` | Сфера. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Прямоугольный параллелепипед. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Цилиндр. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Конус. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Меш. |
| `DrawCollider(Collider collider)` | Форма одного коллайдера. |
| `DrawColliders(Collider[] colliders)` | Формы нескольких коллайдеров. |
| `DrawText(Vector3 position, string text, float size)` | Текстовая подпись. |

## Пример

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
