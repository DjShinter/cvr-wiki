---
title: "Разработка Lua-скриптов с помощью ИИ"
description: "Системная инструкция, справочные страницы и проверка перед публикацией скрипта, которые помогают Claude, Gemini, ChatGPT и локальным моделям пользоваться реальным API Lua в ChilloutVR."
tags: [lua, ai, workflow]
sourceHash: "08177fa872e5"
---

Языковые модели по умолчанию пишут на стандартном Lua. Если модель не знает API ChilloutVR, она выдумывает собственный API и обращается, например, к `io.open`, `socket.http` или `os.execute`. Чтобы удерживать модель в рамках доступного API, добавьте приведённый ниже блок ограничений в системную инструкцию, укажите модели справочные страницы и перед публикацией сверяйте каждый вызов с [каталогом привязок](/lua/api/bindings/).

## Системная инструкция [#system-prompt]

Вставьте следующий блок в системную инструкцию используемого инструмента. Это может быть проект Claude, Gem в Gemini, пользовательские инструкции ChatGPT или строка `SYSTEM` файла Modelfile для Ollama. В блоке собран минимальный контекст, который позволяет избежать большинства вымышленных возможностей API.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. The interpreter follows Lua 5.2. Only these standard libraries exist:
   basic functions (print, type, pairs, tostring, select, error, assert,
   ...), string, table, math, coroutine, bit32, metatables and os time
   functions (os.time, os.clock, os.date). There is NO io, NO os.execute,
   NO debug, NO load/loadstring/dofile and NO pcall/xpcall: errors cannot
   be caught. An error inside an event stops the script for good, and an
   error in top-level code skips the rest of the file. There are no // or
   bitwise operators; use math.floor and bit32.
2. require() only loads these modules: "System", "UnityEngine",
   "UnityEngine.AI", "UnityEngine.UI", "CVR", "CVR.CCK", "TextMeshPro", "RCC".
   Anything else returns nil.
3. Globals that exist without require: PlayerAPI, AvatarAPI, InstancesAPI,
   SpawnableAPI, WorldAPI, DebugAPI, Storage, BoundObjects, Script,
   gameObject, transform, name, Hash, IsValid, cast, typeof, RunningOnClient,
   RunningOnServer, RunningInAvatar, RunningInProp, RunningInWorld,
   IsWornByMe (avatars only), IsSpawnedByMe (props only).
4. The script is client-side. Every player runs their own copy. There is no
   Lua networking API; do not invent one.
5. Entry points are global functions defined at the top level of the
   file, with Unity names (Start, Update, FixedUpdate, LateUpdate,
   OnTriggerEnter, ...) and CVR events (OnPlayerJoined, OnPlayerLeft,
   OnLocalPlayerAvatarLoaded, OnRemotePlayerAvatarLoaded,
   OnInstanceConnected, OnSpawnableCreated, ...). Each call has a 1 second
   limit; never loop for long in one frame.
   A script that handles events with Unity arguments (collisions,
   triggers) must load UnityEngine = require("UnityEngine") first.
6. A script can read almost anything but can only change objects inside
   its own avatar, prop or world. Some calls only work for the content's
   owner (IsWornByMe / IsSpawnedByMe) or only in worlds. A denied call
   raises an error and stops the script, so check before calling.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## Справочные страницы для модели [#pages-to-give-the-model]

Попросите модель получить содержимое следующих страниц или вставьте его в диалог вручную.

| Страница | Сведения для модели |
| --- | --- |
| `/lua/api/bindings/` и страницы модулей по ссылкам | Все доступные из Lua типы с указанием модуля для `require()` и часто используемых членов типов. |
| `/lua/api/context-and-permissions/` | Что скрипт может изменять и кто его выполняет. Без этих сведений модель пишет вызовы, которые завершаются ошибкой во время выполнения и останавливают скрипт. |
| `/lua/api/globals/` | Реальные глобальные имена. |
| `/lua/api/events/` | Имена функций событий и их аргументы. |
| `/lua/api/storage/` | Сохранение данных, чтобы модель не обращалась к `io.open`. |
| `/lua/security/` | Эту страницу стоит передать модели, если она пытается «зашифровать» пароль, записанный прямо в коде. |
| `/lua/examples/` и `/lua/recipes/` | Примеры готовых решений. |

Если инструмент поддерживает доступ к веб-страницам (Claude с возможностью открывать страницы, Gemini с опорой на сведения из поиска или ChatGPT с веб-доступом), попросите его открыть указанные URL и не ограничиваться сведениями, полученными при обучении.

## Настройка инструментов [#tool-notes]

| Инструмент | Рекомендации |
| --- | --- |
| Claude | Добавьте блок в инструкции проекта. Попросите модель открыть справочные страницы по указанным URL перед написанием кода и добавлять комментарии только там, где причина решения неочевидна. |
| Gemini | Используйте Gem для блока ограничений. Gemini быстрее возвращается к стандартному Lua, поэтому в долгих диалогах повторяйте ограничения. |
| ChatGPT | Используйте пользовательские инструкции или проект. Модели с рассуждением хорошо справляются с задачей, если сначала попросить их перечислить привязки, которые они намерены использовать. |
| Локальные модели | Сформулируйте ограничения в Modelfile кратко и однозначно. Небольшие модели склонны выдумывать API, поэтому помогает инструкция в два этапа, сначала составить план, затем написать код. |

## Шаблон запроса [#request-template]

```text
Goal: <one sentence, for example "a button that teleports the local player to a spot when clicked">

Required behaviour:
- <bullet 1>
- <bullet 2>

Constraints:
- Runs as a CVRLuaClientBehaviour on a <world | avatar | prop>.
- Uses only the bindings listed on /lua/api/bindings/.

Output:
- One Lua file.

Before writing, list the modules you will require() and the events you will
define, and wait for me to confirm.
```

Если попросить модель сначала перечислить используемые модули и события, а затем дождаться подтверждения, большинство вымышленных обращений к API можно обнаружить ещё до написания кода.

## Типичные ошибки [#common-mistakes]

| Ошибка | Что происходит на самом деле |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Ни один из этих модулей не загружается, поскольку в Lua нет сетевого API. |
| `io.open`, `os.execute` | Недоступны. Для сохранения данных используйте `Storage`, для получения времени используйте `UnityEngine.Time` или `os.time()`. |
| `pcall` / `xpcall` | Недоступны. Функции `error` и `assert` существуют, но их ошибки невозможно перехватить, поэтому они останавливают скрипт. Проверяйте значения перед вызовом, например с помощью `IsValid`. |
| `debug.*`, `load`, `loadstring` | Недоступны. |
| Глобальные имена со строчной буквы или вымышленные имена (`players`, `boundObjects`, `PublicBin`) | Реальные имена перечислены на странице [«Глобальные имена»](/lua/api/globals/). |
| Длительные циклы или корутины для отсчёта времени | Каждый вызов события ограничен 1 секундой. При превышении этого времени скрипт останавливается. Отсчитывайте время в `Update()` с помощью `UnityEngine.Time.deltaTime`. |
| Подмена поведения объектов Unity или игры | Эти объекты имеют тип userdata, а `setmetatable` работает только с таблицами. |

## Проверка перед публикацией [#checklist-before-you-ship]

1. Убедитесь, что каждый вызов `require(...)` загружает один из восьми доступных модулей.
2. Проверьте, что каждый используемый скриптом тип есть на страницах справочника привязок, а все члены типов, которые там не удалось найти, проверены в игре. На этих страницах перечислены часто используемые члены типов. Обращение к несуществующему члену вызывает ошибку, которая отображается в консоли Lua.
3. Убедитесь, что на верхнем уровне скрипта выполняются только объявления и определения функций событий, причём каждая функция события определяется там как глобальная.
4. Убедитесь, что секреты не записаны прямо в коде (см. [«Безопасность»](/lua/security/)).
5. Проверьте, что вызовам, доступным только владельцу, предшествует проверка `IsWornByMe` или `IsSpawnedByMe`.
6. Убедитесь, что скрипт записывает данные только по предусмотренным ключам хранилища, поскольку данные в закрытом хранилище сохраняются между сеансами.

## Что делать, если модель не справляется с задачей? [#when-the-model-is-stuck]

Укажите точные имена типов и членов из справочника привязок, например `UnityEngine.Camera` со свойством `fieldOfView` или `Player.TeleportPlayerTo` со списком аргументов. Реальное имя помогает модели гораздо лучше, чем описание.

Прежде чем модель напишет скрипт, попросите её объяснить, как проверить его работу в игре. Если и это не поможет, попробуйте другую модель, поскольку разные модели допускают разные ошибки.

## См. также [#see-also]

[Начало работы с Lua](/lua/getting-started/), [справочник API](/lua/api/), [контекст и разрешения](/lua/api/context-and-permissions/) и [рекомендации по безопасности](/lua/security/).
