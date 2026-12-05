---
title: "Компонент Lua Behaviour"
description: "Члены глобального объекта Script (CVRLuaClientBehaviour). Сведения о скрипте, его остановка и удаление, чтение глобальных переменных и вызов глобальных функций другого скрипта."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

Глобальный объект `Script` представляет компонент `CVRLuaClientBehaviour`, в котором выполняется скрипт. Через него можно остановить скрипт (`Crash`, `Destroy`) и узнать, где он выполняется (`GetPath`, `GetOwnerID`, `GetObjectID`). Если у вас есть ссылка на компонент другого скрипта, можно читать его глобальные переменные и вызывать глобальные функции.

## Как получить компонент

`Script` даёт доступ к компоненту вашего скрипта. Чтобы обратиться к другому скрипту, добавьте его компонент `CVRLuaClientBehaviour` в `BoundObjects` или вызовите `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` у доступного вам GameObject. В обоих случаях доступны одни и те же члены типа.

У компонента также есть обычные члены компонентов Unity: `gameObject`, `transform`, `name`, `tag`, `enabled` (менять можно только у компонентов в собственном контенте), `isActiveAndEnabled`, `CompareTag` и семейство методов `GetComponent*`.

## Свойства

| Имя | Описание |
| --- | --- |
| `Hash : string` | Хеш SHA-512 текста скрипта в кодировке Base64. |
| `HashBytes : byte[]` | Тот же хеш в виде массива байтов. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Имя ресурса скрипта. |
| `PathArray : string[]` | Части пути к компоненту в иерархии. |
| `IsScriptInitialized : bool` | Завершилась ли инициализация скрипта. |
| `Globals : Table` | Таблица глобальных имён скрипта. |

## Методы

| Метод | Описание |
| --- | --- |
| `Crash(string message) : void` | Записывает `message` в журнал как ошибку, показывает всплывающее сообщение об ошибке, отключает компонент и освобождает интерпретатор. Компонент остаётся на GameObject. |
| `Destroy(string message) : void` | Выполняет те же действия, что и `Crash`, затем удаляет компонент. |
| `GetPath() : string` | Начинается с `/`, затем идут элементы `PathArray`, разделённые `/`. |
| `GetOwnerID() : string` | Идентификатор игрока, который использует аватар или разместил предмет. Для миров возвращает `"SYSTEM"`. |
| `GetObjectID() : string` | Идентификатор ресурса аватара, предмета или мира, которому принадлежит скрипт. |
| `CallGlobalFunction(string name, ...) : value` | Вызывает глобальную функцию `name` с любым числом аргументов и возвращает её результат. Вызов обработчика события (`Start`, `Update`, `OnTriggerEnter` и других) приводит к ошибке. |
| `GetGlobalBoolean(string name) : bool?` | Значение глобальной переменной в виде логического значения. Если скрипт не выполняется, возвращает `nil`. |
| `GetGlobalNumber(string name) : number?` | Значение глобальной переменной в виде числа. |
| `GetGlobalString(string name) : string?` | Значение глобальной переменной в виде строки. |
| `GetGlobalTable(string name) : table?` | Глобальная таблица, доступная только для чтения. |

Так можно обращаться только к глобальным именам. Объявляйте внутренние функции и переменные через `local`, чтобы другой скрипт не мог их вызвать или прочитать. Подробнее об этом на странице [«Безопасность»](../security#rule-1-scope).

## Пример

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    BoundObjects.OtherScript.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```
