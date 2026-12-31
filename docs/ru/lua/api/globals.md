---
title: "Глобальные имена"
description: "Глобальные имена, доступные при запуске скрипта Lua в ChilloutVR: require, вспомогательные функции, флаги контекста, объекты скрипта, Bound Objects, игровые API и стандартная библиотека."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "abab6e93d630"
---

При запуске каждый скрипт получает один и тот же набор глобальных имён: `require`, вспомогательные функции `cast`, `typeof` и `IsValid`, флаги, указывающие, где выполняется скрипт, собственные объекты скрипта `gameObject`, `transform`, `BoundObjects` и `Script`, локальное хранилище `Storage` и шесть объектов игровых API. Не используйте эти имена для собственных переменных. Всё остальное доступно через `require(...)`.

## Модули [#modules]

Функция `require(moduleName)` загружает модуль и возвращает его. При повторном вызове возвращается тот же модуль.

| Имя модуля | Содержимое | Справочник |
| --- | --- | --- |
| `System` | `System.ValueType` | [Каталог привязок](./bindings#system) |
| `UnityEngine` | Основные типы Unity, математические структуры, физика, рендеринг, звук, частицы | [Привязки UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` и связанные типы | [Привязки UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | Компоненты uGUI | [Привязки UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `CVRLayers`, `CVRContentType`, `CVRHand`, `ControllerRay` | [Каталог привязок](./bindings#cvr) |
| `CVR.CCK` | Компоненты CCK и их перечисления | [Привязки CCK и RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Каталог привязок](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Привязки CCK и RCC](./bindings-cck#rcc-realistic-car-controller) |

Для любого другого имени функция возвращает `nil`, в том числе для `CVR.Network` и любой незагруженной стандартной библиотеки Lua. Если для записи в `BoundObjects` нужен какой-либо модуль (например, для привязанного компонента `AudioSource`), игра загружает его автоматически. Для доступа к статическим членам, перечислениям и конструкторам этого модуля всё равно требуется `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Вспомогательные функции [#helper-functions]

| Функция | Описание |
| --- | --- |
| `IsValid(object) : bool` | Возвращает `false` для `nil`, уничтоженных объектов Unity и объектов API, которые больше недействительны (например, для [игрока](./player-api#player), покинувшего экземпляр мира). Используйте эту функцию перед обращением к ранее сохранённому объекту. |
| `typeof(object) : string` | Полное имя типа значения, например `"UnityEngine.Transform"`. Для уничтоженных объектов Unity и недействительных объектов API возвращает `nil`. |
| `cast(object, typeName) : value` | Возвращает тот же объект, приведённый к другому типу, например `cast(component, "UnityEngine.Collider")`. В `typeName` указывается полное имя типа. |
| `print(...)` | Записывает `print: <text>` в журнал скрипта (см. ниже). Переносы строк и прочие управляющие символы удаляются, поэтому каждый вызов `print` занимает одну строку. |
| `error(message)`, `assert(value, message)` | Вызывают ошибку Lua. Скрипты не могут перехватывать ошибки, поэтому ошибка в обработчике события останавливает скрипт. Подробнее на странице [События](./events#when-something-goes-wrong). |

Сообщения `print`, предупреждения игры и ошибки скрипта поступают в два места: в журнал игры `Player.log`, где каждая строка начинается с `[Lua]`, пути к объекту со скриптом и имени этого объекта, и в консоль Lua в главном меню игры, где все выполняемые скрипты перечислены по именам ресурсов скриптов. На странице [Журналы игры](/logs/) описано, где найти `Player.log`.

## Флаги контекста [#context-flags]

| Глобальное имя | Описание |
| --- | --- |
| `RunningOnClient` | `true` при выполнении скрипта на клиенте. В текущей версии игры всегда `true`. |
| `RunningOnServer` | `true` при выполнении скрипта на сервере. В текущей версии игры всегда `false`. |
| `RunningInAvatar` | Скрипт находится на аватаре. |
| `RunningInProp` | Скрипт находится на предмете. |
| `RunningInWorld` | Скрипт находится в мире. |
| `IsWornByMe` | На аватарах имеет значение `true` у игрока, использующего аватар, и `false` у всех остальных. Вне аватаров значение равно `nil`. |
| `IsSpawnedByMe` | На предметах имеет значение `true` у игрока, разместившего предмет, и `false` у всех остальных. Вне предметов значение равно `nil`. |

При включённом переключателе запуска компонента (по умолчанию) скрипт аватара или предмета выполняется только у игрока, использующего аватар или разместившего предмет. Поэтому `IsWornByMe` и `IsSpawnedByMe` в соответствующих скриптах всегда равны `true`. Эти флаги становятся полезны при отключении переключателя. Его работа описана на странице [Контекст и разрешения](./context-and-permissions#which-players-run-your-script).

## Собственные объекты скрипта [#the-scripts-own-objects]

| Глобальное имя | Описание |
| --- | --- |
| `gameObject` | GameObject, на котором находится компонент `CVR Lua ClientBehaviour`. Он входит в собственный контент скрипта, поэтому скрипт может его изменять. |
| `transform` | Transform этого GameObject. |
| `name` | Имя GameObject. |
| `Hash` | Хеш SHA-512 текста скрипта в кодировке Base64. |
| `BoundObjects` | Таблица только для чтения с объектами, заданными в списке Bound Objects компонента. Ключи соответствуют указанным в списке именам. Подробнее ниже. |
| [`Script`](./lua-behaviour) | Компонент `CVRLuaClientBehaviour`, в котором выполняется скрипт. Например, `Script.Destroy("done")`. |
| [`Storage`](./storage) | Локальное хранилище данных этого контента. |

### Bound Objects [#bound-objects]

Через список Bound Objects скрипт получает доступ к другим объектам собственного контента. В компоненте нажмите Add Bound Object, введите имя в левом столбце и перетащите объект в правый. Кнопка C рядом с GameObject позволяет выбрать один из его компонентов вместо самого GameObject. В скрипте запись доступна как `BoundObjects.<name>`.

Запись может содержать GameObject, компонент или другой объект Unity, например материал, текстуру или аудиоклип. Привязанный компонент передаётся со своим типом. Для обращения к членам компонента рендеринга привяжите сам `MeshRenderer`. Если у двух записей одинаковое имя, используется последняя.

В некоторых случаях запись получает значение `nil`. Причина указывается в журнале скрипта.

| Случай | Запись в журнале |
| --- | --- |
| Имя пустое или состоит только из пробелов. | Запись пропускается с предупреждением. |
| Ссылка пуста. | `Found a null reference assigned to BoundObjects.<name>` |
| GameObject или компонент находится за пределами аватара или предмета скрипта. | `You're probably trying to access something you shouldn't, like a prefab, or something outside of your avatar or prop.` |
| Это префаб, а скрипт находится вне мира. | Привязывать префабы могут только скрипты миров. В журнале игры указывается, какой префаб пропущен. |
| Тип объекта не поддерживается в Lua. | `There are currently no bindings for <type>.` |

Перед использованием записи проверьте её, например `if not BoundObjects.Door then return end`, чтобы отсутствие привязки не приводило к ошибке и остановке скрипта.

## Игровые API [#game-apis]

| Глобальное имя | Описание | Пример |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Игроки в экземпляре мира. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Локальный аватар и аватар, которому принадлежит скрипт. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Текущий экземпляр мира. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Предметы в экземпляре мира. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Текущий мир. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Отладочные гизмо в игре. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Стандартная библиотека [#standard-library]

Скрипты выполняются в MoonSharp, интерпретаторе Lua 5.2, в котором доступна часть стандартной библиотеки.

| Доступные средства | Функции |
| --- | --- |
| Основные функции | `print`, `type`, `tostring`, `tonumber`, `select`, `assert`, `error`, `collectgarbage`, `ipairs`, `pairs`, `next`, `unpack`, `pack` |
| Метатаблицы | `setmetatable`, `getmetatable`, `rawget`, `rawset`, `rawequal`, `rawlen` |
| Библиотеки | `string`, `table`, `math`, `coroutine`, `bit32` |
| Время | `os.time`, `os.clock`, `os.date`, `os.difftime` |
| Константы | `_G`, `_VERSION` |

Недоступны `pcall` и `xpcall`, функции загрузки кода (`load`, `loadstring`, `loadfile`, `dofile`), `io`, остальные функции `os`, `debug` и `json`. Стандартную функцию `require` заменяет описанный выше загрузчик модулей. Без `pcall` перехватить ошибку нельзя, поэтому перед использованием значений проверяйте их через `IsValid` или на равенство `nil`.
