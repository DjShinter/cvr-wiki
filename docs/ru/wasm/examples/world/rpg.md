---
title: Одиночная RPG
description: Пример одиночной RPG для мира с учётом здоровья, опыта, уровня и золота, растущим порогом опыта и сохранением через FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Этот пример служит основой для одиночной RPG. В интерфейсе есть три кнопки действий (Attack, Heal, Rest) и четыре показателя (HP, Level, XP, Gold), а уровень повышается автоматически, как только игрок набирает достаточно опыта. Скрипт сохраняет прогресс через `FileStorage`. У каждого мира своё хранилище, но файлы находятся на локальном клиенте, поэтому у каждого игрока своё сохранение. На основе уже реализованной системы характеристик можно добавить бои с противниками, инвентарь и задания. Скрипт рассчитан на работу в мире прежде всего потому, что ему нужен `FileStorage`.

## Настройка сцены [#scene-setup]

Создайте в сцене мира Canvas с четырьмя текстовыми элементами TMP для характеристик (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) и ещё одним элементом `statusLabel` для сообщений о результате действий.

Добавьте три игровые кнопки Attack, Heal и Rest и назначьте им соответственно методы `OnAttackClicked`, `OnHealClicked` и `OnRestClicked`. Для кнопки Reset назначьте `OnResetClicked`. Все четыре метода объявлены с модификатором `public` и атрибутом `[ExternallyVisible]`.

Добавьте компонент `RpgGame` на корневой объект мира, укажите в нём ссылки на все текстовые элементы и задайте имя файла в поле `saveFileName` (по умолчанию `rpg-save.bin`).

## Формат сохранения [#save-format]

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Сохранение занимает 25 байт. При записи скрипт упаковывает данные с помощью `BufferWriter` и передаёт `w.Span` в `FileStorage.WriteFile`, а после чтения разбирает данные с помощью `new BufferReader(file.Bytes)`. На саму запись или чтение данных приходится по одному вызову хоста через `FileStorage`.

## Рост порога опыта [#level-up-curve]

```csharp
private void AddXp(int amount)
{
    xp += amount;
    while (xp >= xpForNext)
    {
        xp -= xpForNext;
        level++;
        maxHp += 10;
        hp = maxHp;
        xpForNext = 100 + (level - 1) * 50;
    }
}
```

При каждом повышении уровня максимальный запас здоровья увеличивается на 10, здоровье полностью восстанавливается, а порог следующего уровня растёт на 50 единиц опыта. Подберите значения с учётом баланса игры. Если за одно начисление игрок получает достаточно опыта для нескольких уровней, цикл `while` последовательно применяет все повышения.

## Рекомендации и частые ошибки [#tips-and-common-mistakes]

В этом примере скрипт сохраняет прогресс после каждого действия, поскольку запись всего 25 байт за одно нажатие обходится дёшево. В общем случае сохраняйте данные только при существенных изменениях состояния и никогда не читайте и не записывайте их в `Update`. Покадровая запись не даёт пользы и быстро исчерпывает квоту. Проверять её через `FileStorage.GetTotalSize()` при каждом сохранении тоже не нужно, поскольку попытка записать данные сверх квоты завершится ошибкой, о которой сообщит блок `catch`.

Метод `StorageReady()` проверяет разрешения `FileStorageApiAllowed` и `FileStorageReadRawFiles`. Если хотя бы одно из них не выдано, скрипт отправляет запрос, поскольку в текущей сборке игры файл сохранения можно создать только при наличии обоих разрешений (см. раздел [об отличиях текущей сборки](../../file-storage.md#differences-in-the-current-game-build)).

Если файл сохранения отсутствует, повреждён или имеет другую версию формата, сбрасывайте состояние игры до начального. Накопленный прогресс при этом теряется, но игрок может продолжить игру.

Храните состояние в значениях примитивных типов. `BufferWriter` компактно упаковывает `int` и `byte`, поэтому добавляйте собственные сериализуемые классы лишь там, где они упрощают разработку. Храните здоровье в виде целого числа, чтобы избежать ошибок из-за ограниченной точности `float` и уменьшить объём данных. Записывайте снимок состояния, чтобы файл не рос без ограничений, как при добавлении записи о каждом действии. Историю можно восстановить по событиям или отдельным журналам. Сериализаторы на основе рефлексии, например `Newtonsoft.Json`, не подходят, поскольку рефлексия в модуле по умолчанию отключена. Для записи и чтения обычно используют `BufferWriter` и `BufferReader`.

Чтобы получить случайное число, вызывайте `UnityEngine.Random.Range(...)` с явным указанием пространства имён, поскольку директива `using System;` также вводит в область видимости `System.Random`.

## Валидатор [#validator]

Вставьте код из `RpgGame.cs` в [валидатор](../../validator.mdx), выбрав контекст **World**. При выборе **Avatar** или **Prop** валидатор отметит обращения к `FileStorage` и `WorldPermissions`, поскольку эти API доступны только в мирах.

## Варианты расширения [#extending-it]

| Что добавить | Как сделать |
| --- | --- |
| Инвентарь | Используйте массив `int[] itemIds` или `byte[] itemCounts`. Сначала сериализуйте длину, затем байты массива. |
| Противники | Обрабатывайте ходы по примеру `TurnBasedGame`. За общее состояние отвечает мир, а за действия противника отвечает логика NPC. |
| Задания | Храните флаги заданий в массиве `byte[] questFlags`. Меняйте нужные биты, когда игрок подбирает предмет или посещает нужное место. |
| Многопользовательская игра | В примере [Сетевая RPG](networked-rpg.md) показано, как сделать из этой игры RPG для нескольких игроков в одном мире. |

## Полный исходный код [#full-source]

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class RpgGame : WasmBehaviour
{
    public TextMeshProUGUI hpLabel;
    public TextMeshProUGUI levelLabel;
    public TextMeshProUGUI xpLabel;
    public TextMeshProUGUI goldLabel;
    public TextMeshProUGUI statusLabel;
    public string saveFileName = "rpg-save.bin";

    [WasmSerialized] private int  maxHp = 100;
    [WasmSerialized] private int  hp;
    [WasmSerialized] private int  level = 1;
    [WasmSerialized] private int  xp;
    [WasmSerialized] private int  gold;
    [WasmSerialized] private int  xpForNext = 100;
    [WasmSerialized] private bool loaded;
    [WasmSerialized] private bool permissionRequested;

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
            InitializeFresh();
            Refresh();
            return;
        }
        Load();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady() && !loaded)
        {
            Load();
            Refresh();
        }
    }

    // --- gameplay buttons ---

    [ExternallyVisible]
    public void OnAttackClicked()
    {
        int roll = UnityEngine.Random.Range(1, 11); // 1..10 damage
        int xpGain = UnityEngine.Random.Range(10, 26);
        int goldGain = UnityEngine.Random.Range(0, 8);
        AddXp(xpGain);
        gold += goldGain;
        SetStatus($"hit for {roll}. +{xpGain} xp, +{goldGain} gp");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnHealClicked()
    {
        int cost = 10;
        if (gold < cost) { SetStatus("not enough gold"); return; }
        gold -= cost;
        hp = Mathf.Min(maxHp, hp + 30);
        SetStatus($"healed (-{cost} gp)");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnRestClicked()
    {
        hp = maxHp;
        SetStatus("fully rested");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        InitializeFresh();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); }
        Refresh();
        SetStatus("reset");
    }

    // --- state math ---

    private void InitializeFresh()
    {
        maxHp = 100; hp = maxHp;
        level = 1; xp = 0; gold = 0; xpForNext = 100;
        loaded = true;
    }

    private void AddXp(int amount)
    {
        xp += amount;
        while (xp >= xpForNext)
        {
            xp -= xpForNext;
            level++;
            maxHp += 10;
            hp = maxHp;
            xpForNext = 100 + (level - 1) * 50;
        }
    }

    // --- persistence ---

    private void Save()
    {
        if (!StorageReady()) return;
        try
        {
            using var w = new BufferWriter(48);
            w.Write(SAVE_VERSION);
            w.Write(maxHp);
            w.Write(hp);
            w.Write(level);
            w.Write(xp);
            w.Write(gold);
            w.Write(xpForNext);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName)) { InitializeFresh(); return; }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 25) { InitializeFresh(); return; }
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) { InitializeFresh(); return; }
            r.Read(out int mHp);
            r.Read(out int curHp);
            r.Read(out int lvl);
            r.Read(out int x);
            r.Read(out int g);
            r.Read(out int xNext);
            maxHp = mHp; hp = curHp; level = lvl; xp = x; gold = g; xpForNext = xNext;
            loaded = true;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); InitializeFresh(); }
    }

    // --- UI ---

    private void Refresh()
    {
        if (hpLabel != null)    hpLabel.text    = $"HP {hp} / {maxHp}";
        if (levelLabel != null) levelLabel.text = $"Lvl {level}";
        if (xpLabel != null)    xpLabel.text    = $"XP {xp} / {xpForNext}";
        if (goldLabel != null)  goldLabel.text  = $"GP {gold}";
    }

    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## См. также [#related]

API сохранений описан на странице [«Файловое хранилище»](../../file-storage.md), а упаковка двоичных данных разобрана на странице [«BufferReader и BufferWriter»](../../api/buffer-reader-writer.md). Похожая схема сохранения и загрузки применяется в [игре с пассивным накоплением ресурсов](idle.md), где она учитывает прошедшее время.
