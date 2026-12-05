---
title: "Предмет: бросок игральной кости"
description: Игральная кость, которую бросает разместивший её игрок. Все в экземпляре мира видят один и тот же результат.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Этот предмет имитирует бросок игральной кости с настраиваемым числом граней и показывает, как поддерживать одинаковое состояние предмета у всех игроков. Бросать кость может только тот, кто её разместил. Результат рассылается через `Reliable`. Каждый зритель принимает только сообщения от игрока, разместившего предмет. Если у зрителя кость загрузится позже, его клиент запросит у этого игрока текущее значение на грани. Скрипт определяет, кто разместил предмет, через `WasmUtils.GetOwnerContext()`.

## Настройка сцены (корневой объект предмета)

На корневой GameObject предмета добавьте компонент `DiceRoller`. Для отображения выпавшего числа создайте дочерний объект с `TextMeshProUGUI` и назначьте его в `faceLabel`. При необходимости добавьте ещё один компонент TMP для сообщений о состоянии и назначьте его в `statusLabel`.

Добавьте `Button`, у которой событие `OnClick ()` вызывает `Roll()`, или `CVRInteractable` с операцией `MethodCall`, которая делает тот же вызов. Чтобы UnityEvent мог вызвать `Roll`, метод объявлен как `public` и помечен атрибутом `[ExternallyVisible]`. Подробнее об этом на странице [Перенастройка событий Unity](../../unity-events-rewiring.md).

## Основные фрагменты кода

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

Полное имя `UnityEngine.Random` нужно потому, что `using System;` также делает доступным `System.Random`.

## Протокол сообщений

| Тег | Имя | Отправитель и получатель | Блок данных |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | от игрока, разместившего предмет, всем или одному игроку по запросу | выпавшее число, `int` |
| 2 | `MSG_REQUEST` | от зрителя игроку, разместившему предмет | нет |

## Почему состоянием управляет игрок, разместивший предмет

Предмет есть в сцене у каждого зрителя, но менять его состояние должен только игрок, который его разместил. Если бы каждый клиент бросал кость сам, игроки видели бы разные числа. Когда кость бросает только разместивший её игрок и рассылает результат, все видят одно и то же число. Проверка отправителя при получении сообщения не даёт другим игрокам подделать результат.

## Синхронизация для зрителей, подключившихся позже

Если зритель присоединится к экземпляру мира после броска, предмет загрузится у него позже, чем у разместившего его игрока. К моменту рассылки виртуальной машины зрителя ещё не было. Поэтому зритель сам запрашивает результат, когда готов его принять. В `Start` клиент зрителя отправляет `MSG_REQUEST` на сетевой идентификатор игрока, разместившего предмет. Тот отвечает сообщением `MSG_RESULT` только отправителю запроса. Поскольку запрос идёт из виртуальной машины зрителя, к этому моменту она уже готова принять ответ.

## Советы и частые ошибки

Проверяйте, разместил ли локальный игрок предмет, через `WasmUtils.GetOwnerContext()`. При каждом входящем `MSG_RESULT` сверяйте отправителя с `Prop.GetCurrentProp().GetSpawner()`. Если пропустить эту проверку хотя бы для одного сообщения, которое меняет состояние, другие игроки смогут его изменить. Проверяйте и блок данных. Обработчик отбрасывает значения вне диапазона `1..sides`. Тип рассылки `Reliable` подходит для отдельных событий, таких как броски. Игрок сам запускает бросок, поэтому отправляйте сообщение один раз за бросок. В каждом `Update` отправлять его не нужно. При ответе на запрос укажите получателя через `new short[] { sender.GetNetworkId() }`, чтобы сообщение получил только он.

Вызов `prop.Destroy()` требует контекста владельца `Self`, поэтому на клиенте зрителя он вызовет исключение. Вызвать его может только виртуальная машина игрока, разместившего предмет.

Учитывайте границы диапазона `Random.Range`. Целочисленная перегрузка включает `min` и исключает `max`. Вызов `Random.Range(1, 7)` вернёт число от 1 до 6, поэтому в примере используется `sides + 1`.

## Валидатор

Вставьте `DiceRoller.cs` в [валидатор](../../validator.mdx) и выберите контекст **Prop**. Скрипт обходится без привязок, доступных только в мирах, поэтому проходит проверку и в контексте **World**.

## Как расширить пример

| Что добавить | Как сделать |
| --- | --- |
| Бросок нескольких костей | Бросьте N костей и отправьте результаты как `byte[]`. Метод `BufferWriter.Write(byte[])` сам запишет длину массива. |
| Кость с физикой | Вместо броска по кнопке бросьте кость с физикой и считайте верхнюю грань, когда кость остановится. |
| Анимация смены граней | Меняйте число на надписи в течение 200 мс, затем покажите результат. |
| История бросков | Храните последние 10 результатов в кольцевом буфере и выводите их во второй надписи. |

## Полный исходный код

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

## По теме

На странице [Контекст предмета](/wasm/examples/prop/) описаны возможности скриптов предметов. На странице [События](../../events.md#prop-events) приведены сигнатуры событий предметов, а на странице [Сетевой обмен](../../networking.md) разобраны `SendType` и выбор получателей.
