---
title: Игра с пассивным накоплением ресурсов
description: Игра для миров, в которой ресурсы накапливаются даже в отсутствие игрока, а состояние сохраняется через FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "0eeb88ef122b"
---

В этой игре ресурсы накапливаются со скоростью `perSecond` единиц в секунду, даже когда игрока нет в мире. При возвращении игрока скрипт рассчитывает офлайн-прогресс по сохранённой отметке времени Unix в миллисекундах. С помощью `BufferWriter` и `BufferReader` состояние записывается и читается в компактном двоичном формате. Файл хранится в `FileStorage`, для которого нужно разрешение мира `FileStorageApiAllowed`, а в текущей сборке игры ещё и `FileStorageReadRawFiles`. Пример работает только в мире, поскольку `FileStorage` и `WorldPermissions` доступны лишь в этом контексте. В предмете вызовы этих API не дают эффекта.

## Настройка сцены [#scene-setup]

1. Создайте Canvas в мировых координатах с двумя надписями `TextMeshProUGUI`, для количества ресурсов и сообщений о состоянии.
2. Добавьте три кнопки Save, Load и Reset. Назначьте их событиям On Click () методы `OnSaveClicked`, `OnLoadClicked` и `OnResetClicked` соответственно.
3. Добавьте компонент `Idle` на игровой объект в мире, перетащите надписи в поля `Resource Label` и `Status Label` и задайте нужную скорость в `Per Second`. Оставьте постоянное значение в `Save File Name` (по умолчанию `idle-save.bin`), поскольку при смене имени игра начнёт новое сохранение.

## Формат сохранения [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Каждое сохранение занимает 17 байт. Скрипт сам упаковывает данные, поэтому для записи достаточно одного вызова `FileStorage.WriteFile(saveFileName, w.Span)`, а для загрузки одного вызова `FileStorage.ReadFile`.

## Офлайн-прогресс [#offline-progress]

Чтобы при загрузке была известна продолжительность отсутствия игрока, сохраняйте пару `(resources, lastTickUnixMs)`. При загрузке выполните в скрипте следующие действия.

1. Считайте сохранённую пару `(resources, lastTickUnixMs)`.
2. Вычислите прошедшее время в секундах: `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Начислите ресурсы: `resources += offlineSeconds * perSecond`.
4. Обновите отметку времени: `lastTickUnixMs = now`.

Затем в цикле `Update` остаётся начислять ресурсы в реальном времени, пока игрок находится в мире, по времени, прошедшему с последнего обновления.

## Рекомендации и частые ошибки [#tips-and-common-mistakes]

Для отсчёта реального времени используйте `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. Этот метод возвращает действительное время UTC внутри скрипта. Значение `Time.time` здесь не подходит, поскольку отсчитывает время с запуска игры и не учитывает время отсутствия игрока.

Сохраняйте прогресс при отдельных событиях, например при нажатии кнопки или покупке улучшения. `FileStorage.WriteFile` перезаписывает файл целиком, а размер файла учитывается в квоте, поэтому не вызывайте метод в каждом кадре. Скрипты никогда не получают `OnApplicationQuit`, поэтому надёжнее предусмотреть кнопку сохранения или запись раз в несколько минут.

Запишите в начало сохранения один байт с номером версии. При изменении формата это позволит незаметно для игрока преобразовать старые сохранения и сохранить прогресс. Используйте двоичный формат. Сериализаторам JSON на основе рефлексии нужна рефлексия, которая отключена, пока в `CCK Wasm Project Descriptor` не включён параметр Enable Reflection. К тому же обработка 17 байт двоичных данных требует гораздо меньше ресурсов, чем разбор текста. Храните количество ресурсов в `double` или целочисленном типе, поскольку `float` теряет точность при значениях свыше примерно 16 миллионов.

Перед каждым обращением к файлам проверяйте `StorageReady()`. Метод проверяет оба флага, `FileStorageApiAllowed` и `FileStorageReadRawFiles`, чтобы игра работала и в новом мире, и при отказе пользователя в доступе. Обрабатывайте также отсутствие файла. При первом запуске у игрока ещё нет сохранения, поэтому проверьте `FileExists` и начните игру с начального состояния. В текущей сборке игры при отсутствии файла `ReadFile` вызывает исключение вместо возврата пустого `CVRFile`. Скрипт отправляет запрос, если отсутствует хотя бы один из флагов, поскольку в текущей сборке для создания файла нужны оба (см. [Файловое хранилище](../../file-storage.md#differences-in-the-current-game-build)).

## Проверка в игре [#test-it]

1. Запустите Build & Test в окне сборки CCK. В запросе разрешений включите File Storage и Read User Files и убедитесь, что количество ресурсов растёт.
2. Нажмите Save, выйдите из мира, подождите минуту и вернитесь. За время отсутствия тоже должны начислиться ресурсы.
3. Нажмите Reset, чтобы удалить сохранение. Чтобы снова увидеть запрос разрешений, удалите файл мира `WasmPermissions.json`, как описано на странице [05: Блокнот с файловым хранилищем](../05-file-storage-notepad.md#where-the-note-is-saved).

## Валидатор [#validator]

Вставьте `Idle.cs` в [валидатор](../../validator.mdx) и выберите контекст **World**. В контекстах **Avatar** и **Prop** валидатор отметит `FileStorage` и `WorldPermissions` как API, доступные только в мирах.

## Варианты расширения [#extending-it]

| Что добавить | Как сделать |
| --- | --- |
| Несколько типов ресурсов | Запишите число типов одним байтом, затем пары `(tag, value)`, по одной на каждый тип. |
| Ресурсы за нажатия | Объедините с примером [Кликер](clicker.md). Метод `OnClicked` начисляет фиксированное количество ресурсов за нажатие, а `Update` продолжает пассивное накопление. |
| Улучшения с множителем `perSecond` | Храните уровни купленных улучшений в массиве `int[]` и пересчитывайте скорость при загрузке. |
| Таблица лидеров | Периодически рассылайте `resources` через `Networking.SendMessage` и подписывайте записи именами отправителей из `GetUsername()`. |

## Полный исходный код [#full-source]

Файл также можно скачать по ссылке [/assets/examples/world/Idle.cs](/assets/examples/world/Idle.cs).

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

API сохранения описан на странице [Файловое хранилище](../../file-storage.md), порядок запроса разрешений на странице [Разрешения мира](../../world-permissions.md), а упаковка двоичных данных на странице [BufferReader и BufferWriter](../../api/buffer-reader-writer.md).
