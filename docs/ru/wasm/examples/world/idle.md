---
title: Игра с пассивным накоплением ресурсов
description: В этой игре для миров ресурсы накапливаются и в отсутствие игрока, а состояние сохраняется через FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

Ресурсы накапливаются со скоростью `perSecond` единиц в секунду, в том числе пока игрока нет в мире. Когда игрок возвращается, скрипт рассчитывает офлайн-прогресс по сохранённой отметке времени Unix в миллисекундах. Для записи и чтения компактного двоичного сохранения служат `BufferWriter` и `BufferReader`, а сам файл хранится в `FileStorage`. Для записи требуется разрешение мира `FileStorageApiAllowed`, а в текущей сборке игры ещё и `FileStorageReadRawFiles`. Скрипт работает только в мире, поскольку привязки `FileStorage` и `WorldPermissions` доступны только в этом контексте.

## Настройка сцены [#scene-setup]

Создайте в мире Canvas и добавьте на него компоненты TMP для полей `resourceLabel` и `statusLabel`, а также кнопки Save, Load и Reset. Привяжите к этим кнопкам отмеченные атрибутом `[ExternallyVisible]` методы `OnSaveClicked`, `OnLoadClicked` и `OnResetClicked` соответственно.

Поместите компонент `Idle` на корневой объект мира и назначьте компоненты TMP в соответствующие поля. Задайте скорость накопления в `perSecond`, а в `saveFileName` укажите постоянный путь к файлу сохранения (по умолчанию `idle-save.bin`).

## Формат сохранения [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Сохранение занимает 17 байт, которые модуль WASM собирает самостоятельно. Модуль обращается к хосту один раз при сохранении через `FileStorage.WriteFile(saveFileName, w.Span)` и один раз при загрузке через `FileStorage.ReadFile`.

## Офлайн-прогресс [#offline-progress]

Сохраняйте пару `(resources, lastTickUnixMs)`, чтобы при загрузке было известно и количество ресурсов, и время последнего обновления. Для расчёта офлайн-прогресса при загрузке выполните следующие действия.

1. Прочитайте сохранённую пару `(resources, lastTickUnixMs)`.
2. Вычислите, сколько секунд прошло, по формуле `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Начислите ресурсы за прошедшее время с помощью `resources += offlineSeconds * perSecond`.
4. Обновите отметку времени присваиванием `lastTickUnixMs = now`.

После этого `Update` начисляет ресурсы в реальном времени, пока игрок находится в мире, отсчитывая прошедшее время от последнего обновления.

## Рекомендации и частые ошибки [#tips-and-common-mistakes]

Для отсчёта реального времени используйте `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. Модуль получает показания часов через WASI, поэтому даже в песочнице доступно корректное время UTC. Значение `Time.time` здесь не подходит, поскольку сбрасывается при загрузке сцены и не меняется, пока игрока нет в мире.

Сохраняйте прогресс только при отдельных событиях, например при нажатии кнопки, получении улучшения или выходе из игры. Вызов хоста `FileStorage.WriteFile` перезаписывает файл целиком и ограничен квотой, поэтому не выполняйте его в каждом кадре.

Запишите в начало файла байт с номером версии, чтобы при смене формата можно было незаметно для игрока преобразовать старые сохранения и сохранить прогресс. Используйте двоичный формат вместо JSON. Сериализаторы JSON на основе рефлексии зависят от неё, а в модуле она по умолчанию отключена. Обрабатывать 17 байт двоичных данных также гораздо дешевле, чем разбирать текст. Храните количество ресурсов в `double` или целочисленном типе, поскольку `float` теряет точность при значениях свыше примерно 16 миллионов.

Обращайтесь к файлам только после успешной проверки `StorageReady()`. Метод проверяет оба флага, `FileStorageApiAllowed` и `FileStorageReadRawFiles`, чтобы игра продолжала работать как в новом мире, так и при отказе пользователя предоставить доступ. При первом запуске файла ещё нет, поэтому проверьте `FileExists` и начните игру с нуля, если сохранение отсутствует. В текущей сборке игры `ReadFile` при попытке прочитать отсутствующий файл вызывает исключение вместо возврата пустого `CVRFile`. Скрипт запрашивает разрешения, если отсутствует хотя бы один флаг, поскольку в текущей сборке без обоих флагов нельзя создать файл сохранения. Подробности приведены на странице [Файловое хранилище](../../file-storage.md#differences-in-the-current-game-build).

## Валидатор [#validator]

Вставьте код из `Idle.cs` в [валидатор](../../validator.mdx) и выберите контекст **World**. При выборе **Avatar** или **Prop** валидатор сообщит, что `FileStorage` и `WorldPermissions` доступны только в мирах.

## Варианты расширения [#extending-it]

| Что добавить | Как сделать |
| --- | --- |
| Несколько типов ресурсов | Запишите число типов одним байтом, затем добавьте пары `(tag, value)`, по одной на тип. |
| Ресурсы за нажатия | Совместите с примером [Кликер](clicker.md). Пусть `OnClicked` начисляет фиксированное количество ресурсов за нажатие, а `Update` продолжает начислять их со временем. |
| Улучшения, увеличивающие `perSecond` в несколько раз | Храните уровни купленных улучшений в `int[]` и пересчитывайте скорость при загрузке. |
| Таблица лидеров | Время от времени рассылайте `resources` через `Networking.SendMessage` и подписывайте каждую запись именем отправителя из `GetUsername()`. |

## Полный исходный код [#full-source]

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Idle : WasmBehaviour
{
    public TextMeshProUGUI resourceLabel;
    public TextMeshProUGUI statusLabel;
    public float perSecond = 1.0f;
    public string saveFileName = "idle-save.bin";

    [WasmSerialized] private double resources;
    [WasmSerialized] private long  lastTickUnixMs;
    [WasmSerialized] private bool  permissionRequested;

    private const byte SAVE_VERSION = 1;

    // The current game build needs both flags before it can create the save file.
    static bool StorageReady() => WorldPermissions.CurrentPermissions.FileStorageApiAllowed
        && WorldPermissions.CurrentPermissions.FileStorageReadRawFiles;

    void Start()
    {
        if (!StorageReady())
        {
            if (!permissionRequested)
            {
                WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, FileStorageReadRawFiles = true });
                permissionRequested = true;
            }
            SetStatus("waiting for storage permission...");
            return;
        }

        Load();
        ApplyOfflineProgress();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady())
        {
            Load();
            ApplyOfflineProgress();
            Refresh();
        }
    }

    void Update()
    {
        if (!StorageReady()) return;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double delta = (now - lastTickUnixMs) / 1000.0;
        if (delta <= 0.0) return;
        lastTickUnixMs = now;
        resources += delta * perSecond;
        Refresh();
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        Save();
        SetStatus("saved");
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        Load();
        ApplyOfflineProgress();
        Refresh();
        SetStatus("loaded");
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        resources = 0.0;
        lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); return; }
        Refresh();
        SetStatus("reset");
    }

    private void ApplyOfflineProgress()
    {
        if (lastTickUnixMs <= 0L) { lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); return; }
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double offlineSeconds = (now - lastTickUnixMs) / 1000.0;
        if (offlineSeconds < 0.0) offlineSeconds = 0.0;
        resources += offlineSeconds * perSecond;
        lastTickUnixMs = now;
    }

    private void Save()
    {
        try
        {
            using var w = new BufferWriter(32);
            w.Write(SAVE_VERSION);
            w.Write(resources);
            w.Write(lastTickUnixMs);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName))
            {
                resources = 0.0;
                lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                return;
            }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 17) return;
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) return;
            r.Read(out double loadedResources);
            r.Read(out long loadedTick);
            resources = loadedResources;
            lastTickUnixMs = loadedTick;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); }
    }

    private void Refresh()
    {
        if (resourceLabel != null) resourceLabel.text = $"{resources:N0}";
    }
    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## См. также [#related]

API сохранения описан на странице [Файловое хранилище](../../file-storage.md), а порядок вывода запроса пользователю разобран на странице [Разрешения мира](../../world-permissions.md). О работе с двоичными данными см. [BufferReader и BufferWriter](../../api/buffer-reader-writer.md).
