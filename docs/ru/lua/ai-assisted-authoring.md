---
title: "Написание скриптов с помощью ИИ"
description: "Как писать скрипты на Lua для ChilloutVR с помощью Claude, Gemini, ChatGPT или локальных моделей, используя системную инструкцию, справочник и список проверок перед публикацией."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

По умолчанию языковые модели пишут на стандартном Lua. Если модель не знает API ChilloutVR, она может выдумать его или предложить вызовы вроде `io.open`, `socket.http` или `os.execute`. Добавьте в системную инструкцию блок ограничений ниже, дайте модели ссылки на справочные страницы и перед публикацией сверьте каждый вызов с [каталогом привязок](/lua/api/bindings/).

## Системная инструкция

Вставьте блок ниже туда, где ваш инструмент хранит системные инструкции. Это может быть проект Claude, Gem в Gemini, пользовательские инструкции ChatGPT или строка `SYSTEM` в Modelfile для Ollama. Этого контекста обычно хватает, чтобы модель перестала выдумывать возможности API.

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

## Какие страницы дать модели

Попросите модель открыть эти страницы или сами вставьте их текст в диалог.

| Страница | Что модель из неё узнает |
| --- | --- |
| `/lua/api/bindings/` и страницы модулей по ссылкам | Какие типы доступны из Lua и какой модуль подключить через `require()`. |
| `/lua/api/context-and-permissions/` | Как проверяется доступ. Без этих правил модель может написать вызовы, которые вызовут исключение во время выполнения. |
| `/lua/api/globals/` | Какие глобальные имена есть в скрипте. |
| `/lua/api/events/` | Имена обработчиков событий и их аргументы. |
| `/lua/api/storage/` | Как сохранять данные между сеансами без обращения к `io.open`. |
| `/lua/security/` | Как обращаться с секретами. Дайте модели эту страницу, если она предлагает «зашифровать» пароль, записанный прямо в коде. |
| `/lua/examples/` и `/lua/recipes/` | Готовые решения типовых задач. |

Если инструмент умеет читать веб-страницы (Claude с веб-доступом, Gemini с подключённым поиском или ChatGPT с просмотром веб-страниц), попросите его открыть эти URL и опираться на справочник.

## Особенности инструментов

| Инструмент | Как им пользоваться |
| --- | --- |
| Claude | Добавьте блок в инструкции проекта. Попросите открыть справочные страницы по ссылкам перед написанием кода и оставлять комментарии только там, где причина решения неочевидна. |
| Gemini | Добавьте блок в Gem. Gemini быстрее возвращается к стандартному Lua, поэтому в длинных диалогах напоминайте модели об ограничениях. |
| ChatGPT | Используйте пользовательские инструкции или проект. Модели с рассуждением лучше справляются, когда вы сначала просите перечислить привязки, которые они собираются использовать. |
| Локальные модели | Пишите инструкции в Modelfile короткими и однозначными фразами. Небольшие модели склонны выдумывать API. Помогает запрос в два этапа: сначала план, затем код. |

## Шаблон запроса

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

Попросите модель сначала перечислить модули и события и дождаться вашего подтверждения. Так вы заметите большинство выдуманных вызовов ещё до того, как они попадут в код.

## Частые ошибки

| Ошибка | Что происходит |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Эти модули не загружаются, потому что Lua в ChilloutVR не поддерживает работу с сетью. |
| `io.open`, `os.execute` | Эти функции недоступны. Сохраняйте данные через `Storage`, а время получайте через `UnityEngine.Time` или `os.time()`. |
| `pcall` / `error` | Библиотека обработки ошибок не загружается. Проверяйте значения перед вызовом, например через `IsValid`. |
| `debug.*`, `load`, `loadstring` | Эти имена недоступны. |
| Глобальные имена с неверным регистром или выдуманные имена (`players`, `boundObjects`, `PublicBin`) | Доступные имена перечислены на странице [«Глобальные имена»](/lua/api/globals/). |
| Долгие корутины для отсчёта времени | Скрипт работает по событиям, поэтому таймеры удобнее обновлять в `Update()`. |
| Подмена поведения привязанных типов | Объекты Unity и CVR доступны как userdata, и вызов `setmetatable` для них завершится ошибкой. |

## Что проверить перед публикацией

1. Каждый вызов `require(...)` загружает один из восьми доступных модулей.
2. Каждый вызов метода есть в справочнике привязок. Отправьте модели скрипт вместе со страницей справочника и попросите отметить вызовы, которых она там не нашла.
3. На верхнем уровне скрипта есть только объявления и функции-обработчики событий.
4. В коде нет секретов (см. [«Безопасность»](/lua/security/)).
5. Вызовы, доступные только владельцу, защищены проверкой `IsWornByMe` или `IsSpawnedByMe`.
6. Скрипт записывает данные только по нужным вам ключам хранилища. Данные закрытого хранилища сохраняются между сеансами.

## Если модель зашла в тупик

Дайте ей имя класса-обёртки. На страницах привязок есть имена вроде `_LUAINSTANCE_ScriptedCamera`. По точному имени модели проще найти нужные сведения, чем по описанию.

Прежде чем модель напишет скрипт, спросите, как проверить его работу в игре. Если и это не поможет, попробуйте другую модель. Они ошибаются в разных местах.

## См. также

[Начало работы](/lua/getting-started/), [справочник API](/lua/api/), [контекст и разрешения](/lua/api/context-and-permissions/) и [рекомендации по безопасности](/lua/security/).
