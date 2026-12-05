---
title: Кликер
description: Одиночный кликер для миров, в котором объекты в сцене открываются при достижении заданного числа нажатий.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Кнопка увеличивает счётчик. Когда он достигает заданного порога, в сцене появляется соответствующий `GameObject`, например подставка, украшение или дверь. Состояние хранится локально и не передаётся по сети, поэтому у каждого игрока свой счётчик. Уровни настраиваются в Inspector, состояние хранится в полях с атрибутом `[WasmSerialized]`, а HUD обновляется только при изменении состояния.

## Настройка сцены

Создайте в мире Canvas с двумя кнопками, Click (`onClick` → `OnClicked`) и Reset (`onClick` → `OnResetClicked`), и двумя компонентами `TextMeshProUGUI` с именами `countLabel` и `hintLabel`.

Добавьте компонент `Clicker` на корневой объект мира, назначьте оба компонента TMP и заполните массив `tiers[]` в Inspector. Для каждого уровня укажите `GameObject`, видимость которого нужно менять, порог и понятную игроку надпись. Изначально отключите GameObject всех уровней. Скрипт включит их, когда счётчик достигнет нужных порогов.

## Код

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

Исходный файл `examples/world/Clicker.cs`.

`Tier` представляет собой структуру с атрибутом `[Serializable]` и полями типов `GameObject` и `string`. Генератор кода CCK создаёт для неё код сериализации. Объявляйте такие вложенные типы с модификатором `partial`, чтобы к ним могла присоединиться сгенерированная часть.

## Советы и частые ошибки

Оставьте у поля `count` атрибут `[WasmSerialized]`, чтобы начальное значение из Inspector было доступно во время выполнения. Настраивайте уровни в Inspector. Так вы сможете перетаскивать объекты прямо в поля массива и обойдётесь без создания записей из кода во время выполнения.

Меняйте объекты сцены только при переходе на другой уровень. Перебор массива уровней при каждом нажатии почти ничего не стоит модулю WASM. Вызовы `SetActive` выполняются только тогда, когда `newUnlocked` отличается от `unlockedIndex`. Вызов `SetActive(...)` нужен при переходе между уровнями, а не при каждом нажатии. Создавать `StringBuilder` для каждого нажатия тоже не нужно. Одной интерполяции строки на событие хватит даже при тысячах нажатий в секунду.

Если хотите сохранять прогресс, записывайте `count` в `FileStorage` при сбросе, открытии объекта или после короткой паузы, как в примере [Игра с пассивным накоплением ресурсов](idle.md). В одиночной игре оставьте счётчик локальным. В кликерах прогресс обычно личный, а при синхронизации пришлось бы решать, кто им управляет.

## Валидатор

Вставьте `Clicker.cs` в [валидатор](../../validator.mdx) и выберите контекст **World**. Скрипт обходится без привязок, доступных только в мирах, поэтому будет работать и на предмете.

## Как расширить пример

Если добавить автокликер, который увеличивает счётчик со временем, получится механика из примера [Игра с пассивным накоплением ресурсов](idle.md). Чтобы улучшения стоили очков, вычитайте стоимость из `count` при открытии улучшения и возвращайте её при сбросе. Для звукового отклика добавьте дочерний объект с `AudioSource` и воспроизводите аудиоклип в `OnClicked` (у `AudioSource.Play()` есть привязка).

## Полный исходный код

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
