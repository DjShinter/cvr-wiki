---
title: RPG (одиночная игра)
description: Одиночная RPG для мира со здоровьем, опытом, уровнями и золотом. Порог опыта растёт с каждым уровнем, а прогресс сохраняется через FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Возьмите этот пример за основу одиночной RPG. В нём есть три кнопки действий (Attack, Heal, Rest) и четыре надписи с характеристиками (HP, Level, XP, Gold). Когда игрок набирает нужное количество опыта, его уровень автоматически повышается. Прогресс сохраняется через `FileStorage`. Для каждого мира выделено отдельное хранилище. Данные лежат на локальном клиенте, поэтому у каждого игрока своё сохранение. На основе этих характеристик можно добавить бои с противниками, инвентарь и задания. Скрипт работает в мире прежде всего потому, что ему нужен `FileStorage`.

## Настройка сцены

Создайте в мире Canvas с четырьмя надписями TMP (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) и надписью `statusLabel`, в которой будут отображаться результаты действий.

Привяжите три игровые кнопки Attack, Heal и Rest к методам `OnAttackClicked`, `OnHealClicked` и `OnRestClicked` соответственно, а кнопку Reset к `OnResetClicked`. У всех четырёх методов есть модификатор `public` и атрибут `[ExternallyVisible]`.

Добавьте компонент `RpgGame` на корневой объект мира, назначьте все надписи и задайте `saveFileName` (по умолчанию `rpg-save.bin`).

## Формат сохранения

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Сохранение занимает 25 байт. Данные упаковываются через `BufferWriter`, передаются как `w.Span` в `FileStorage.WriteFile` и считываются через `new BufferReader(file.Bytes)`. На каждое сохранение или загрузку приходится один вызов хоста через `FileStorage`.

## Как растёт порог опыта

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

При повышении уровня максимальный запас здоровья увеличивается на 10, здоровье полностью восстанавливается, а для следующего уровня требуется на 50 единиц опыта больше. Подберите значения под свою игру. Цикл `while` нужен на случай, когда игрок получает за раз столько опыта, что проходит сразу несколько порогов. Тогда применятся все повышения уровня.

## Советы и частые ошибки

В примере данные сохраняются при каждом нажатии, поскольку запись 25 байт обходится дёшево. В своей игре сохраняйте данные только при значимых изменениях состояния. Избегайте чтения и записи в `Update`. Запись в каждом кадре быстро исчерпает квоту. Проверять квоту через `FileStorage.GetTotalSize()` перед каждой записью тоже лишнее. При превышении квоты запись завершится ошибкой, о которой сообщит `catch`.

Метод `StorageReady()` проверяет оба разрешения, `FileStorageApiAllowed` и `FileStorageReadRawFiles`. Если хотя бы одного не хватает, скрипт отправляет запрос. В текущей сборке игры для создания файла сохранения нужны оба разрешения (см. [Файловое хранилище](../../file-storage.md#differences-in-the-current-game-build)).

Начните игру заново, если сохранение повреждено, отсутствует или имеет другую версию. Игрок потеряет прогресс, но сможет продолжить игру.

Храните состояние в значениях простых типов. `BufferWriter` компактно упаковывает `int` и `byte`, поэтому используйте собственные сериализуемые классы только тогда, когда они упрощают разработку. Храните здоровье целым числом. Так вы избежите проблем с точностью `float` и сэкономите байты. Сохраняйте снимок состояния. Если дописывать в файл каждое действие, он будет расти без ограничений. Для истории используйте события или отдельные журналы. Сериализаторы на основе рефлексии, такие как `Newtonsoft.Json`, здесь не подходят. В модуле рефлексия по умолчанию отключена, поэтому обычно используют `BufferWriter` и `BufferReader`.

Для случайных бросков указывайте полное имя `UnityEngine.Random.Range(...)`. Директива `using System;` делает доступным и `System.Random`.

## Валидатор

Вставьте `RpgGame.cs` в [валидатор](../../validator.mdx) и выберите контекст **World**. В контекстах **Avatar** и **Prop** валидатор укажет, что `FileStorage` и `WorldPermissions` доступны только в мирах.

## Как расширить пример

| Что добавить | Как сделать |
| --- | --- |
| Инвентарь | Используйте массив `int[] itemIds` или `byte[] itemCounts`. Сначала сериализуйте длину, затем байты массива. |
| Противники | Обрабатывайте ходы по примеру `TurnBasedGame`. За общее состояние отвечает мир, а за действия противника отвечает логика NPC. |
| Задания | Храните флаги заданий в массиве `byte[] questFlags`. Меняйте нужные биты, когда игрок подбирает предмет или посещает нужное место. |
| Многопользовательская игра | В примере [Сетевая RPG](networked-rpg.md) показано, как сделать из этой игры RPG для нескольких игроков в одном мире. |

## Полный исходный код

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

## По теме

API сохранений описан на странице [Файловое хранилище](../../file-storage.md), а упаковка двоичных данных на странице [BufferReader и BufferWriter](../../api/buffer-reader-writer.md). В [игре с пассивным накоплением ресурсов](idle.md) сохранение и загрузка устроены похожим образом, но учитывают прошедшее время.
