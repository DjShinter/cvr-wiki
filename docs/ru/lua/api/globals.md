---
title: "Глобальные имена"
description: "Глобальные имена, доступные каждому скрипту Lua в ChilloutVR, включая require, вспомогательные функции, флаги контекста, объекты скрипта и игровые API."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

При запуске каждого скрипта `LuaScriptFactory.ForLuaBehaviour` регистрирует один и тот же набор глобальных имён, доступных только для чтения. В него входят функции `require`, `cast`, `typeof` и `IsValid`, флаги контекста `Running*`, `IsWornByMe` и `IsSpawnedByMe`, собственные объекты скрипта `gameObject`, `transform`, `BoundObjects` и `Script`, а также `Storage` и шесть объектов API. Всё остальное скрипт получает через `require(...)`.

## Модули [#modules]

При первом вызове `require(moduleName)` интерпретатор регистрирует типы модуля, для которых есть обёртки, а функция возвращает объект этого модуля. Повторный вызов возвращает тот же объект.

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

Функция возвращает `nil` для любого имени за пределами таблицы, в том числе для `CVR.Network`. Игра сама загружает модуль, если он нужен записи в `BoundObjects`, например для привязанного компонента `AudioSource`. Чтобы обратиться к статическим членам или конструкторам этого модуля, всё равно вызовите `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Вспомогательные функции [#helper-functions]

| Функция | Описание |
| --- | --- |
| `IsValid(object) : bool` | Возвращает `false` для `nil`, уничтоженных объектов Unity и объектов API, которые больше недействительны, например если [игрок](./player-api#player) вышел. Для объектов Unity использует проверку на null, принятую в Unity. |
| `typeof(object) : string` | Полное имя типа обёрнутого значения в .NET, например `"UnityEngine.Transform"`. Возвращает `nil` для уничтоженных объектов Unity и недействительных объектов API. |
| `cast(wrapper, typeName) : value` | Создаёт для значения обёртку другого типа, например `cast(component, "UnityEngine.Collider")`. В `typeName` передайте полное имя типа. |
| `print(...)` | Записывает `print: <text>` в журнал игры и в консоль скрипта. |

## Флаги контекста [#context-flags]

| Глобальное имя | Описание |
| --- | --- |
| `RunningOnClient` | `true`, если скрипт выполняется на клиенте. В текущей сборке всегда `true`. |
| `RunningOnServer` | `true`, если скрипт выполняется на сервере. В текущей сборке всегда `false`. |
| `RunningInAvatar` | Скрипт выполняется на аватаре. |
| `RunningInProp` | Скрипт выполняется на предмете. |
| `RunningInWorld` | Скрипт выполняется в мире. |
| `IsWornByMe` | В скрипте аватара возвращает `true` у игрока, который использует аватар, и `false` у остальных. В других скриптах возвращает `nil`. |
| `IsSpawnedByMe` | В скрипте предмета возвращает `true` у игрока, который его разместил, и `false` у остальных. В других скриптах возвращает `nil`. |

## Собственные объекты скрипта [#the-scripts-own-objects]

| Глобальное имя | Описание |
| --- | --- |
| `gameObject` | GameObject, на котором находится `CVRLuaClientBehaviour` (область доступа `SELF`). |
| `transform` | Transform этого GameObject. |
| `name` | Имя компонента скрипта. |
| `Hash` | Хеш SHA-512 текста скрипта в кодировке Base64. |
| `BoundObjects` | Таблица только для чтения с объектами, заданными в Bound Objects в редакторе. Ключи таблицы совпадают с именами, которые вы указали. Подробнее ниже. |
| [`Script`](./lua-behaviour) | Компонент `CVRLuaClientBehaviour`, в котором выполняется скрипт. Пример вызова: `Script.Destroy("done")`. |
| [`Storage`](./storage) | Локальное хранилище данных этого контента. |

### Bound Objects [#bound-objects]

В списке Bound Objects можно указать игровой объект, компонент или другой объект Unity, например материал или текстуру. Если у записи нет имени, игра пропускает её и выдаёт предупреждение. Запись получает значение `nil`, если ссылка пуста или указывает за пределы собственного контента скрипта, например за пределы аватара или предмета, на котором он выполняется. То же значение возвращается, если у типа объекта нет привязок Lua или скрипт аватара либо предмета ссылается на префаб. Привязывать префабы можно только в скриптах мира. Какой из четырёх случаев произошёл, указано в журнале скрипта.

## Игровые API [#game-apis]

| Глобальное имя | Описание | Пример |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Игроки в экземпляре мира. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Локальный аватар и аватар, на котором выполняется скрипт. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Текущий экземпляр мира. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Предметы в экземпляре мира. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Текущий мир. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Отладочные гизмо в игре. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Стандартная библиотека [#standard-library]

Из базовых модулей MoonSharp скриптам доступны основные функции и глобальные константы, итераторы таблиц и метатаблицы, модули `string`, `table`, `math`, `coroutine`, `bit32` и функции для работы со временем из `os`. Игра оставляет недоступными функции загрузки кода (`load`, `loadstring`, `dofile`), функции обработки ошибок (`pcall`, `xpcall`, `error`), модуль `io`, остальные функции `os`, модули `debug` и `json`. Стандартную функцию `require` заменяет описанный выше загрузчик модулей ChilloutVR.
