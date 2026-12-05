---
title: "04: Гонка по кругам"
description: "Гонка в мире с обязательным порядком контрольных точек, счётчиком кругов, лучшим временем, HUD и сбросом заезда."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Заезд по круговой трассе в мире обеспечивают два компонента. На каждой контрольной точке стоит `Checkpoint`, который по игровому событию `OnPlayerTriggerEnter` сообщает общему `RaceController`, что локальный игрок пересёк зону срабатывания триггера. Контроллер проверяет порядок прохождения точек, отслеживает текущий круг и лучшее время круга и обновляет HUD с надписями TMP.

## Настройка сцены (контекст мира)

1. Соберите иерархию трассы. Создайте в мире корневой GameObject `Race` и добавьте на него `RaceController`. Создайте дочерние GameObject `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2` и так далее, по одному на каждую контрольную точку. На каждый такой GameObject добавьте `BoxCollider` (или другой примитивный коллайдер) с `Is Trigger = true` и подберите размеры так, чтобы игрок на трассе проходил через него. Добавьте компонент `Checkpoint` и укажите в `Race Controller` корневой объект гонки. Для линии старта и финиша задайте `Index` равным `0`, а дальше присвойте значения `1`, `2` и так далее в порядке прохождения круга.

2. Добавьте HUD. Разместите `Canvas` в мировых координатах на корневом объекте трассы или на табло рядом с ней. Добавьте дочерние объекты `TextMeshProUGUI` для номера круга, текущего и лучшего времени, а при необходимости и для строки состояния. Назначьте их в поля `lapLabel`, `timeLabel`, `bestLabel` и `statusLabel` компонента `RaceController`. Перетащите компоненты контрольных точек в `orderedCheckpoints` в порядке прохождения, поставив линию старта и финиша первой. Задайте `totalLaps` (по умолчанию `3`).

3. Добавьте `CCKWasmProjectDescriptor` на корневой объект мира.

## Checkpoint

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

В компоненте WASM коллайдеры игроков не вызывают событие Unity `OnTriggerEnter(Collider)`. Когда в триггер входит коллайдер с тегом `LocalPlayer` или `NetworkPlayer`, `WasmRuntimeBehaviour` пропускает событие Unity и передаёт игровое событие `OnPlayerTriggerEnter(Player)` именно этому компоненту. Сигнатура приведена на странице [«События»](../events.md). Событие поступает прямо в компонент контрольной точки, поэтому `this.index` достаточно, чтобы сообщить `RaceController`, какую точку пересекли. Скрипт учитывает только пересечения локальным игроком.

## RaceController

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

`Update` обновляет надпись со временем только при изменении отображаемых сотых долей секунды, чтобы реже записывать текст в TMP.

## Машина состояний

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

Если игрок пересекает точку вне очереди, в строке состояния появляется сообщение (`"Missed checkpoint N -- go back!"`), а текущий круг продолжается. Если вам нужны более строгие правила, измените `ReportCheckpoint`, чтобы начинать круг заново или не засчитывать его время.

## Модель разрешений

Хост передаёт `OnPlayerTriggerEnter` напрямую компоненту на триггере без проверки доступа. При обращении к `LocalPlayer.PlayerObject` такой проверки тоже нет. Для записи текста в TMP надпись должна быть внутри вашего контента (область доступа `Self`). Надписи в том же мире этому условию соответствуют.

## Почему заезд работает на клиенте

`ReportCheckpoint` вызывается только для локального игрока. У каждого клиента свой таймер заезда, и данные заезда не синхронизируются. Прохождение точки определяет клиент самого игрока, поэтому согласовывать порядок событий и выбирать, чей результат считать достоверным, не приходится.

Если нужна общая таблица результатов, на финише отправьте сообщение о завершении заезда с типом `Reliable` через `WasmScripting.Networking.SendMessage`. Соберите сообщения на каждом клиенте и выведите результаты в отдельную надпись. Отправка и приём сообщений описаны на странице [«Сетевой обмен»](../networking.md).

## Как расширить пример

| Возможность | Как добавить |
| --- | --- |
| Режим призрака | Записывайте результат `LocalPlayer.CharacterController.GetPosition()` в кольцевой буфер на каждом `FixedUpdate`. Сохраните запись лучшего круга, а в следующей попытке воспроизведите её с помощью полупрозрачного GameObject. |
| Обратный отсчёт | Перед тем как переключить `raceActive` в активное состояние, добавьте фазу отсчёта «3, 2, 1, старт», вычисляя разницу по `Time.time`. Вызов `LocalPlayer.CharacterController.SetImmobilized(true)` удерживает игрока на стартовой позиции до сигнала. |
| Время по секторам | На каждой контрольной точке запоминайте `Time.time - lapStartTime` и показывайте разницу с лучшим заездом со знаком `+/-`. |
| Кнопка нового заезда | Добавьте кнопку в интерфейс в мировых координатах, чтобы её `OnClick ()` вызывал `RaceController.ResetRace()`. |

В разделе о [привязке UnityEvent к методу скрипта](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) описано, что происходит с записью `OnClick ()` кнопки нового заезда при сборке.
