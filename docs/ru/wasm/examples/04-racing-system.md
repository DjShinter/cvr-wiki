---
title: "04: Круговая гонка"
description: "Гонка в мире с заданным порядком прохождения контрольных точек, счётчиком кругов, учётом лучшего времени, HUD и возможностью сбросить заезд."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Круговую гонку в мире обслуживают два компонента WASM. Компонент `Checkpoint` на триггере каждой контрольной точки получает игровое событие `OnPlayerTriggerEnter` и сообщает общему компоненту `RaceController`, когда точку пересекает локальный игрок. Контроллер проверяет порядок прохождения точек и ведёт учёт текущего круга и лучшего времени, обновляя надписи TMP в HUD.

## Настройка сцены мира [#scene-setup-world-context]

1. Соберите иерархию трассы. Создайте в мире корневой игровой объект `Race` с компонентом `RaceController`, а под ним разместите `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2` и остальные объекты, по одному на каждую контрольную точку трассы. Добавьте на каждый из них `BoxCollider` или другой примитивный коллайдер с `Is Trigger = true` и подберите размеры так, чтобы игрок на трассе проходил через коллайдер. Затем добавьте на каждую точку компонент `Checkpoint` и укажите корневой объект гонки в поле `Race Controller`. Задайте в поле `Index` значение `0` для линии старта и финиша, а остальным точкам присвойте значения `1`, `2` и далее в порядке прохождения круга.

2. Добавьте HUD. Разместите `Canvas` в мировых координатах на корневом объекте трассы или на табло рядом с ней. Создайте под ним дочерние объекты с компонентами `TextMeshProUGUI` для номера круга, текущего времени, лучшего времени круга и, если нужно, строки состояния. Назначьте эти надписи в соответствующие поля `lapLabel`, `timeLabel`, `bestLabel` и `statusLabel` компонента `RaceController`. Перетащите компоненты контрольных точек в список `orderedCheckpoints` в порядке прохождения круга, начиная с линии старта и финиша. Укажите количество кругов в поле `totalLaps`, где по умолчанию задано `3`.

3. Установите компонент `CCKWasmProjectDescriptor` на корневом объекте мира.

## Checkpoint [#checkpoint]

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Checkpoint : WasmBehaviour
{
    public RaceController raceController;
    public int index;

    // Game event: fires on this behaviour when a player enters this trigger.
    // Player colliders never reach Unity's OnTriggerEnter(Collider).
    public void OnPlayerTriggerEnter(Player player)
    {
        if (raceController == null || player == null) return;
        Player me = LocalPlayer.PlayerObject;
        if (me == null || player != me) return;
        raceController.ReportCheckpoint(index);
    }
}
```

Для коллайдеров игроков компонент WASM не получает событие Unity `OnTriggerEnter(Collider)`. Когда в триггер входит коллайдер с тегом `LocalPlayer` или `NetworkPlayer`, `WasmRuntimeBehaviour` пропускает событие Unity и отправляет игровое событие `OnPlayerTriggerEnter(Player)` непосредственно компоненту WASM на этом триггере. Сигнатура обработчика приведена на странице [«События»](../events.md). Поскольку событие поступает в компонент конкретной контрольной точки, достаточно номера `this.index`, чтобы сообщить контроллеру `RaceController`, какую точку прошёл игрок. Скрипт учитывает только пересечения локальным игроком.

## RaceController [#racecontroller]

```csharp
using UnityEngine;
using TMPro;
using WasmScripting;

public partial class RaceController : WasmBehaviour
{
    public Checkpoint[] orderedCheckpoints;
    public int totalLaps = 3;

    public TextMeshProUGUI lapLabel;
    public TextMeshProUGUI timeLabel;
    public TextMeshProUGUI bestLabel;
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private int currentLap;
    [WasmSerialized] private int expectedIndex;
    [WasmSerialized] private float lapStartTime;
    [WasmSerialized] private float bestLapTime = float.MaxValue;
    [WasmSerialized] private bool raceActive;
    [WasmSerialized] private bool raceFinished;

    [WasmSerialized] private int lastRenderedHundredthsSecond;

    void Start()
    {
        ResetState();
        RefreshHud();
    }

    void Update()
    {
        if (!raceActive || raceFinished || timeLabel == null) return;

        float t = Time.time - lapStartTime;
        int hundredths = (int)(t * 100f);
        if (hundredths == lastRenderedHundredthsSecond) return;
        lastRenderedHundredthsSecond = hundredths;

        timeLabel.text = FormatTime(t);
    }

    [ExternallyVisible]
    public void ReportCheckpoint(int checkpointIndex)
    {
        if (raceFinished) return;
        if (orderedCheckpoints == null || orderedCheckpoints.Length == 0) return;

        bool atStartLine = (checkpointIndex == 0);

        if (!raceActive)
        {
            if (atStartLine)
            {
                StartRace();
                RefreshHud();
            }
            return;
        }

        if (checkpointIndex == expectedIndex)
        {
            if (atStartLine)
            {
                CompleteLap();
            }
            else
            {
                AdvanceExpectedIndex();
            }
            RefreshHud();
            return;
        }

        SetStatus($"Missed checkpoint {expectedIndex} -- go back!");
    }

    private void StartRace()
    {
        currentLap = 1;
        expectedIndex = 1;
        lapStartTime = Time.time;
        raceActive = true;
        raceFinished = false;
        lastRenderedHundredthsSecond = 0;
        SetStatus($"GO! Lap 1 of {totalLaps}");
    }

    private void CompleteLap()
    {
        float lapTime = Time.time - lapStartTime;
        if (lapTime < bestLapTime) bestLapTime = lapTime;

        if (currentLap >= totalLaps)
        {
            raceActive = false;
            raceFinished = true;
            if (timeLabel != null) timeLabel.text = FormatTime(lapTime);
            SetStatus($"Finished! Best lap: {FormatTime(bestLapTime)}");
            return;
        }

        currentLap++;
        expectedIndex = 1;
        lapStartTime = Time.time;
        lastRenderedHundredthsSecond = 0;
        SetStatus($"Lap {currentLap} of {totalLaps}");
    }

    private void AdvanceExpectedIndex()
    {
        expectedIndex++;
        if (expectedIndex >= orderedCheckpoints.Length) expectedIndex = 0;
    }

    [ExternallyVisible]
    public void ResetRace()
    {
        ResetState();
        RefreshHud();
        SetStatus("Cross the start line to begin.");
    }

    private void ResetState()
    {
        currentLap = 0;
        expectedIndex = 0;
        lapStartTime = 0f;
        bestLapTime = float.MaxValue;
        raceActive = false;
        raceFinished = false;
        lastRenderedHundredthsSecond = 0;
    }

    private void RefreshHud()
    {
        if (lapLabel != null)
        {
            lapLabel.text = raceActive
                ? $"Lap {currentLap} / {totalLaps}"
                : (raceFinished ? "Finished" : "Ready");
        }
        if (bestLabel != null)
        {
            bestLabel.text = bestLapTime < float.MaxValue
                ? $"Best: {FormatTime(bestLapTime)}"
                : "Best: --:--.---";
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }

    private static string FormatTime(float t)
    {
        if (t < 0f) t = 0f;
        int minutes = (int)(t / 60f);
        float secondsAndMs = t - (minutes * 60f);
        int seconds = (int)secondsAndMs;
        int millis = (int)((secondsAndMs - seconds) * 1000f);
        return $"{minutes:D2}:{seconds:D2}.{millis:D3}";
    }
}
```

Чтобы реже записывать текст в TMP, метод `Update` обновляет надпись со временем только при изменении отображаемых сотых долей секунды.

## Машина состояний [#the-state-machine]

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| Исходное состояние | Условие перехода | Новое состояние | Что меняется |
| --- | --- | --- | --- |
| Ожидание (`raceActive` и `raceFinished` выключены) | Игрок пересекает контрольную точку 0 | Заезд | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Заезд | Игрок пересекает очередную контрольную точку (от 1 до N-1) | Заезд | `expectedIndex` переходит к следующей точке |
| Заезд | `expectedIndex` равен 0, и игрок пересекает контрольную точку 0 | Круг завершён | `bestLapTime` обновляется, если этот круг пройден быстрее |
| Круг завершён | `currentLap` меньше `totalLaps` | Заезд | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Круг завершён | `currentLap` равен `totalLaps` | Финиш | `raceFinished = true`, `raceActive = false` |

Если игрок проходит контрольную точку вне установленного порядка, в строке состояния появляется сообщение (`"Missed checkpoint N -- go back!"`), но текущий круг не сбрасывается. Для более строгих правил измените `ReportCheckpoint` так, чтобы в таком случае круг начинался заново или его время не засчитывалось.

## Модель разрешений [#permission-model]

Хост передаёт `OnPlayerTriggerEnter` напрямую компоненту на триггере и не проверяет доступ ни при отправке события, ни при обращении к `LocalPlayer.PlayerObject`. Для записи текста в TMP надпись должна находиться в собственном контенте скрипта (область доступа `Self`), поэтому для скрипта мира подходят надписи в этом же мире.

## Учёт заезда на клиенте [#why-this-is-client-local]

По замыслу примера `ReportCheckpoint` вызывается только для локального игрока, а каждый клиент ведёт собственный отсчёт времени заезда без синхронизации данных. Пересечение контрольной точки определяет клиент самого игрока, поэтому согласовывать между клиентами порядок событий и определять, кто отвечает за общее состояние, не требуется.

Для общей таблицы результатов отправляйте при завершении последнего круга сообщение о финише с типом `Reliable` через `WasmScripting.Networking.SendMessage`. Собирайте эти сообщения на каждом клиенте, чтобы вывести результаты в отдельной надписи. Механизм отправки и приёма описан на странице [«Сетевой обмен»](../networking.md).

## Варианты доработки [#extending-it]

| Возможность | Как добавить |
| --- | --- |
| Режим призрака | Записывайте результат `LocalPlayer.CharacterController.GetPosition()` в кольцевой буфер на каждом `FixedUpdate`. Сохраните запись лучшего круга, а в следующей попытке воспроизведите её с помощью полупрозрачного GameObject. |
| Обратный отсчёт | Перед тем как переключить `raceActive` в активное состояние, добавьте фазу отсчёта «3, 2, 1, старт», вычисляя разницу по `Time.time`. Вызов `LocalPlayer.CharacterController.SetImmobilized(true)` удерживает игрока на стартовой позиции до сигнала. |
| Время по секторам | На каждой контрольной точке запоминайте `Time.time - lapStartTime` и показывайте разницу с лучшим заездом со знаком `+/-`. |
| Кнопка нового заезда | Добавьте кнопку в интерфейс в мировых координатах, чтобы её `OnClick ()` вызывал `RaceController.ResetRace()`. |

Чтобы узнать, как при сборке перенастраивается запись `OnClick ()` для кнопки нового заезда, см. раздел о [привязке события UnityEvent к методу скрипта](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).
