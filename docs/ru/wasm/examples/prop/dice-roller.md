---
title: "Предмет: бросок игральной кости"
description: Игральную кость бросает игрок, который её разместил, а результат броска видят все игроки в экземпляре мира.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Пример с игральной костью показывает, как поддерживать одинаковое состояние предмета у всех игроков, и позволяет настроить число граней. Кость бросает только игрок, разместивший предмет. Результат рассылается с типом передачи `Reliable`, причём зрители принимают результат только от игрока, разместившего предмет. Если копия кости у зрителя загрузится позже, его клиент запросит у этого же игрока текущее число на грани. Скрипт определяет, кто разместил предмет, вызовом `WasmUtils.GetOwnerContext()`.

## Настройка корневого объекта предмета [#scene-setup-prop-root]

Добавьте компонент `DiceRoller` на корневой игровой объект предмета, а на дочернем объекте разместите компонент `TextMeshProUGUI` для вывода выпавшего числа и назначьте его в поле `faceLabel`. Если нужно выводить сообщения о состоянии, добавьте ещё один компонент TMP и назначьте его в поле `statusLabel`.

Добавьте компонент `Button` и настройте событие `OnClick ()` на вызов `Roll()` либо добавьте компонент `CVRInteractable` с операцией `MethodCall`, которая делает тот же вызов. Чтобы метод `Roll` можно было вызвать из события UnityEvent, он объявлен с модификатором `public` и помечен атрибутом `[ExternallyVisible]`. Эти требования описаны на странице [Перенастройка событий Unity](../../unity-events-rewiring.md).

## Основные фрагменты кода [#code-highlights]

```csharp
[ExternallyVisible]
public void Roll()
{
    if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
    int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
    ApplyResult(face);
    SendResult(face, null);
}

private bool IsSpawner()
{
    // Ownership context is "Self" on the spawner's client for prop VMs.
    return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
}
```

Тип `UnityEngine.Random` указан полным именем, поскольку директива `using System;` вводит в область видимости и тип `System.Random`.

## Протокол сообщений [#message-protocol]

| Тег | Имя | Отправитель и получатель | Блок данных |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | от игрока, разместившего предмет, всем или одному игроку по запросу | выпавшее число, `int` |
| 2 | `MSG_REQUEST` | от зрителя игроку, разместившему предмет | нет |

## Почему состоянием управляет игрок, разместирисутствует в сцене каждого зрителя, его состояние должен менять только игрок, который его разместил. Если бы бросок рассчитывался отдельно на каждом клиенте, игроки видели бы разные числа. Когда кость бросает один игрок и рассылает результат, все видят одно и то же число, а проверка отправителя при приёме сообщения защищает результат от подделки другими игроками. [#why-spawner-authoritative]

## Синхронизация при позднем подключении [#late-viewer-re-sync]

Если зритель присоединяется к экземпляру мира после броска, предмет загружается у него позже, чем у игрока, разместившего предмет. К моменту рассылки виртуальная машина зрителя ещё не запущена, поэтому текущее число на грани запрашивает сам клиент зрителя. В `Start` он отправляет `MSG_REQUEST` по сетевому идентификатору игрока, разместившего предмет, а тот отвечает сообщением `MSG_RESULT` только отправителю запроса. Сам факт получения запроса означает, что виртуальная машина зрителя уже запущена и может принять ответ.

## Рекомендации и частые ошибки [#tips-and-common-mistakes]

Определяйте через `WasmUtils.GetOwnerContext()`, разместил ли предмет локальный игрок, и при каждом входящем `MSG_RESULT` сверяйте отправителя с результатом `Prop.GetCurrentProp().GetSpawner()`. Если хотя бы одно сообщение об изменении состояния обрабатывается без такой проверки, другие игроки смогут изменить состояние предмета. Проверяйте и блок данных, как это делает обработчик, отбрасывая числа за пределами `1..sides`. Тип передачи `Reliable` подходит для отдельных событий вроде броска. Поскольку бросок запускает игрок, отправляйте результат один раз за бросок и не дублируйте его при каждом вызове `Update`. При ответе на запрос передайте `new short[] { sender.GetNetworkId() }`, чтобы результат получил только отправитель запроса.

Для вызова `prop.Destroy()` нужен контекст владельца `Self`. В контексте предмета он есть только у виртуальной машины игрока, разместившего предмет, а на клиенте зрителя вызов приводит к исключению.

Целочисленная перегрузка `Random.Range` включает нижнюю границу `min` и исключает верхнюю границу `max`. Вызов `Random.Range(1, 7)` возвращает числа от 1 до 6 включительно, поэтому верхняя граница в примере равна `sides + 1`.

## Валидатор [#validator]

Вставьте код из `DiceRoller.cs` в [валидатор](../../validator.mdx) и выберите контекст **Prop**. Скрипту не нужны привязки, доступные только в мирах, поэтому он проходит проверку и в контексте **World**.

## Варианты расширения [#extending-it]

| Что добавить | Как сделать |
| --- | --- |
| Бросок нескольких костей | Бросьте N костей и отправьте результаты как `byte[]`. Метод `BufferWriter.Write(byte[])` сам запишет длину массива. |
| Кость с физикой | Вместо броска по кнопке бросьте кость с физикой и считайте верхнюю грань, когда кость остановится. |
| Анимация смены граней | Меняйте число на надписи в течение 200 мс, затем покажите результат. |
| История бросков | Храните последние 10 результатов в кольцевом буфере и выводите их во второй надписи. |

## Полный исходный код [#full-source]

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class DiceRoller : WasmBehaviour
{
    public TextMeshProUGUI faceLabel;
    public TextMeshProUGUI statusLabel;
    public int sides = 6;

    [WasmSerialized] private int lastRoll = 0;

    private const byte MSG_RESULT = 1;
    private const byte MSG_REQUEST = 2;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
        // A viewer whose copy of the prop just loaded asks the spawner for the current face.
        if (!IsSpawner()) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    // Called from a Unity Button.onClick on the prop.
    [ExternallyVisible]
    public void Roll()
    {
        if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
        int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
        ApplyResult(face);
        SendResult(face, null);
    }

    private void ApplyResult(int face)
    {
        lastRoll = face;
        Refresh();
        SetStatus($"rolled {face}");
    }

    private void SendResult(int face, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_RESULT);
        w.Write(face);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (IsSpawner() && lastRoll > 0) SendResult(lastRoll, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_RESULT) return;

        // Accept results only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int face);
        if (face < 1 || face > sides) return;
        ApplyResult(face);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }

    private bool IsSpawner()
    {
        // Ownership context is "Self" on the spawner's client for prop VMs.
        return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    private void Refresh()
    {
        if (faceLabel != null) faceLabel.text = lastRoll > 0 ? $"{lastRoll}" : "-";
    }

    private void SetStatus(string s)
    {
        if (statusLabel != null) statusLabel.text = s;
    }
}
```

## См. также [#related]

Возможности скриптов предметов перечислены на странице [Контекст предмета](/wasm/examples/prop/), а сигнатуры их событий приведены на странице [События](../../events.md#prop-events). Подробности о `SendType` и выборе получателей приведены на странице [Сетевой обмен](../../networking.md).
