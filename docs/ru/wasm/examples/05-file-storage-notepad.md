---
title: "05: Блокнот с файловым хранилищем"
description: Блокнот для мира принимает текст через события интерфейса, запрашивает разрешения мира и сохраняет текст на диск через FileStorage.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Блокнот предназначен только для миров и хранит текст на диске между сеансами. Компонент `TMP_InputField` передаёт введённый текст из события `onValueChanged(string)` в метод `OnTextChanged(string)` через перенастроенный постоянный вызов. Кнопки «Сохранить», «Загрузить» и «Очистить» позволяют записать текст в файл через `FileStorage`, загрузить его обратно в поле ввода или очистить поле. При первом запуске скрипт запрашивает разрешение `FileStorageApiAllowed` с квотой 64 КБ. Если пользователь откажет в доступе, блокнот продолжит работать и сообщит об отказе в строке состояния.

## Настройка сцены мира [#scene-setup-world-context]

1. Создайте `Canvas`, который отрисовывается в мировых координатах.
2. Добавьте к нему дочерний объект с компонентом `TMP_InputField` для ввода текста. Если нужно вводить несколько строк, включите многострочный режим.
3. Добавьте дочерний объект с компонентом `TextMeshProUGUI`, если загруженный текст должен дублироваться отдельной надписью.
4. Добавьте дочерний объект с компонентом `TextMeshProUGUI` для строки состояния.
5. Создайте три дочерних объекта с компонентом `Button` и назовите их `SaveBtn`, `LoadBtn` и `ClearBtn`.
6. Создайте игровой объект со скриптом `Notepad`. В поле `Input Field` укажите компонент `TMP_InputField`. Назначьте надпись для загруженного текста в поле `Display Label` (его можно оставить пустым), а надпись для сообщений о состоянии в поле `Status Label`. В поле `File Name` по умолчанию задано `"notepad.txt"`.
7. Найдите у компонента `TMP_InputField` список `On Value Changed (String)` и добавьте в него вызов. Укажите целью `Notepad` и выберите динамический вариант `OnTextChanged`, чтобы метод получал текущий текст при каждом нажатии клавиши.
8. Настройте для каждой кнопки её список `Button.OnClick ()`, назначив обработчики `OnSaveClicked`, `OnLoadClicked` и `OnClearClicked` кнопкам сохранения, загрузки и очистки соответственно.
9. Установите компонент `CCKWasmProjectDescriptor` на корневом объекте мира.

## Код [#code]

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

Исходный код приведён в файле `examples/05_Notepad.cs`.

Привязки TMPro предоставляют доступ к компоненту `TMP_InputField`, в том числе к свойству `text` и методу `SetTextWithoutNotify`. При загрузке и очистке текста скрипт вызывает `SetTextWithoutNotify`, чтобы изменение содержимого поля не вызвало событие `onValueChanged` и вслед за ним обработчик `OnTextChanged`. Для обеих операций поле ввода должно находиться в собственном контенте скрипта (область доступа `Self`).

## Порядок запроса разрешений [#permission-flow]

1. При первом запуске `Start` вызывает `WorldPermissions.Request(...)`, и открывается страница разрешений, на которой пользователь может предоставить доступ, изменить квоту или отказать. В запрос включено разрешение `FileStorageReadRawFiles`, поскольку в текущей сборке игры первая запись нового файла без него вызывает исключение. Это поведение описано на странице [«Файловое хранилище»](../file-storage.md#differences-in-the-current-game-build). При сохранении исключение обрабатывается в блоке `try`/`catch`, который выводит сообщение об ошибке в строку состояния.
2. Хост отправляет игровое событие `OnWorldPermissionsChanged`, для которого обработчик определяется по имени и потому не требует атрибута. Скрипт заново считывает `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` и обновляет строку состояния.
3. В следующих сеансах игра загружает сохранённые разрешения из `WasmPermissions.json` ещё до запуска скрипта, поэтому, если доступ уже предоставлен, `FileStorageApiAllowed` имеет значение true. Флаг `permissionsRequested` предотвращает повторный запрос только в пределах одного сеанса.

Разрешения можно изменить в интерфейсе CVR в любой момент, и тогда скрипт снова получит `OnWorldPermissionsChanged`. Как запрос выглядит для пользователя, показано на странице [«Разрешения мира»](../world-permissions.md).

## Файлы на диске [#file-layout-on-disk]

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

В начале каждого файла данных находится заголовок `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, в котором за длиной имени файла идут само имя в UTF-8 и случайный ключ XOR. За заголовком следует содержимое, зашифрованное с помощью XOR. Запись сначала идёт в файл `.part.wasmdata`, который заменяет старый файл после завершения записи. Полное описание API и формата приведено на странице [«Файловое хранилище»](../file-storage.md).

## Модель разрешений [#permission-model]

Привязки `FileStorage.*`, `WorldPermissions.Request` и `WorldSettings.*` доступны только в компоновщике для миров. В модулях предметов и аватаров хост подставляет вместо этих импортов пустые заглушки, поэтому вызовы лишь возвращают значения по умолчанию. В мире при каждом обращении к `FileStorage` дополнительно проверяются разрешение `FileStorageApiAllowed` и квота. Текст обрабатывается обычным кодом C# в модуле WASM. В частности, для вызовов `Encoding.UTF8.GetBytes` и `GetString` привязки не нужны.

## Работа блокнота при отказе в доступе [#when-permission-is-denied]

Прежде чем обратиться к файловому API, каждый обработчик заново проверяет `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`, а сам вызов выполняет внутри `try`/`catch`. Если пользователь не предоставит доступ или позже отзовёт разрешение, интерфейс продолжит работать, а при попытке сохранить, загрузить или очистить текст в строке состояния появится причина ошибки.

## Варианты доработки [#extending-it]

| Возможность | Как добавить |
| --- | --- |
| Несколько заметок | Добавьте открытый (`public`) метод с атрибутом `[ExternallyVisible]` и сигнатурой `void SetFileName(string)`. Вызывайте его из `TMP_Dropdown`. |
| Автосохранение | Устанавливайте в `OnTextChanged` флаг несохранённых изменений. Сохраняйте из `Update`, когда после последнего ввода пройдёт секунда. |
| Отображение квоты | Раз в несколько секунд вызывайте `FileStorage.GetTotalSize()` и `FileStorage.GetTotalCapacity()` и выводите строку в формате `"Used: 12.3 KB of 64.0 KB"`. |
| Двоичные форматы | Подготовьте данные для сохранения с помощью `WasmScripting.BufferWriter` и передайте `writer.Span` в `FileStorage.WriteFile`. Для чтения используйте `new BufferReader(file.Bytes)`. Так сделано в примере [«Игра с пассивным прогрессом»](world/idle.md). |

Передача строки из поля ввода в обработчик `OnTextChanged` описана на странице [«Перенастройка событий Unity»](../unity-events-rewiring.md).
