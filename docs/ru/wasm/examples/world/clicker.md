---
title: Кликер
description: Одиночный кликер для миров, в котором объекты сцены открываются при достижении заданных порогов счётчика.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "ad2093759bf5"
---

Это одиночный кликер для мира. Каждое нажатие кнопки увеличивает счётчик, а при достижении очередного заданного порога становится виден соответствующий `GameObject` (пьедестал, украшение или дверь). Состояние хранится локально без сетевого обмена, поэтому у каждого игрока свой счётчик. Таблица уровней настраивается в окне Inspector, состояние скрипта хранится в полях, а HUD обновляется только при изменении состояния. Скрипт не использует API, доступный только в мирах, поэтому работает и на предмете.

## Настройка сцены [#scene-setup]

1. Создайте Canvas в мировых координатах с двумя кнопками Click и Reset и двумя надписями `TextMeshProUGUI` для счётчика и подсказки.
2. Добавьте компонент `Clicker` на игровой объект мира и перетащите надписи в поля `Count Label` и `Hint Label`.
3. Назначьте в событии On Click () кнопки Click вызов `OnClicked`, а кнопки Reset вызов `OnResetClicked`.
4. Заполните массив `Tiers`. Для каждого уровня укажите порог `Threshold`, игровой объект в поле `Unlock`, который нужно показать, и поле `Label` для текста подсказки.
5. Сделайте игровые объекты уровней неактивными. Скрипт будет включать их по мере достижения соответствующих порогов счётчика.

## Код [#code]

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

Его также можно скачать по ссылке [/assets/examples/world/Clicker.cs](/assets/examples/world/Clicker.cs).

`Tier` представляет собой структуру с атрибутом `[Serializable]`. CCK генерирует код для сохранения её значений из окна Inspector, поэтому такие вложенные типы нужно объявлять как `partial`, как и сам компонент WASM. Без `partial` скрипт всё ещё компилируется, но код сохранения структуры не генерируется. Как только в `Tiers` появится хотя бы одна запись, сборка CCK прервётся с исключением `InvalidCastException` при сохранении значений из Inspector.

## Рекомендации и частые ошибки [#tips-and-common-mistakes]

При каждой загрузке `count` начинается с `0`. Чтобы задать начальное значение счётчика в Inspector, объявите поле как `[SerializeField] private int count;`, поскольку Unity не показывает закрытые поля с атрибутом `[WasmSerialized]`. Настраивайте уровни в окне Inspector. В этом и смысл таблицы: объекты можно назначить перетаскиванием, без создания записей из кода во время выполнения.

Меняйте объекты сцены только при переходе на другой уровень. Перебор массива уровней при каждом нажатии почти не требует ресурсов, а вызовы `SetActive` происходят только при расхождении `newUnlocked` и `unlockedIndex`. Таким образом, `SetActive(...)` вызывается один раз на переход между уровнями вместо каждого нажатия. Создавать `StringBuilder` при каждом нажатии тоже не требуется. Одной интерполяции строки на событие достаточно даже при тысячах нажатий в секунду.

Если нужно сохранять прогресс, не записывайте `count` в `FileStorage` при каждом нажатии. Сохраняйте данные при сбросе, открытии объекта или по таймеру после короткого бездействия, как в примере [игры с пассивным накоплением ресурсов](idle.md). Пока многопользовательского режима нет, оставьте счётчик локальным. В кликерах у каждого игрока обычно свой прогресс, а при сетевой синхронизации приходится решать, кто им управляет.

## Проверка [#test-it]

Выберите Build & Test в окне сборки CCK. Нажимайте кнопку, пока счётчик не превысит первый порог, и проверьте, что объект первого уровня появился, а подсказка сменилась подсказкой о следующем уровне. Нажмите Reset, чтобы снова скрыть все объекты. При каждой загрузке счётчик начинается с нуля, поскольку данные не сохраняются.

## Валидатор [#validator]

Вставьте `Clicker.cs` в [валидатор](../../validator.mdx) и выберите контекст **World**. Скрипт не использует API, доступный только в мирах, поэтому работает и на предмете.

## Варианты расширения примера [#extending-it]

Автокликер, который увеличивает счётчик с течением времени, приводит к механике [игры с пассивным накоплением ресурсов](idle.md). Чтобы за улучшение нужно было платить, вычитайте его стоимость из `count` при открытии и возвращайте её при сбросе. Для звукового отклика добавьте дочерний объект с компонентом `AudioSource` и воспроизведите аудиоклип в `OnClicked` (у `AudioSource.Play()` есть привязка).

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
