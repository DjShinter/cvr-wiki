---
title: Игра с пассивным накоплением ресурсов
description: Игра для миров, в которой ресурсы копятся в отсутствие игрока, а состояние сохраняется через FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

В этой игре ресурсы копятся со скоростью `perSecond` единиц в секунду, даже когда игрока нет в мире. При возвращении игрока скрипт рассчитывает офлайн-прогресс по сохранённому времени Unix в миллисекундах. Состояние упаковывается в компактный двоичный формат с помощью `BufferWriter` и `BufferReader` и хранится через `FileStorage`. Для этого нужно разрешение мира `FileStorageApiAllowed`, а в текущей сборке игры ещё и `FileStorageReadRawFiles`. Скрипт работает только в мире, поскольку привязки `FileStorage` и `WorldPermissions` доступны только в мирах.

## Настройка сцены

Создайте в мире Canvas с `resourceLabel` (TMP), `statusLabel` (TMP) и тремя кнопками Save, Load и Reset. Привяжите к кнопкам помеченные атрибутом `[ExternallyVisible]` методы `OnSaveClicked`, `OnLoadClicked` и `OnResetClicked` соответственно.

Добавьте компонент `Idle` на корневой объект мира и назначьте компоненты TMP в его поля. Укажите нужную скорость накопления в `perSecond` и задайте постоянный путь к сохранению в `saveFileName` (по умолчанию `idle-save.bin`).

## Формат сохранения

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Одно сохранение занимает 17 байт. Модуль WASM сам упаковывает данные. К хосту он обращается только один раз при сохранении через `FileStorage.WriteFile(saveFileName, w.Span)` и один раз при загрузке через `FileStorage.ReadFile`.

## Офлайн-прогресс

Сохраняйте пару `(resources, lastTickUnixMs)`, чтобы вместе с количеством ресурсов было известно время последнего обновления. При загрузке скрипт выполняет следующие шаги.

1. Читает сохранённую пару `(resources, lastTickUnixMs)`.
2. Вычисляет `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Начисляет ресурсы через `resources += offlineSeconds * perSecond`.
4. Задаёт `lastTickUnixMs = now`.

После этого `Update` обрабатывает только прогресс, пока игрок находится в мире. Ресурсы начисляются в реальном времени с учётом времени последнего обновления.

## Советы и частые ошибки

Чтобы получить фактическое время, используйте `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. Модуль читает часы через WASI, поэтому в песочнице доступно корректное время UTC. Для этой задачи `Time.time` не подходит. При загрузке сцены значение сбрасывается, а в отсутствие игрока время по этим часам не идёт.

Сохраняйте прогресс по событиям, например при нажатии кнопки, получении улучшения или выходе из игры. Сохранение в каждом кадре излишне. Вызов хоста `FileStorage.WriteFile` перезаписывает файл целиком и ограничен квотой.

Запишите байт версии в начало сохранения. При смене формата по нему можно обновить старые сохранения незаметно для игрока и сохранить его прогресс. Используйте двоичный формат. Сериализаторам JSON на основе рефлексии нужна рефлексия, а в модуле она по умолчанию отключена. Обработать 17 байт двоичных данных гораздо дешевле, чем разобрать текст. Храните количество ресурсов в `double` или в целочисленном типе, потому что `float` начинает терять точность после примерно 16 миллионов.

Перед любым обращением к файлу вызывайте `StorageReady()`, который проверяет `FileStorageApiAllowed` и `FileStorageReadRawFiles`. Тогда игра будет работать и в новом мире, и при отказе пользователя выдать разрешение. Обработайте также отсутствие файла. При первом запуске у игрока ещё нет сохранения. Проверьте `FileExists` и начните игру с нуля, если файла нет. В текущей сборке игры `ReadFile` для отсутствующего файла выдаёт исключение вместо пустого `CVRFile`. Запрос разрешений отправляется, если не хватает хотя бы одного флага, поскольку в текущей сборке игры без обоих флагов файл сохранения создать нельзя. Подробнее об этом на странице [Файловое хранилище](../../file-storage.md#differences-in-the-current-game-build).

## Валидатор

Вставьте `Idle.cs` в [валидатор](../../validator.mdx) и выберите контекст **World**. В контекстах **Avatar** и **Prop** валидатор укажет, что `FileStorage` и `WorldPermissions` доступны только в мирах.

## Как расширить пример

| Что добавить | Как сделать |
| --- | --- |
| Несколько типов ресурсов | Запишите число типов одним байтом, затем добавьте пары `(tag, value)`, по одной на тип. |
| Ресурсы за нажатия | Совместите с примером [Кликер](clicker.md). Пусть `OnClicked` начисляет фиксированное количество ресурсов за нажатие, а `Update` продолжает начислять их со временем. |
| Улучшения, увеличивающие `perSecond` в несколько раз | Храните уровни купленных улучшений в `int[]` и пересчитывайте скорость при загрузке. |
| Таблица лидеров | Время от времени рассылайте `resources` через `Networking.SendMessage` и подписывайте каждую запись именем отправителя из `GetUsername()`. |

## Полный исходный код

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

## По теме

API сохранения описан на странице [Файловое хранилище](../../file-storage.md), порядок запроса доступа разобран на странице [Разрешения мира](../../world-permissions.md), а упаковка двоичных данных описана на странице [BufferReader и BufferWriter](../../api/buffer-reader-writer.md).
