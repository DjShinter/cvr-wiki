---
title: "API компонента CVR Lua Client Behaviour"
description: "Свойства и методы Script (CVRLuaClientBehaviour) для идентификации, остановки и удаления скрипта, а также для доступа к глобальным переменным и функциям другого скрипта."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

Глобальный объект `Script` даёт доступ к самому компоненту `CVRLuaClientBehaviour`, в котором выполняется скрипт. Через этот объект можно остановить скрипт (`Crash`, `Destroy`) или узнать, где он выполняется (`GetPath`, `GetOwnerID`, `GetObjectID`). По ссылке на компонент другого скрипта можно читать его глобальные переменные и вызывать глобальные функции.

## Доступ к компоненту скрипта [#getting-a-behaviour]

Имя `Script` относится к компоненту текущего скрипта. Для доступа к другому скрипту привяжите его компонент `CVRLuaClientBehaviour` через `BoundObjects` или найдите его вызовом `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` на доступном игровом объекте. Оба способа дают доступ к одним и тем же свойствам и методам.

Из стандартных свойств и методов Unity у компонента скрипта доступны `gameObject`, `transform`, `name`, `tag`, `enabled` (доступно для записи только у компонентов в собственном контенте вызывающего скрипта), `isActiveAndEnabled`, `CompareTag` и семейство `GetComponent*`.

## Свойства [#properties]

| Имя | Описание |
| --- | --- |
| `Hash : string` | Хеш SHA-512 текста скрипта в кодировке Base64. |
| `HashBytes : byte[]` | Тот же хеш в виде массива байтов. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Имя ресурса скрипта. |
| `PathArray : string[]` | Части пути к компоненту в иерархии. |
| `IsScriptInitialized : bool` | Завершилась ли инициализация скрипта. |
| `Globals : Table` | Таблица глобальных имён скрипта. |

## Методы [#methods]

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

Такой доступ распространяется только на глобальные имена. Объявляйте внутренние функции и переменные с помощью `local`, чтобы другие скрипты не могли вызывать эти функции и читать переменные. Это основной способ ограничить доступ к внутренним данным скрипта. Подробнее об области видимости см. в разделе о [безопасности](../security#rule-1-scope).

## Пример [#example]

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
