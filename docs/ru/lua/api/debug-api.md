---
title: "DebugAPI"
description: "Отрисовка отладочных линий, стрелок, фигур, коллайдеров, мешей и текста в обработчике OnDrawRuntimeGizmos через DebugAPI.RuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` отображает в игре линии, сферы, текст и другие отладочные гизмо, по которым можно проследить работу скрипта. Вызывайте методы отрисовки только внутри функции `OnDrawRuntimeGizmos()`. Для просмотра разрешите отрисовку гизмо в экспериментальных настройках игры и включите категорию Lua.

## Условия отрисовки гизмо [#when-gizmos-are-drawn]

Если в скрипте определена глобальная функция `OnDrawRuntimeGizmos()`, компонент регистрирует отладочное гизмо на всё время, пока он включён. Игра вызывает эту функцию при отрисовке гизмо, а рисует их только у игроков, которые включили экспериментальные гизмо и категорию Lua. Остальные игроки гизмо не увидят, поэтому игровой процесс должен работать и без них.

Если вызвать метод отрисовки вне `OnDrawRuntimeGizmos()`, возникнет ошибка.

## DebugAPI [#debugapi]

| Свойство | Описание |
| --- | --- |
| `RuntimeGizmos` | Объект с методами отрисовки гизмо, описанными ниже. |

## RuntimeGizmos [#runtimegizmos]

### Свойства [#properties]

| Имя | Описание |
| --- | --- |
| `Color : Color` | Цвет по умолчанию, если при отрисовке цвет не указан. |
| `Opacity : float` | Непрозрачность по умолчанию, если при отрисовке она не указана. |

### Методы [#methods]

У каждого метода есть ещё две перегрузки, которые принимают в конце списка аргументов либо `Color`, либо `Color` и `opacity`.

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

## Пример [#example]

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
