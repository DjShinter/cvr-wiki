---
title: "Разработка Lua-скриптов с помощью ИИ"
description: "Системная инструкция и справочные страницы для Claude, Gemini, ChatGPT и локальных моделей, а также проверка вызовов API ChilloutVR перед публикацией скрипта."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Языковые модели по умолчанию пишут на стандартном Lua. Если модель не знакома с API ChilloutVR, она может предложить вымышленные вызовы или воспользоваться недоступными функциями вроде `io.open`, `socket.http` и `os.execute`. Чтобы скрипт использовал доступный API, добавьте приведённые ниже ограничения в системную инструкцию, укажите модели справочные страницы и перед публикацией сверьте каждый вызов с [каталогом привязок](/lua/api/bindings/).

## Системная инструкция [#system-prompt]

Добавьте этот блок в системную инструкцию проекта Claude, в Gem в Gemini, в пользовательские инструкции ChatGPT или в строку `SYSTEM` файла Modelfile для Ollama. Это минимальный набор сведений, который помогает предотвратить большинство случаев, когда модель приписывает API несуществующие возможности.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. Only these standard libraries exist: basic functions (print, type, pairs,
   tostring, select, ...), string, table, math, coroutine, bit32, metatables
   and os time functions (os.time, os.clock, os.date). There is NO io, NO
   os.execute, NO debug, NO load/loadstring/dofile, NO pcall/xpcall/error.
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
5. Entry points are global functions with Unity names (Start, Update,
   FixedUpdate, LateUpdate, OnTriggerEnter, ...) and CVR events
   (OnPlayerJoined, OnPlayerLeft, OnLocalPlayerAvatarLoaded,
   OnRemotePlayerAvatarLoaded, OnInstanceConnected, OnSpawnableCreated, ...).
6. Every wrapped member is gated by Environment x Object x Owner x Scope.
   Writes usually require the target to be inside the script's own content.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## Справочные страницы для модели [#pages-to-give-the-model]

Попросите модель прочитать перечисленные страницы или вставьте их содержимое в диалог.

| Страница | Что модель из неё узнает |
| --- | --- |
| `/lua/api/bindings/` и страницы модулей по ссылкам | Какие типы доступны из Lua и какой модуль подключить через `require()`. |
| `/lua/api/context-and-permissions/` | Как проверяется доступ. Без этих правил модель может написать вызовы, которые вызовут исключение во время выполнения. |
| `/lua/api/globals/` | Какие глобальные имена есть в скрипте. |
| `/lua/api/events/` | Имена обработчиков событий и их аргументы. |
| `/lua/api/storage/` | Как сохранять данные между сеансами без обращения к `io.open`. |
| `/lua/security/` | Как обращаться с секретами. Дайте модели эту страницу, если она предлагает «зашифровать» пароль, записанный прямо в коде. |
| `/lua/examples/` и `/lua/recipes/` | Готовые решения типовых задач. |

Если инструмент умеет открывать веб-страницы, как Claude с веб-доступом, Gemini с подключённым поиском или ChatGPT с просмотром веб-страниц, попросите модель открыть указанные страницы и взять сведения об API из справочника, чтобы ответ не зависел от обучающих данных.

## Настройка инструментов [#tool-notes]

| Инструмент | Как им пользоваться |
| --- | --- |
| Claude | Добавьте блок в инструкции проекта. Попросите открыть справочные страницы по ссылкам перед написанием кода и оставлять комментарии только там, где причина решения неочевидна. |
| Gemini | Добавьте блок в Gem. Gemini быстрее возвращается к стандартному Lua, поэтому в длинных диалогах напоминайте модели об ограничениях. |
| ChatGPT | Используйте пользовательские инструкции или проект. Модели с рассуждением лучше справляются, когда вы сначала просите перечислить привязки, которые они собираются использовать. |
| Локальные модели | Пишите инструкции в Modelfile короткими и однозначными фразами. Небольшие модели склонны выдумывать API. Помогает запрос в два этапа: сначала план, затем код. |

## Шаблон пользовательского запроса [#request-template]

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

Попросите модель сначала перечислить модули и события, которые она собирается использовать, и дождаться подтверждения. На этом этапе можно обнаружить большинство выдуманных обращений к API ещё до написания кода.

## Типичные ошибки [#common-mistakes]

| Ошибка | Что происходит |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Эти модули не загружаются, потому что Lua в ChilloutVR не поддерживает работу с сетью. |
| `io.open`, `os.execute` | Эти функции недоступны. Сохраняйте данные через `Storage`, а время получайте через `UnityEngine.Time` или `os.time()`. |
| `pcall` / `error` | Библиотека обработки ошибок не загружается. Проверяйте значения перед вызовом, например через `IsValid`. |
| `debug.*`, `load`, `loadstring` | Эти имена недоступны. |
| Глобальные имена с неверным регистром или выдуманные имена (`players`, `boundObjects`, `PublicBin`) | Доступные имена перечислены на странице [«Глобальные имена»](/lua/api/globals/). |
| Долгие корутины для отсчёта времени | Скрипт работает по событиям, поэтому таймеры удобнее обновлять в `Update()`. |
| Подмена поведения привязанных типов | Объекты Unity и CVR доступны как userdata, и вызов `setmetatable` для них завершится ошибкой. |

## Проверка перед публикацией [#checklist-before-you-ship]

1. Убедитесь, что каждый вызов `require(...)` загружает один из восьми доступных модулей.
2. Сверьте каждый вызов метода с каталогом привязок. Отправьте модели скрипт вместе со страницей каталога и попросите отметить вызовы, которые ей не удастся найти.
3. Проверьте, что на верхнем уровне скрипта есть только объявления и определения обработчиков событий.
4. Убедитесь, что секреты не записаны в коде (см. [«Безопасность»](/lua/security/)).
5. Убедитесь, что скрипт проверяет `IsWornByMe` или `IsSpawnedByMe`, прежде чем выполнить вызов, доступный только владельцу.
6. Убедитесь, что скрипт записывает данные только по предусмотренным ключам, поскольку данные в закрытом хранилище сохраняются между сеансами.

## Что делать, если модель не справляется с задачей? [#when-the-model-is-stuck]

Укажите точное имя класса-обёртки из каталога привязок, например `_LUAINSTANCE_ScriptedCamera`. По имени класса модели гораздо проще найти нужные сведения, чем по одному описанию.

Прежде чем модель приступит к написанию скрипта, попросите её объяснить, как проверить его работу в игре. Если это тоже не поможет, попробуйте другую модель, поскольку у разных моделей свои слабые места.

## См. также [#see-also]

[Начало работы с Lua](/lua/getting-started/), [справочник API](/lua/api/), [контекст и разрешения](/lua/api/context-and-permissions/) и [рекомендации по безопасности](/lua/security/).
