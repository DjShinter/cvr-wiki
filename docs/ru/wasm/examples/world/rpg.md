---
title: Одиночная RPG
description: Одиночная RPG для миров с запасом здоровья, опытом, уровнями, золотом, растущим порогом опыта и сохранениями через FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "170fd737bfe1"
---

Этот пример представляет собой простую основу для RPG. В игре есть три кнопки действий (Attack, Heal, Rest) и четыре показателя (HP, Level, XP, Gold). Когда игрок набирает достаточно опыта, уровень повышается автоматически, а сохранения записываются через `FileStorage`. Хранилище выделяется отдельно для каждого мира, а содержимое файлов зависит от локального клиента, поэтому у каждого игрока собственное сохранение. На основе уже реализованной системы характеристик можно добавить встречи с противниками, инвентарь и задания. Пример работает только в мире, поскольку использует `FileStorage`. В предмете вызовы API сохранения не дают эффекта.

## Настройка сцены [#scene-setup]

Создайте в мире Canvas с четырьмя надписями TMP (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) и надписью `statusLabel` для сообщений о результатах действий.

Добавьте три игровые кнопки Attack, Heal и Rest и привяжите к ним методы `OnAttackClicked`, `OnHealClicked` и `OnRestClicked` соответственно. Для кнопки Reset назначьте `OnResetClicked`. Все четыре метода объявлены с модификатором `public` и атрибутом `[ExternallyVisible]`.

Добавьте компонент `RpgGame` на игровой объект в мире, перетащите в его поля все надписи и задайте `Save File Name` (по умолчанию `rpg-save.bin`).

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

Сохранение занимает 25 байт. При записи скрипт упаковывает данные через `BufferWriter` и передаёт их в виде `w.Span` методу `FileStorage.WriteFile`. При чтении данные разбираются с помощью `new BufferReader(file.Bytes)`. На каждую операцию сохранения или загрузки приходится один вызов `FileStorage`.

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

При повышении уровня максимальный запас здоровья увеличивается на 10, здоровье полностью восстанавливается, а порог опыта для следующего уровня растёт на 50. Подберите значения с учётом баланса игры. Цикл `while` нужен для случаев, когда за одно начисление игрок получает достаточно опыта сразу для нескольких уровней: каждое повышение применяется последовательно.

## Рекомендации и частые ошибки [#tips-and-common-mistakes]

В примере каждое нажатие кнопки вызывает сохранение, поскольку запись 25 байт за одно нажатие требует мало ресурсов. В общем случае сохраняйте данные только при значимых изменениях состояния и избегайте чтения и записи в `Update`. Запись на диск в каждом кадре увеличивает время кадра и расходует лимит времени выполнения скрипта. Квота учитывает только размер файлов, поэтому повторная запись одного небольшого файла её не исчерпывает. Вызывать `FileStorage.GetTotalSize()` для проверки квоты при каждом сохранении тоже не нужно. Попытка записи сверх квоты завершится ошибкой, о которой сообщит блок `catch`.

Метод `StorageReady()` проверяет оба разрешения, `FileStorageApiAllowed` и `FileStorageReadRawFiles`. Если хотя бы одно отсутствует, скрипт отправляет запрос, поскольку в текущей сборке игры для создания файла сохранения нужны оба (см. [Файловое хранилище](../../file-storage.md#differences-in-the-current-game-build)).

Если файл повреждён, отсутствует или имеет другую версию формата, начните игру с начального состояния. Прогресс игрока при этом теряется, но игра остаётся доступной.

Храните состояние в значениях примитивных типов. Значения `int` и `byte` компактно упаковываются с помощью `BufferWriter`, поэтому используйте собственные сериализуемые классы лишь там, где они действительно упрощают разработку. Храните здоровье в целочисленном типе вместо `float`, чтобы избежать ошибок точности и сэкономить место. Записывайте снимок состояния, чтобы размер файла не рос без ограничений, как, например, при добавлении записи о каждом действии. Историю можно восстановить по событиям или отдельным журналам. Сериализаторы на основе рефлексии, такие как `Newtonsoft.Json`, здесь не подходят, поскольку рефлексия отключена, пока в `CCK Wasm Project Descriptor` не включён параметр Enable Reflection. Обычно для записи и чтения используют `BufferWriter` и `BufferReader`.

Для получения случайных чисел вызывайте `UnityEngine.Random.Range(...)` с полным именем пространства имён, поскольку директива `using System;` также добавляет в область видимости `System.Random`.

## Проверка в игре [#test-it]

1. Запустите Build & Test в окне сборки CCK и в запросе разрешений включите File Storage и Read User Files.
2. Нажимайте Attack до повышения уровня, затем нажмите Heal и Rest.
3. Повторно войдите в мир. Уровень, опыт и золото должны восстановиться из сохранения.
4. Нажмите Reset, чтобы начать игру заново. Чтобы снова увидеть запрос разрешений, удалите файл мира `WasmPermissions.json`, как описано на странице [05: Блокнот с файловым хранилищем](../05-file-storage-notepad.md#where-the-note-is-saved).

## Валидатор [#validator]

Вставьте `RpgGame.cs` в [валидатор](../../validator.mdx) и выберите контекст **World**. В контекстах **Avatar** и **Prop** валидатор отметит `FileStorage` и `WorldPermissions` как API, доступные только в мирах.

## Варианты расширения [#extending-it]

| Что добавить | Как сделать |
| --- | --- |
| Инвентарь | Используйте массив `int[] itemIds` или `byte[] itemCounts`. Сериализуйте сначала длину массива, затем его байты. |
| Противники | Обрабатывайте действия по схеме управления состоянием из `TurnBasedGame`. Роль владельца играет мир, а роль противника выполняет логика NPC. |
| Задания | Используйте массив `byte[] questFlags`, в котором нужные биты меняются, когда игрок подбирает предмет или посещает определённое место. |
| Многопользовательская игра | Пример [Сетевая RPG](networked-rpg.md) показывает, как расширить эту игру до RPG для нескольких игроков в одном мире. |

## Полный исходный код [#full-source]

Файл также можно скачать по ссылке [/assets/examples/world/RpgGame.cs](/assets/examples/world/RpgGame.cs).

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

На странице [Файловое хранилище](../../file-storage.md) описан API сохранения, а на странице [BufferReader и BufferWriter](../../api/buffer-reader-writer.md) разобрана упаковка двоичных данных. В примере [игры с пассивным накоплением ресурсов](idle.md) применяется похожая схема сохранения и загрузки с учётом прошедшего времени.
