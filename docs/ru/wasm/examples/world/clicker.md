---
title: Кликер
description: Одиночный кликер для миров, в котором объекты сцены открываются по мере того, как счётчик нажатий достигает заданных порогов.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Каждое нажатие кнопки увеличивает счётчик, а при достижении очередного заданного порога становится виден соответствующий `GameObject`, например подставка, украшение или дверь. У каждого игрока свой счётчик, поскольку всё состояние хранится локально и сетевого обмена нет. Таблица уровней настраивается в окне Inspector, состояние хранится в полях с атрибутом `[WasmSerialized]`, а HUD обновляется только при изменении состояния.

## Настройка сцены [#scene-setup]

Создайте в мире Canvas с кнопками «Нажать» (`onClick` → `OnClicked`) и «Сбросить» (`onClick` → `OnResetClicked`). Добавьте два компонента `TextMeshProUGUI` с именами `countLabel` и `hintLabel`.

Добавьте компонент `Clicker` на корневой объект мира, перетащите оба текстовых компонента в соответствующие поля и заполните массив `tiers[]` в окне Inspector. Для каждого уровня укажите `GameObject`, который нужно открыть, порог счётчика и понятную игроку надпись. Оставьте объекты уровней неактивными, чтобы скрипт включал их по мере достижения порогов.

## Устройство скрипта [#code]

```csharp
public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    // Start, OnResetClicked, ApplyTiers and the label helpers are in the full source below.
}
```

Код примера находится в файле `examples/world/Clicker.cs`.

Для структуры `Tier` с атрибутом `[Serializable]` и полями типов `GameObject` и `string` генератор CCK создаёт код сериализации. Объявляйте такие вложенные типы с модификатором `partial`, чтобы сгенерированный код стал частью того же типа.

## Рекомендации и частые ошибки [#tips-and-common-mistakes]

Сохраните у поля `count` атрибут `[WasmSerialized]`, чтобы при запуске скрипт получал начальное значение из окна Inspector. Заполняйте таблицу уровней в окне Inspector, где объекты можно назначать перетаскиванием. Так скрипт получает готовые записи и не создаёт их во время выполнения.

Меняйте состояние объектов сцены только при переходе на другой уровень. Перебор массива уровней при каждом нажатии почти не нагружает модуль WASM, а обращения к `SetActive` происходят только при расхождении `newUnlocked` и `unlockedIndex`. Таким образом, `SetActive(...)` вызывается один раз на переход между уровнями. Отдельный `StringBuilder` для каждого нажатия не нужен, поскольку одной интерполяции строки на событие достаточно даже при тысячах нажатий в секунду.

Если нужно сохранять прогресс, избегайте записи `count` в `FileStorage` при каждом нажатии. Сохраняйте данные при сбросе, при открытии объекта или по таймеру после короткого бездействия, как в примере [игры с пассивным накоплением ресурсов](idle.md). Пока в игре нет многопользовательского режима, оставьте счётчик локальным. В кликерах у каждого игрока обычно свой прогресс, а при сетевой синхронизации пришлось бы определять, кто им управляет.

## Валидатор [#validator]

Вставьте `Clicker.cs` в [валидатор](../../validator.mdx) и выберите контекст **World**. Этот скрипт будет работать и на предмете, поскольку он не пользуется привязками, доступными только в мирах.

## Варианты расширения примера [#extending-it]

Если добавить автокликер, который со временем увеличивает счётчик, получится механика [игры с пассивным накоплением ресурсов](idle.md). Чтобы за улучшения можно было платить очками, вычитайте их стоимость из `count` при открытии и возвращайте очки при сбросе. Для звукового отклика добавьте дочерний объект с компонентом `AudioSource` и воспроизводите аудиоклип в `OnClicked`. У метода `AudioSource.Play()` есть привязка.

## Полный исходный код [#full-source]

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    void Start()
    {
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        unlockedIndex = -1;
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    private void ApplyTiers(bool force = false)
    {
        if (tiers == null) return;
        int newUnlocked = unlockedIndex;
        for (int i = 0; i < tiers.Length; i++)
        {
            if (count >= tiers[i].threshold) newUnlocked = i;
        }
        if (newUnlocked == unlockedIndex && !force) return;

        for (int i = 0; i < tiers.Length; i++)
        {
            if (tiers[i].unlock == null) continue;
            tiers[i].unlock.SetActive(i <= newUnlocked);
        }
        unlockedIndex = newUnlocked;
        RefreshHintLabel();
    }

    private void RefreshCountLabel()
    {
        if (countLabel != null) countLabel.text = $"{count}";
    }

    private void RefreshHintLabel()
    {
        if (hintLabel == null || tiers == null) return;
        int next = unlockedIndex + 1;
        if (next >= tiers.Length)
        {
            hintLabel.text = "All unlocked!";
            return;
        }
        int need = tiers[next].threshold - count;
        hintLabel.text = need > 0
            ? $"{need} more for \"{tiers[next].label}\""
            : $"Next: {tiers[next].label}";
    }
}
```
