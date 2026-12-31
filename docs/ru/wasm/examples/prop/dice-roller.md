---
title: "Предмет: бросок игральной кости"
description: Игральную кость бросает игрок, который её разместил, а результат видят все игроки в экземпляре мира.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "791d921ed5c1"
---

Этот предмет представляет собой игральную кость с настраиваемым числом граней и служит простым примером синхронизации состояния предмета для всех игроков. Бросать кость может только игрок, который её разместил. Результат рассылается сообщением типа `Reliable`. Каждая копия предмета принимает результаты только от разместившего его игрока, а зритель, у которого предмет загрузился позже, запрашивает у него текущее число на грани.

## Настройка сцены [#scene-setup]

1. Создайте корневой объект предмета с компонентом `CVR Spawnable` и добавьте на него компонент `DiceRoller`.
2. Добавьте под корневой объект `Canvas` в мировых координатах с компонентом `TextMeshProUGUI` для отображения числа на грани и перетащите его в поле `Face Label`. Вторую надпись для поля `Status Label` можно добавить по желанию.
3. Задайте `Sides` (по умолчанию `6`).
4. Добавьте элемент управления для броска: `Button` на Canvas, в событии On Click () которого вызывается `Roll()`, либо `CVR Interactable` на коллайдере с действием, операция Method Call которого вызывает `DiceRoller.Roll`. Метод `Roll` объявлен как `public` и отмечен атрибутом `[ExternallyVisible]`. Для обоих вариантов вызова это необходимо (см. [Перенастройка событий Unity](../../unity-events-rewiring.md)).

## Основные части кода [#code-highlights]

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

Полное имя `UnityEngine.Random` указано потому, что директива `using System;` также вводит в область видимости имя `System.Random`.

## Протокол обмена сообщениями [#message-protocol]

| Тег | Имя | Отправитель и получатель | Блок данных |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | от игрока, разместившего предмет, всем или одному отправителю запроса | число на грани (`int`) |
| 2 | `MSG_REQUEST` | от зрителя игроку, разместившему предмет | отсутствует |

## Управление броском [#why-the-spawner-decides]

Копия предмета находится в сцене каждого зрителя, но менять его состояние должен только игрок, разместивший предмет. Если каждый клиент будет бросать кость самостоятельно, игроки увидят разные числа. Бросок на одном клиенте с последующей рассылкой результата обеспечивает одинаковое отображение у всех, а проверка отправителя при получении защищает от подделки результата другими игроками. Отправителя сообщения указывает сама игра, поэтому этим сведениям можно доверять.

## Поздняя загрузка у зрителей [#late-viewers]

Если зритель входит в экземпляр мира после броска, он загружает предмет позже игрока, который его разместил. К моменту рассылки результата копии предмета на клиенте зрителя ещё не было. Зритель сам запрашивает состояние, когда готов его принять. В `Start` копия предмета у зрителя отправляет `MSG_REQUEST` по сетевому идентификатору игрока, разместившего предмет, а тот отвечает сообщением `MSG_RESULT` только отправителю запроса. Запрос исходит от копии предмета на клиенте зрителя, поэтому поступить он может лишь после её запуска.

## Область применения [#where-it-works]

Скрипт предназначен для предмета. Он не использует API, доступный только в мирах, поэтому собирается и выполняется также в мире. Однако там `WasmUtils.GetOwnerContext()` возвращает `Any`, а `IsSpawner()` возвращает false на всех клиентах. Никто не сможет бросать кость, пока проверка игрока, разместившего предмет, не будет заменена собственной схемой управления общим состоянием, как в примере [06: Сетевой счётчик](../06-networked-counter.md). На аватаре скрипт не работает в текущей сборке игры (см. [Примеры скриптов для аватаров](../avatar/index.md)). На предмете он выполняется только у зрителей, чей фильтр контента Scripts разрешает запуск скриптов предмета. По умолчанию это игрок, разместивший предмет, и его друзья. Остальные видят кость без скрипта и не видят бросков.

## Проверка [#test-it]

В текущей сборке игры Build & Test не размещает предметы (ChilloutVR показывает «Loading local test prop», после чего ничего не появляется), поэтому загрузите предмет. Чтобы проверить сам бросок, достаточно разместить его на своём клиенте. Для проверки синхронизации войдите в тот же экземпляр мира со второго клиента. Игрок на нём должен быть в списке друзей первого игрока либо иметь значение Show у фильтра Scripts для предметов. В противном случае на втором клиенте копии скрипта не будет.

1. Разместите кость на первом клиенте и бросьте её. Оба клиента показывают одинаковое число.
2. Попробуйте бросить кость со второго клиента. В его строке состояния появится «only the spawner can roll», а число не изменится.
3. Повторно войдите в экземпляр мира со второго клиента. Его копия предмета сразу после загрузки покажет последнее число.

## Рекомендации и частые ошибки [#tips-and-common-mistakes]

Определяйте, разместил ли локальный игрок предмет, через `WasmUtils.GetOwnerContext()`, и при получении каждого `MSG_RESULT` сверяйте отправителя с `Prop.GetCurrentProp().GetSpawner()`. Без такой проверки любого сообщения, меняющего состояние, другие игроки смогут его изменить. Проверяйте и блок данных: обработчик отбрасывает значения за пределами `1..sides`. Для отдельных событий вроде броска подходит тип отправки `Reliable`. Поскольку бросок зависит от действий игрока, отправляйте сообщение один раз на бросок, а не при каждом `Update`. При ответе на запрос укажите получателя через `new short[] { sender.GetNetworkId() }`, чтобы ответ получил только он.

`Prop.Destroy()` работает только на клиенте игрока, разместившего предмет. На клиенте зрителя вызов приводит к исключению.

Учитывайте границы диапазона в `Random.Range`. Перегрузка для int включает `min` и исключает `max`, поэтому `Random.Range(1, 7)` возвращает числа от 1 до 6. По этой причине в примере используется `sides + 1`.

## Валидатор [#validator]

Вставьте скрипт в [валидатор](../../validator.mdx) и выберите контекст Prop. Скрипт не использует API, доступный только в мирах, поэтому также проходит проверку в контексте World.

## Варианты расширения примера [#extending-it]

| Расширение | Реализация |
| --- | --- |
| Бросок нескольких костей | Бросьте N костей и отправьте результаты как `byte[]`. Метод `BufferWriter.Write(byte[])` сам запишет длину массива. |
| Кость с физикой | Вместо броска по нажатию используйте кость с физикой и считывайте значение с верхней грани после её остановки. |
| Анимация броска | Перебирайте числа в надписи в течение 200 мс, затем покажите результат. |
| История бросков | Храните последние 10 результатов в кольцевом буфере и выводите их во второй надписи. |

## Полный исходный код [#full-source]

Скрипт предназначен для предмета. Его также можно скачать по ссылке [/assets/examples/prop/DiceRoller.cs](/assets/examples/prop/DiceRoller.cs).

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

Обзор возможностей приведён на странице [Контекст предмета](/wasm/examples/prop/), сигнатуры событий предметов на странице [События](../../events.md#prop-events), а сведения о `SendType` и выборе получателей сообщений на странице [Сетевой обмен](../../networking.md).
