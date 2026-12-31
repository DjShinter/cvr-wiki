---
title: "05: Блокнот с файловым хранилищем"
description: Блокнот в мире, который сохраняет текст на диск через FileStorage, запрашивает разрешения мира и принимает ввод через события интерфейса.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "0defd506ec88"
---

Блокнот в мире сохраняет текст на компьютере игрока между посещениями. Игрок вводит текст в `TMP_InputField`, а кнопки Save, Load и Clear позволяют соответственно записать его в файл через `FileStorage`, прочитать обратно и удалить. При первой загрузке скрипт запрашивает разрешение на файловое хранилище с квотой 64 КБ. При отказе игрока блокнот продолжает работать и выводит сообщение в строку состояния. Файловое хранилище доступно только в мирах.

## Настройка сцены [#scene-setup]

1. Создайте в мире `Canvas` в мировых координатах.
2. Добавьте дочерний объект с `TMP_InputField` для ввода текста. При необходимости включите многострочный режим.
3. Добавьте дочерний объект с `TextMeshProUGUI` для сообщений о состоянии и, при необходимости, ещё один такой объект для отображения загруженного текста.
4. Добавьте три дочерних объекта с компонентом `Button`: `SaveBtn`, `LoadBtn` и `ClearBtn`.
5. Создайте игровой объект с компонентом `Notepad`. Назначьте поле ввода в `Input Field`, строку состояния в `Status Label`, а надпись для загруженного текста в `Display Label` (это поле можно оставить пустым). Значение `File Name` по умолчанию равно `notepad.txt`.
6. В списке On Value Changed (String) поля ввода добавьте вызов, укажите целью `Notepad` и выберите `OnTextChanged` из динамического раздела вверху списка методов, чтобы при каждом нажатии клавиши передавался текущий текст.
7. В списке On Click () каждой кнопки выберите соответствующий обработчик: `OnSaveClicked`, `OnLoadClicked` или `OnClearClicked`.

## Код [#code]

Скрипт предназначен для мира.

```csharp
using System;
using System.Text;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Notepad : WasmBehaviour
{
    public TMP_InputField inputField;
    public TextMeshProUGUI displayLabel;
    public TextMeshProUGUI statusLabel;
    public string fileName = "notepad.txt";

    [WasmSerialized] private string pendingText = string.Empty;
    [WasmSerialized] private bool permissionsRequested;

    void Start()
    {
        if (!permissionsRequested)
        {
            WorldPermissions.Request(new WorldPermissions
            {
                FileStorageApiAllowed = true,
                // The current game build cannot create a file without this.
                FileStorageReadRawFiles = true,
                FileStorageStorageLimit = 64 * 1024,
            });
            permissionsRequested = true;
        }
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnTextChanged(string text)
    {
        pendingText = text ?? string.Empty;
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("FileStorage permission not granted.");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(pendingText);
            FileStorage.WriteFile(fileName, bytes.AsSpan());
            SetStatus($"Saved {bytes.Length} bytes.");
        }
        catch (Exception ex)
        {
            SetStatus($"Save failed: {ex.Message}");
        }
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnClearClicked()
    {
        try
        {
            if (FileStorage.FileExists(fileName))
                FileStorage.DeleteFile(fileName);
            pendingText = string.Empty;
            if (inputField != null) inputField.SetTextWithoutNotify(string.Empty);
            if (displayLabel != null) displayLabel.text = string.Empty;
            SetStatus("Cleared.");
        }
        catch (Exception ex)
        {
            SetStatus($"Clear failed: {ex.Message}");
        }
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Permission granted.");
            LoadFromDisk();
        }
        else
        {
            SetStatus("Permission denied.");
        }
    }

    private void LoadFromDisk()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Waiting for storage permission...");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            if (!FileStorage.FileExists(fileName))
            {
                SetStatus("No saved note.");
                return;
            }

            CVRFile file = FileStorage.ReadFile(fileName);
            string text = (file != null && file.Length > 0)
                ? Encoding.UTF8.GetString(file.Bytes)
                : string.Empty;

            pendingText = text;
            if (inputField != null) inputField.SetTextWithoutNotify(text);
            if (displayLabel != null) displayLabel.text = text;
            SetStatus($"Loaded {text.Length} chars.");
        }
        catch (Exception ex)
        {
            SetStatus($"Load failed: {ex.Message}");
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }
}
```

Скрипт также можно скачать по ссылке [/assets/examples/05_Notepad.cs](/assets/examples/05_Notepad.cs).

Скриптам доступен `TMP_InputField`, в том числе свойство `text` и метод `SetTextWithoutNotify`. При загрузке или очистке скрипт использует `SetTextWithoutNotify`, чтобы запись в поле не вызывала событие On Value Changed, а вслед за ним и `OnTextChanged`. Как и при любой операции записи, поле ввода должно находиться в том же мире, что и скрипт.

## Интерфейс для игрока [#what-the-player-sees]

Вызов `WorldPermissions.Request(...)` в `Start` открывает Quick Menu с запросом "World Requesting Permissions" и кнопками Review и Ignore. Игрок может перейти к просмотру разрешений. Кнопка Review открывает страницу Configure World Permissions с настройками из запроса: переключателями File Storage и Read User Files и ползунком квоты с подписью "File Storage Limit: 64 KB". Игрок может изменить любую настройку и нажать Apply.

Игра показывает запрос не чаще одного раза за загрузку мира и только если запрашиваемые настройки отличаются от ранее сохранённых игроком для этого мира. Учитываются все поля, включая квоту. Если игрок переместил ползунок, при следующем посещении тот же запрос будет отличаться от сохранённых настроек и появится снова.

## Порядок запроса разрешений [#permission-flow]

1. При загрузке мира игра считывает сохранённые игроком настройки разрешений для этого мира и вызывает `OnWorldPermissionsChanged` с этими настройками. Метод определяется по имени, поэтому атрибут не нужен. При первом посещении разрешений ещё нет.
2. `Start` отправляет запрос. В него включено разрешение `FileStorageReadRawFiles`, поскольку в текущей сборке игры первая запись нового файла без него вызывает исключение (см. [«Файловое хранилище»](../file-storage.md#differences-in-the-current-game-build)). Блок `try`/`catch` при сохранении выводит сообщение об этом в строку состояния.
3. При нажатии Apply игра сохраняет выбор игрока и снова вызывает `OnWorldPermissionsChanged`. Скрипт заново считывает `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` и загружает заметку.
4. При последующих посещениях сохранённые настройки поступают таким же образом, поэтому заметка загружается без запроса. Флаг `permissionsRequested` лишь предотвращает повторный запрос в пределах одного сеанса.

Игрок может снова открыть страницу разрешений мира из меню игры. При применении изменений скрипт снова получает `OnWorldPermissionsChanged`. Запрос подробно описан на странице [«Разрешения мира»](../world-permissions.md).

## Работа при отказе в доступе [#when-permission-is-denied]

При выключенном File Storage каждый вызов `FileStorage`, кроме `GetTotalCapacity()`, вызывает исключение. Сообщение состоит из строки `File Storage API is currently not permitted.` и следующей за ней строки `You must request permissions from the user and the user must accept.` Поэтому обработчики Save и Load сначала проверяют `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`, а каждый обработчик помещает обращения к файловому хранилищу в блок `try`/`catch` (Clear полагается только на обработку исключения). Если игрок откажет в доступе или позже отключит разрешение, интерфейс продолжит работать, а Save, Load и Clear сообщат о причине ошибки в строке состояния.

Возможны и другие ошибки, связанные с квотой (запись с превышением лимита вызывает исключение `The directory size limit was reach...`), ограничением в 1000 файлов и их именами. Недопустимые символы из имени удаляются, имена сокращаются примерно до 100 символов, а имя с окончанием `.wasmdata` отклоняется. В текущей сборке игры `ReadFile` вызывает исключение при отсутствии файла, поэтому скрипт сначала проверяет `FileExists`.

## Место хранения заметки [#where-the-note-is-saved]

Игра хранит данные каждого мира в каталоге `%LOCALAPPDATA%\ChilloutVR\WorldData\`, в папке, названной по идентификатору мира. Файлы, записанные скриптом, хранятся в зашифрованном виде в её папке `LocalStorage`, а настройки разрешений игрока сохраняются рядом с ней в файле `WasmPermissions.json`. Кнопка Open Storage Folder на странице разрешений открывает папку `LocalStorage`.

Build & Test присваивает миру отдельный идентификатор, который отличается от идентификатора загруженного мира. Поэтому при Build & Test используются собственная папка, собственная сохранённая заметка и собственные настройки разрешений, а в загруженном на сервер мире снова появляется запрос. Идентификатор мира указан под заголовком страницы разрешений (для её открытия нажмите Review в запросе). Кнопка Open Storage Folder на этой странице открывает папку `LocalStorage` соответствующего мира.

Чтобы начать проверку заново, удалите `WasmPermissions.json` для повторного появления запроса или всю папку, если нужно удалить и сохранённую заметку.

## Область применения [#where-it-works]

`FileStorage`, `WorldPermissions` и `OnWorldPermissionsChanged` предназначены для миров. В предмете вызовы компилируются, но ничего не делают: `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` сохраняет значение `false`, поэтому скрипт постоянно показывает "Waiting for storage permission...". На аватаре в текущей сборке игры даже запись в строку состояния вызывает исключение, поэтому надписи вообще не появляются. Локальный аватар игрока получает событие мира `OnWorldPermissionsChanged`, но его вызовы `FileStorage` по-прежнему ничего не делают (см. [«Разрешения мира»](../world-permissions.md#props-and-avatars)). Обработка текста и `Encoding.UTF8` работают везде.

`FileStorage` работает отдельно для каждого игрока и мира. У каждого игрока есть собственный `notepad.txt` на его компьютере, недоступный для чтения остальным игрокам.

## Проверка [#test-it]

1. Воспользуйтесь кнопкой Build & Test в окне сборки CCK. При загрузке мира появится запрос разрешений. Нажмите Review, убедитесь, что File Storage и Read User Files включены, затем нажмите Apply. В строке состояния появится "No saved note." (скрипт сначала устанавливает "Permission granted.", но загрузка заменяет это сообщение в том же кадре).
2. Введите текст и нажмите Save. В строке состояния появится количество сохранённых байтов.
3. Войдите в мир повторно и нажмите Load (или просто подождите, так как скрипт загружает заметку при запуске). Текст восстановится.
4. Удалите `WasmPermissions.json`, как описано выше, войдите в мир повторно и на этот раз нажмите Ignore. Теперь Save, Load и Clear будут сообщать об отсутствии разрешения.

## Варианты доработки [#extending-it]

| Возможность | Как добавить |
| --- | --- |
| Несколько заметок | Добавьте метод с модификатором `public`, атрибутом `[ExternallyVisible]` и сигнатурой `void SetFileName(string)`. Вызывайте его из `TMP_Dropdown`. |
| Автосохранение | Устанавливайте флаг несохранённых изменений в `OnTextChanged` и сохраняйте из `Update` через секунду после последнего ввода. |
| Отображение квоты | Раз в несколько секунд считывайте `FileStorage.GetTotalSize()` и `FileStorage.GetTotalCapacity()` и выводите строку в формате `"Used: 12.3 KB of 64.0 KB"`. |
| Двоичные форматы | Подготовьте данные для сохранения с помощью `WasmScripting.BufferWriter` и передайте `writer.Span` в `FileStorage.WriteFile`, затем прочитайте данные с помощью `new BufferReader(file.Bytes)`. Так сделано в примере [«Игра с пассивным прогрессом»](world/idle.md). |

Передача текста из поля ввода в `OnTextChanged` описана на странице [«Перенастройка событий Unity»](../unity-events-rewiring.md).
