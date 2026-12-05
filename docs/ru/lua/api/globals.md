---
title: "Глобальные имена"
description: "Глобальные имена, которые ChilloutVR регистрирует для Lua-скриптов, включая require, вспомогательные функции, флаги контекста, объекты скрипта и игровые API."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

`LuaScriptFactory.ForLuaBehaviour` при запуске каждого скрипта регистрирует один и тот же набор глобальных имён, доступных только для чтения. В него входят `require`, `cast`, `typeof` и `IsValid`, флаги контекста `Running*`, `IsWornByMe` и `IsSpawnedByMe`, собственные объекты скрипта `gameObject`, `transform`, `BoundObjects` и `Script`, а также `Storage` и шесть объектов API. Остальное подключайте через `require(...)`.

## Модули

`require(moduleName)` возвращает объект модуля и регистрирует его типы с обёртками в интерпретаторе. При повторном вызове возвращается тот же объект.

| Имя модуля | Содержимое | Справочник |
| --- | --- | --- |
| `System` | `System.ValueType` | [Каталог привязок](./bindings#system) |
| `UnityEngine` | Основные типы Unity, математические структуры, физика, рендеринг, звук и частицы | [Привязки UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` и связанные типы | [Привязки UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | Компоненты uGUI | [Привязки UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Каталог привязок](./bindings#cvr) |
| `CVR.CCK` | Компоненты CCK и их перечисления | [Привязки CCK и RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Каталог привязок](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Привязки CCK и RCC](./bindings-cck#rcc-realistic-car-controller) |

Для любого другого имени функция вернёт `nil`. Это относится и к `CVR.Network`. Если для записи в `BoundObjects` нужен модуль, например когда вы привязали `AudioSource`, игра загрузит модуль автоматически. Для доступа к его статическим членам и конструкторам всё равно вызывайте `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Вспомогательные функции

| Функция | Описание |
| --- | --- |
| `IsValid(object) : bool` | Возвращает `false` для `nil`, уничтоженных объектов Unity и объектов API, которые больше недействительны, например если [игрок](./player-api#player) вышел. Для объектов Unity использует проверку на null, принятую в Unity. |
| `typeof(object) : string` | Полное имя типа обёрнутого значения в .NET, например `"UnityEngine.Transform"`. Возвращает `nil` для уничтоженных объектов Unity и недействительных объектов API. |
| `cast(wrapper, typeName) : value` | Создаёт для значения обёртку другого типа, например `cast(component, "UnityEngine.Collider")`. В `typeName` передайте полное имя типа. |
| `print(...)` | Записывает `print: <text>` в журнал игры и в консоль скрипта. |

## Флаги контекста

| Глобальное имя | Описание |
| --- | --- |
| `RunningOnClient` | `true`, если скрипт выполняется на клиенте. В текущей сборке всегда `true`. |
| `RunningOnServer` | `true`, если скрипт выполняется на сервере. В текущей сборке всегда `false`. |
| `RunningInAvatar` | Скрипт выполняется на аватаре. |
| `RunningInProp` | Скрипт выполняется на предмете. |
| `RunningInWorld` | Скрипт выполняется в мире. |
| `IsWornByMe` | В скрипте аватара возвращает `true` у игрока, который использует аватар, и `false` у остальных. В других скриптах возвращает `nil`. |
| `IsSpawnedByMe` | В скрипте предмета возвращает `true` у игрока, который его разместил, и `false` у остальных. В других скриптах возвращает `nil`. |

## Собственные объекты скрипта

| Глобальное имя | Описание |
| --- | --- |
| `gameObject` | GameObject, на котором находится `CVRLuaClientBehaviour` (область доступа `SELF`). |
| `transform` | Transform этого GameObject. |
| `name` | Имя компонента скрипта. |
| `Hash` | Хеш SHA-512 текста скрипта в кодировке Base64. |
| `BoundObjects` | Таблица только для чтения с объектами, заданными в Bound Objects в редакторе. Ключи таблицы совпадают с именами, которые вы указали. Подробнее ниже. |
| [`Script`](./lua-behaviour) | Компонент `CVRLuaClientBehaviour`, в котором выполняется скрипт. Пример вызова: `Script.Destroy("done")`. |
| [`Storage`](./storage) | Локальное хранилище данных этого контента. |

### Bound Objects

В запись можно добавить GameObject, компонент или другой объект Unity, например материал или текстуру. Записи без имени пропускаются с предупреждением. Значение записи будет `nil`, если ссылка пуста, указывает за пределы собственного контента скрипта (например, за пределы вашего аватара или предмета) или ведёт на объект типа, для которого нет привязок Lua. То же произойдёт, если попытаться привязать префаб в скрипте аватара или предмета. Привязывать префабы можно только в скриптах мира. Точную причину смотрите в журнале скрипта.

## Игровые API

| Глобальное имя | Описание | Пример |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Игроки в экземпляре мира. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Локальный аватар и аватар, на котором выполняется скрипт. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Текущий экземпляр мира. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Предметы в экземпляре мира. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Текущий мир. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Отладочные гизмо в игре. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Стандартная библиотека

Скриптам доступны следующие базовые модули MoonSharp: основные функции, глобальные константы, итераторы таблиц, метатаблицы, `string`, `table`, `math`, `coroutine`, `bit32` и функции времени из `os`. Функции загрузки (`load`, `loadstring`, `dofile`), функции обработки ошибок (`pcall`, `xpcall`, `error`), `io`, остальные функции `os`, а также `debug` и `json` не загружаются. Вместо стандартной функции `require` используется загрузчик модулей ChilloutVR, описанный выше.
