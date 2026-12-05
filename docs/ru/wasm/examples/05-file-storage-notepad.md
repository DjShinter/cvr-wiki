---
title: "05: Блокнот с файловым хранилищем"
description: Блокнот для мира, который сохраняет текст на диск через FileStorage, запрашивает разрешения мира и принимает ввод через события интерфейса.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Этот блокнот работает только в мирах и хранит текст на диске между сеансами. Компонент `TMP_InputField` передаёт текст из события `onValueChanged(string)` в метод `OnTextChanged(string)` благодаря перенастройке постоянных вызовов. Кнопки Save, Load и Clear позволяют сохранить текст в файл через `FileStorage`, вернуть загруженный текст в поле ввода или очистить его. При первом запуске скрипт запрашивает разрешение `FileStorageApiAllowed` с квотой 64 КБ. Если пользователь откажет, блокнот продолжит работать и покажет сообщение в строке состояния.

## Настройка сцены (контекст мира)

1. Создайте `Canvas` в мировых координатах.
2. Добавьте дочерний `TMP_InputField` для ввода текста. При необходимости включите многострочный ввод.
3. Если хотите выводить загруженный текст отдельной надписью, добавьте дочерний `TextMeshProUGUI`.
4. Добавьте дочерний `TextMeshProUGUI` для сообщений о состоянии.
5. Добавьте три дочерние кнопки `Button` с именами `SaveBtn`, `LoadBtn` и `ClearBtn`.
6. Создайте GameObject со скриптом `Notepad`. В поле `Input Field` укажите компонент `TMP_InputField`. Назначьте надпись с загруженным текстом в `Display Label` (это поле можно оставить пустым), а надпись состояния в `Status Label`. Значение поля `File Name` по умолчанию равно `"notepad.txt"`.
7. Откройте у компонента `TMP_InputField` список `On Value Changed (String)`. Добавьте вызов, укажите `Notepad` и выберите динамический вариант `OnTextChanged`. Тогда при каждом нажатии клавиши метод получит текущий текст.
8. В списках `Button.OnClick ()` назначьте обработчики `OnSaveClicked`, `OnLoadClicked` и `OnClearClicked` соответствующим кнопкам.
9. Добавьте `CCKWasmProjectDescriptor` на корневой объект мира.

## Код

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

Файл с исходным кодом `examples/05_Notepad.cs`.

Компонент `TMP_InputField` доступен через привязки TMPro, включая `text` и `SetTextWithoutNotify`. При загрузке и очистке скрипт использует `SetTextWithoutNotify`, чтобы запись в поле не вызвала `onValueChanged` и, вслед за ним, `OnTextChanged`. Для обеих операций поле должно находиться внутри вашего контента (область доступа `Self`).

## Как запрашиваются разрешения

1. При первом запуске `Start` вызывает `WorldPermissions.Request(...)`. Открывается страница разрешений, где пользователь может выдать разрешение, изменить квоту или отказать. Запрос включает `FileStorageReadRawFiles`, потому что в текущей сборке игры без этого разрешения первая запись нового файла вызывает исключение. Подробности есть на странице [«Файловое хранилище»](../file-storage.md#differences-in-the-current-game-build). Блок `try`/`catch` при сохранении выводит сообщение об этой ошибке в строке состояния.
2. Хост отправляет игровое событие `OnWorldPermissionsChanged`. Метод определяется по имени, поэтому атрибут ему не нужен. Скрипт снова читает `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` и обновляет строку состояния.
3. В следующих сеансах игра загружает сохранённые разрешения из `WasmPermissions.json` до запуска скрипта. Если пользователь выдал разрешение, `FileStorageApiAllowed` уже имеет значение true. Флаг `permissionsRequested` предотвращает только повторный запрос в пределах одного сеанса.

Пользователь может в любой момент изменить разрешения в интерфейсе CVR. Тогда скрипт снова получит `OnWorldPermissionsChanged`. На странице [«Разрешения мира»](../world-permissions.md) показано, как выглядит запрос для пользователя.

## Формат файлов на диске

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Каждый файл данных начинается с `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, за которыми следует содержимое, зашифрованное с помощью XOR. Данные сначала записываются в файл `.part.wasmdata`, а по завершении записи он заменяет старый файл. Полное описание API и формата есть на странице [«Файловое хранилище»](../file-storage.md).

## Модель разрешений

Привязки `FileStorage.*`, `WorldPermissions.Request` и `WorldSettings.*` есть только в компоновщике для миров. В модуле предмета или аватара хост подставляет вместо этих импортов пустые заглушки. Вызовы ничего не делают и возвращают значения по умолчанию. В мире каждый вызов `FileStorage` также проверяет `FileStorageApiAllowed` и квоту. Обработка текста и вызовы `Encoding.UTF8.GetBytes` и `GetString` выполняются как обычный код C# в модуле WASM, без привязок.

## Что происходит при отказе

Каждый обработчик перед обращением к файловому API заново проверяет `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` и оборачивает вызов в `try`/`catch`. Если пользователь откажет в доступе или позже отзовёт разрешение, интерфейс продолжит работать. При попытке сохранить, загрузить или очистить текст строка состояния сообщит причину сбоя.

## Как расширить пример

| Возможность | Как добавить |
| --- | --- |
| Несколько заметок | Добавьте открытый (`public`) метод с атрибутом `[ExternallyVisible]` и сигнатурой `void SetFileName(string)`. Вызывайте его из `TMP_Dropdown`. |
| Автосохранение | Устанавливайте в `OnTextChanged` флаг несохранённых изменений. Сохраняйте из `Update`, когда после последнего ввода пройдёт секунда. |
| Отображение квоты | Раз в несколько секунд вызывайте `FileStorage.GetTotalSize()` и `FileStorage.GetTotalCapacity()` и выводите строку в формате `"Used: 12.3 KB of 64.0 KB"`. |
| Двоичные форматы | Подготовьте данные для сохранения с помощью `WasmScripting.BufferWriter` и передайте `writer.Span` в `FileStorage.WriteFile`. Для чтения используйте `new BufferReader(file.Bytes)`. Так сделано в примере [«Игра с пассивным прогрессом»](world/idle.md). |

Как строка из поля ввода попадает в `OnTextChanged`, описано на странице [«Перенастройка событий Unity»](../unity-events-rewiring.md).
