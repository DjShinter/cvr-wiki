---
title: Разрешения мира
description: "Запрос дополнительных разрешений скрипта мира (реальные идентификаторы пользователей, файловое хранилище, файлы игрока), окно запроса и обработка ответа."
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "6c3a99053c37"
---

Скрипт мира может запросить у игрока разрешение на получение действительных идентификаторов пользователей, использование файлового хранилища с заданной квотой и чтение файлов, которые игрок поместил в папку хранилища мира. Скрипт отправляет запрос через `WorldPermissions.Request`, игрок принимает решение на странице в Quick Menu, а скрипт получает ответ в событии `OnWorldPermissionsChanged`. Запрашивать разрешения могут только скрипты миров. При отказе игрока мир должен продолжать работать.

## Возможности по разрешениям [#what-each-permission-unlocks]

Разрешения задаются полями класса `WasmScripting.WorldPermissions`. В таблице приведены значения по умолчанию для объекта `new WorldPermissions()` до заполнения полей.

| Поле | Тип | По умолчанию | Что разрешает | Без разрешения |
| --- | --- | --- | --- | --- |
| `AccessUserIdentity` | `bool` | `false` | `Player.GetUserId()` возвращает действительный идентификатор пользователя для каждого игрока. | `GetUserId()` возвращает `00000000-0000-0000-0000-000000000000` для всех игроков. `GetUsername()` работает в любом случае. |
| `FileStorageApiAllowed` | `bool` | `false` | API [файлового хранилища](file-storage.md). | Любой вызов `FileStorage`, кроме `GetTotalCapacity()`, вызывает исключение с сообщением, начинающимся с `File Storage API is currently not permitted.` |
| `FileStorageReadRawFiles` | `bool` | `false` | Чтение файлов, которые игрок скопировал в папку хранилища мира. В текущей сборке игры это разрешение также позволяет `WriteFile` создавать ещё не существующие файлы. | Чтение или удаление файла, имя которого отсутствует среди сохранённых файлов, вызывает `ArgumentNullException`. То же исключение возникает при первой записи нового файла. |
| `FileStorageStorageLimit` | `long` | `4194304` (4 МБ) | Квота в байтах для всех записываемых миром данных. | Если игрок ещё ни разу не ответил на запрос этого мира, квота равна 0. |
| `HttpApiAllowed` | `bool` | `false` | Пока ничего. В текущей сборке игры API HTTP для скриптов отсутствует. Выбор игрока только сохраняется. | |
| `HttpAllowedDomains` | `string[]` | `null` | Пока ничего. Домены отображаются игроку и сохраняются вместе с его выбором. Каждая запись должна начинаться с `https://`. | |

Разрешение на получение идентификаторов пользователей распространяется и за пределы скриптов самого мира. Результат `Player.GetUserId()` зависит от разрешения для текущего мира, поэтому скрипт предмета на том же клиенте также получает действительные идентификаторы, если игрок предоставил миру это разрешение.

## Запрос разрешений [#asking]

```csharp
public static void Request(WorldPermissions permissions);
public static WorldPermissions CurrentPermissions { get; }
```

Заполните объект `WorldPermissions` с учётом потребностей мира и передайте его в `Request`. Остальные поля сохраняют значения по умолчанию, поэтому при запросе доступа к файловому хранилищу одновременно запрашивается квота в 4 МБ.

```csharp
using UnityEngine;
using WasmScripting;

public partial class AskForIdentity : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
    }

    void OnWorldPermissionsChanged()
    {
        Debug.Log("[Ask] user IDs allowed: " + WorldPermissions.CurrentPermissions.AccessUserIdentity);
    }
}
```

Вызов `Request` завершается сразу. Ответ игрока поступает позже в событии `OnWorldPermissionsChanged`. Если игрок проигнорирует запрос, ответа не будет совсем. Появление окна запроса разрешений зависит от следующих правил.

| Правило | Что это значит для скрипта |
| --- | --- |
| Не более одного окна запроса за загрузку мира | После первого запроса, открывшего окно, любые последующие вызовы `Request` во время того же посещения не дают эффекта, даже если запрашиваются другие разрешения. Повторный вход в мир начинает новую загрузку. |
| Окно появляется только при различиях | Если запрос полностью совпадает с сохранённым выбором игрока для этого мира (все флаги, квота и список доменов), окно не открывается. При любом различии окно появляется, даже если скрипт запрашивает меньше разрешений. |
| Выбор сохраняется отдельно для каждого мира | Игра сохраняет ответ для данного мира и считывает его при всех последующих посещениях, в том числе после перезапуска игры. |
| Запрос из `Start` или позже | Игра сбрасывает ограничение на один запрос за загрузку и считывает сохранённый выбор только после завершения загрузки мира. Запрос из `Awake` или из вызова `OnWorldPermissionsChanged` при загрузке мира может быть пропущен, если в предыдущем мире окно запроса уже появлялось. |
| Квота должна соответствовать одному из делений ползунка | У ползунка в окне запроса есть только фиксированные значения. При сохранении ответа игрока выбирается ближайшее к запрошенной квоте деление. Если запрошенная квота не совпадает ни с одним из делений, сохранённое значение всегда будет отличаться от запроса и окно будет появляться при каждом посещении. |
| Домены должны начинаться с `https://` | Пустая запись или любая другая схема URI приводит к исключению при вызове `Request` с сообщением `only https protocol is allowed in http api`. Окно при этом не появляется, поэтому можно исправить список и повторить запрос во время того же посещения. |

Для квоты предусмотрены значения 1, 2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64, 96, 128, 192, 256, 384, 512 и 768 КБ, те же числа в МБ, затем 1, 2, 3, 4, 6, 8, 12 и 16 ГБ, где 1 КБ равен 1024 байтам. Значение по умолчанию 4 МБ входит в этот набор, как и `64 * 1024`.

Игра сохраняет частичный ответ в том виде, в котором его дал игрок. Если он отключил какое-либо разрешение, при следующем посещении сохранённый выбор будет отличаться от запроса и окно появится снова, один раз за посещение. Обычно такое поведение подходит. Если требуется запросить разрешения всего один раз, пропускайте запрос, когда игрок уже отвечал:

```csharp
using WasmScripting;

public partial class AskOnce : WasmBehaviour
{
    bool heardSavedChoices;

    void OnWorldPermissionsChanged()
    {
        heardSavedChoices = true;
    }

    void Start()
    {
        // Every saved answer has a quota of at least 1 KB (the slider's lowest step).
        // A world this player has never answered reports 0.
        bool answeredBefore = heardSavedChoices
            && WorldPermissions.CurrentPermissions.FileStorageStorageLimit > 0;
        if (answeredBefore) return;

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }
}
```

## Интерфейс запроса для игрока [#what-the-player-sees]

При запросе открывается Quick Menu с диалогом «World Requesting Permissions». В нём отображается текст «This World is requesting certain permissions to function fully. Would you like to review and approve the requested permissions?» и две кнопки, Review и Ignore.

Ignore закрывает меню. Игра ничего не сохраняет и не уведомляет скрипт, поэтому отсутствие ответа следует считать отказом на текущее посещение. Кнопка Review открывает страницу «Configure World Permissions», где под заголовком указан идентификатор мира и поясняется, что переключатели изначально установлены в рекомендованные миром положения.

| Элемент управления | Действие |
| --- | --- |
| User Identity | Задаёт `AccessUserIdentity`. В подсказке упоминается и имя пользователя, но разрешение требуется только для получения его идентификатора. |
| File Storage | Задаёт `FileStorageApiAllowed`. |
| Read User Files | Задаёт `FileStorageReadRawFiles`. Недоступен, пока File Storage выключен. |
| Open Storage Folder | Открывает папку мира `LocalStorage` в Проводнике (при запуске через Proton в собственном файловом менеджере Wine). |
| File Storage Limit | Ползунок с фиксированными значениями квоты и текстовой подписью, например «4 MB». Недоступен, пока File Storage выключен. |
| HTTPS Requests | Задаёт `HttpApiAllowed`. Под переключателем показан список доменов из запроса. |
| Apply | Сохраняет выбранные разрешения для этого мира и передаёт их скрипту. |

Начальное положение каждого переключателя соответствует запросу скрипта. Перед нажатием Apply игрок может изменить любое из них, а также увеличить или уменьшить квоту ползунком. Поэтому игрок может предоставить все запрошенные разрешения, только часть (например, доступ к хранилищу без Read User Files или меньшую квоту) либо полностью отказать. Скрипт должен обрабатывать каждый из этих случаев.

## Получение ответа скриптом [#when-your-script-learns-the-answer]

Определите один из двух вариантов обработчика события в любом компоненте `WasmBehaviour` мира:

```csharp
void OnWorldPermissionsChanged();
void OnWorldPermissionsChanged(WorldPermissions granted);
```

Событие срабатывает один раз при загрузке мира и сообщает сохранённый для этого мира выбор игрока (если игрок ещё не отвечал, все разрешения выключены, а квота равна 0). Затем событие срабатывает при каждом нажатии Apply для этого мира, как в окне запроса, так и позже через меню. Его получают все компоненты WASM, в которых определён обработчик, включая компоненты на неактивных объектах. Игра обновляет `WorldPermissions.CurrentPermissions` до вызова обработчика, а в параметре, если он указан, передаётся тот же объект. До первого вызова обработчика `CurrentPermissions` содержит значения по умолчанию класса из первой таблицы.

Во время обработки события новый выбор уже действует для `FileStorage`, поэтому сохранение можно загрузить прямо в обработчике. Исключение составляет `Player.GetUserId()`: если событие вызвано нажатием Apply, `GetUserId()` продолжает учитывать прежнее разрешение, пока не завершится обработка события. Получайте идентификаторы пользователей на следующем кадре, например установив флаг, который затем проверит `Update`.

Перехватывайте исключения внутри обработчика этого события. При обработке большинства событий игра перехватывает исключение, вышедшее за пределы кода скрипта, и записывает его в журнал. Для этого события такой обработки нет: рассылка прекращается на скрипте с ошибкой. Скрипты, до которых очередь ещё не дошла, не получают событие (в `WorldPermissions.CurrentPermissions` уже находится новый выбор), а в журнале появляется `TrapException` без исходного исключения или его сообщения. Скрипты продолжают работать и получают последующие события. Но если это произошло после нажатия Apply, `Player.GetUserId()` продолжает учитывать прежнее разрешение до следующей загрузки мира.

## Изменение и отзыв разрешений [#changing-or-revoking-a-choice-later]

Игрок может изменить свой выбор в любой момент. Для этого откройте страницу сведений о мире в главном меню и нажмите Permissions. Откроется та же страница с сохранёнными значениями, а после внесения изменений станет доступна кнопка Apply. Если игрок находится в этом мире, скрипт сразу получает `OnWorldPermissionsChanged`.

Игрок также может отозвать ранее выданные разрешения. После отключения File Storage вызовы `FileStorage` снова начинают вызывать исключения, поэтому прекращайте сохранение в обработчике события, не дожидаясь ошибки при очередной записи.

## Предметы и аватары [#props-and-avatars]

API существует и в предметах, и в аватарах, но полезных действий там не выполняет. Вызов `Request` компилируется и завершается без окна запроса и без исключения. Предмет никогда не получает `OnWorldPermissionsChanged`, поэтому в его `CurrentPermissions` остаются значения по умолчанию класса. То же касается копий аватара на клиентах других игроков. На клиенте самого владельца аватара текущая сборка игры передаёт событие мира `OnWorldPermissionsChanged` и аватару. Там `CurrentPermissions` отражает выбор для мира, но аватар по-прежнему не может запрашивать разрешения или использовать `FileStorage`. Если один и тот же код используется в разных типах контента, заключите часть с разрешениями в условие `#if CVR_SCRIPTING_CONTEXT_WORLD`.

## Тестирование [#testing]

Игра сохраняет ответ в файле `WasmPermissions.json` в папке мира, рядом с папкой `LocalStorage`, которую использует файловое хранилище.

| Система | Папка |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\` |
| Linux с Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/` в библиотеке Steam, в которой установлена игра |

Идентификатор мира указан под заголовком страницы разрешений. При запуске через Build & Test CCK назначает тестовой сборке отдельный идентификатор, поэтому для тестовых сеансов сохраняются собственные разрешения и файлы, отдельно от опубликованного мира.

1. Запустите мир через Build & Test и ответьте на запрос.
2. Покиньте мир, удалите `WasmPermissions.json` (или всю папку мира, если требуется удалить и сохранения) и загрузите мир заново. Игра считывает файл при загрузке мира, поэтому удаление файла во время посещения ничего не меняет до следующей загрузки.
3. Повторите проверку для каждого варианта ответа: нажмите Apply со всеми включёнными разрешениями, с включённым File Storage и выключенным Read User Files, со всеми выключенными разрешениями, с квотой меньше запрошенной, а также нажмите Ignore.
4. Находясь в опубликованном мире, измените ответ на странице сведений о мире и проверьте, что скрипт учитывает изменения.

Записывайте в журнал данные, полученные при событии, например `Debug.Log("[Save] storage=" + p.FileStorageApiAllowed + " raw=" + p.FileStorageReadRawFiles + " limit=" + p.FileStorageStorageLimit)`, поскольку сама игра ничего не записывает в журнал о запросе разрешений. Расположение журнала указано на странице [Ошибки компиляции и отладка](errors-and-debugging.md#where-the-log-is).

## Полный пример [#complete-example]

Этот скрипт мира запоминает громкость музыки между посещениями. Без хранилища он продолжает работать, но при следующем посещении громкость сбрасывается, а текстовая подпись объясняет игроку причину. Если хранилище разрешено, а Read User Files выключен, скрипт может обновить существующее сохранение, но не может создать новое в текущей сборке игры. Об этом также сообщается в подписи. Значение, выбранное игроком до выдачи разрешения на хранилище, сохраняется в памяти и записывается в файл сразу после получения разрешения. Если запись не удалась (например, квота слишком мала или доступ к хранилищу только что отключён), скрипт сообщает об этом в журнале, а ползунок продолжает работать.

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

// World script. Remembers the music volume between visits when the player allows
// file storage, and keeps it for the current visit only when they don't.
public partial class MusicVolumeSave : WasmBehaviour
{
    public AudioSource music;
    public TMP_Text status;

    const string FileName = "settings.bin";
    const byte FormatVersion = 1;

    float volume = 0.5f;
    bool changedThisVisit; // the player moved the slider before storage was allowed
    bool storage;          // FileStorage calls are allowed
    bool canCreate;        // the save file may be created (see UsePermissions)
    bool hasFile;          // the save file exists
    bool loaded;

    void Start()
    {
        ApplyVolume();
        UsePermissions(WorldPermissions.CurrentPermissions);

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 64 * 1024, // a step on the quota slider
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions granted)
    {
        try
        {
            UsePermissions(granted);
        }
        catch (Exception e)
        {
            Debug.LogError("[MusicVolumeSave] " + e.GetBaseException().Message);
        }
    }

    // Wired to a UI Slider's On Value Changed (dynamic float).
    [ExternallyVisible]
    public void SetVolume(float value)
    {
        volume = Mathf.Clamp01(value);
        changedThisVisit = true;
        ApplyVolume();
        Save();
    }

    void UsePermissions(WorldPermissions p)
    {
        storage = p.FileStorageApiAllowed;
        // In the current game build, creating a file that does not exist yet
        // also needs FileStorageReadRawFiles. An existing file can be read and
        // overwritten with FileStorageApiAllowed alone.
        canCreate = storage && p.FileStorageReadRawFiles;

        if (storage && !loaded)
        {
            loaded = true;
            Load(apply: !changedThisVisit);
            if (changedThisVisit) Save(); // keep what the player chose this visit
        }
        ShowStatus();
    }

    void Load(bool apply)
    {
        try
        {
            hasFile = FileStorage.FileExists(FileName);
            if (!hasFile || !apply) return;
            CVRFile file = FileStorage.ReadFile(FileName);
            var reader = new BufferReader(file.Bytes);
            if (reader.Remaining < 5) return;
            reader.Read(out byte version);
            reader.Read(out float saved);
            if (version != FormatVersion || float.IsNaN(saved)) return;
            volume = Mathf.Clamp01(saved);
            ApplyVolume();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[MusicVolumeSave] could not read the save: " + e.GetBaseException().Message);
        }
    }

    void Save()
    {
        if (!storage || (!canCreate && !hasFile)) return;
        try
        {
            using var writer = new BufferWriter(8);
            writer.Write(FormatVersion);
            writer.Write(volume);
            FileStorage.WriteFile(FileName, writer.Span);
            hasFile = true;
        }
        catch (Exception e)
        {
            // Quota reached, or storage was turned off a moment ago.
            Debug.LogWarning("[MusicVolumeSave] could not save: " + e.GetBaseException().Message);
        }
        ShowStatus();
    }

    void ApplyVolume()
    {
        if (music != null) music.volume = volume;
    }

    void ShowStatus()
    {
        if (status == null) return;
        if (!storage)
            status.text = "Your volume is kept for this visit only. Allow File Storage in this world's permissions to keep it.";
        else if (canCreate || hasFile)
            status.text = "Your volume is saved for your next visit.";
        else
            status.text = "Saving also needs Read User Files in this game build.";
    }
}
```

Привяжите событие On Value Changed компонента UI Slider к `SetVolume` и назначьте в инспекторе источник музыки и текстовую подпись. Затем выполните приведённые выше шаги проверки. При любом ответе ползунок должен работать, а при следующем посещении громкость должна восстанавливаться только при полном предоставлении запрошенных разрешений.

## См. также [#related]

На странице [Файловое хранилище](file-storage.md) описаны API, доступный с этими разрешениями, его квота и особенности текущей сборки игры. На странице [Разрешения и контроль доступа](permissions.md) разобраны проверки, которые распространяются на все скрипты независимо от выбора игрока. Для [сетевого обмена](networking.md) разрешения не требуются.
