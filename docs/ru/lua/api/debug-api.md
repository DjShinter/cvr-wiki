---
title: "DebugAPI"
description: "Глобальный объект DebugAPI и отрисовка линий, стрелок, фигур, коллайдеров, мешей и текста через RuntimeGizmos в обработчике события OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "384fd560a15c"
---

Объект `DebugAPI.RuntimeGizmos` отрисовывает в запущенной игре линии, сферы, текст и другие отладочные фигуры. С их помощью можно увидеть, как работает скрипт: куда направлен проверочный луч, какого размера триггер и какую цель выбрал скрипт. Вызывайте методы отрисовки только внутри функции `OnDrawRuntimeGizmos()` и включите экспериментальные гизмо в игре, чтобы их увидеть.

## Условия отрисовки гизмо [#when-gizmos-are-drawn]

Определите глобальную функцию `OnDrawRuntimeGizmos()` на верхнем уровне скрипта. Пока компонент включён, игра вызывает её при каждой отрисовке гизмо. Как и для любого события, время выполнения ограничено одной секундой. Игра отрисовывает гизмо только у тех игроков, которые включили экспериментальные гизмо в настройках (по умолчанию выключены) и не отключили категорию гизмо Lua (по умолчанию включена). Остальные игроки их вообще не видят, поэтому игровой процесс должен работать и без гизмо.

Вызов метода отрисовки в любом другом месте, например в `Update`, вызывает ошибку `Invalid attempt to use RuntimeGizmos outside of the designated gizmos callback context.` и останавливает скрипт.

## DebugAPI [#debugapi]

| Свойство | Описание |
| --- | --- |
| `RuntimeGizmos` | Объект для отрисовки гизмо, описанный ниже. |

## RuntimeGizmos [#runtimegizmos]

### Свойства [#properties]

| Имя | Описание |
| --- | --- |
| `Color : Color` | Цвет по умолчанию для вызовов отрисовки без указания цвета. |
| `Opacity : float` | Непрозрачность по умолчанию для вызовов отрисовки без указания непрозрачности. |

### Методы [#methods]

У каждого метода есть две дополнительные перегрузки, которые принимают последними аргументами либо `Color`, либо `Color` и `opacity`.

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
