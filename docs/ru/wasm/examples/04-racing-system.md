---
title: "04: Круговая гонка"
description: "Гонка в мире с заданным порядком прохождения контрольных точек, счётчиком кругов, учётом лучшего времени круга, HUD и сбросом заезда."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "27b7f819629b"
---

Круговую гонку в мире обслуживают два скрипта. Компонент `Checkpoint` на триггере каждой контрольной точки сообщает о её прохождении локальным игроком, а общий `RaceController` проверяет порядок прохождения точек, считает круги, замеряет время и обновляет HUD на TextMeshPro. Пример показывает, как обнаруживать игроков в зоне срабатывания триггера и вызывать методы одного скрипта из другого.

## Настройка сцены [#scene-setup]

1. Создайте в мире игровой объект `Race` и добавьте на него `RaceController`.
2. Создайте по одному дочернему игровому объекту на контрольную точку, например `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`. На каждый добавьте `BoxCollider` (или другой коллайдер) с включённым Is Trigger и подберите размеры так, чтобы игрок проходил через него. Добавьте компонент `Checkpoint`. Коллайдер и `Checkpoint` должны находиться на одном игровом объекте.
3. В каждом `Checkpoint` укажите в поле `Race Controller` объект `Race`, а в поле `Index` задайте `0` для линии старта и финиша, затем `1`, `2` и далее в порядке прохождения точек.
4. Разместите рядом с трассой `Canvas` в мировых координатах с надписями `TextMeshProUGUI` для номера круга, времени, лучшего времени круга и, при необходимости, строки состояния. Перетащите их в поля `Lap Label`, `Time Label`, `Best Label` и `Status Label` компонента `RaceController`.
5. Заполните список `Ordered Checkpoints`, перетащив в него компоненты контрольных точек в порядке прохождения круга, начиная с линии старта и финиша. Задайте `Total Laps` (по умолчанию `3`).

## Checkpoint [#checkpoint]

Скрипт предназначен для мира.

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

Коллайдеры игроков никогда не вызывают событие Unity `OnTriggerEnter(Collider)` в скрипте WASM. При входе игрока в зону триггера игра вызывает у скриптов этого игрового объекта метод `OnPlayerTriggerEnter(Player)`, передавая вошедшего игрока, а при выходе вызывает `OnPlayerTriggerExit` (сигнатуры см. на странице [«События»](../events.md)). Поскольку событие поступает непосредственно в скрипт контрольной точки, достаточно `this.index`, чтобы сообщить `RaceController`, какая точка пройдена. Событие также вызывается при прохождении точки удалёнными игроками, поэтому скрипт учитывает только прохождение локальным игроком.

`raceController.ReportCheckpoint(index)` представляет собой обычный вызов метода C#. Все скрипты одного мира собираются в один модуль, поэтому могут хранить в полях ссылки друг на друга и напрямую вызывать методы друг друга.

## RaceController [#racecontroller]

Скрипт предназначен для мира.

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

Оба скрипта также можно скачать по ссылкам [/assets/examples/04_Checkpoint.cs](/assets/examples/04_Checkpoint.cs) и [/assets/examples/04_RaceController.cs](/assets/examples/04_RaceController.cs).

`Update` обновляет надпись со временем только при изменении отображаемых сотых долей секунды, что сокращает количество операций записи текста.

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

| Исходное состояние | Условие перехода | Новое состояние | Изменения |
| --- | --- | --- | --- |
| Ожидание (`raceActive` и `raceFinished` имеют значение false) | Игрок пересекает контрольную точку 0 | Гонка | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Гонка | Игрок пересекает очередную контрольную точку (от 1 до N-1) | Гонка | `expectedIndex` увеличивается |
| Гонка | `expectedIndex` равен 0, и игрок пересекает контрольную точку 0 | Круг завершён | `bestLapTime` обновляется, если этот круг пройден быстрее |
| Круг завершён | `currentLap` меньше `totalLaps` | Гонка | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Круг завершён | `currentLap` равен `totalLaps` | Финиш | `raceFinished = true`, `raceActive = false` |

При нарушении порядка прохождения точек появляется сообщение в строке состояния (`"Missed checkpoint N -- go back!"`), но круг не сбрасывается. Для более строгих правил измените `ReportCheckpoint`, чтобы он сбрасывал круг или аннулировал его время.

## Локальная работа на клиенте [#why-this-is-client-local]

На каждом клиенте работают собственные копии обоих скриптов. Они учитывают прохождение точек только своим игроком и ведут собственный отсчёт времени. Синхронизация не нужна. Точный момент пересечения контрольной точки известен только клиенту этого игрока, поэтому не возникает вопросов с порядком событий и управлением общим состоянием.

Для общей таблицы результатов отправьте на последнем круге сообщение о финише через `Networking.SendMessage` с типом `SendType.Reliable`, соберите эти сообщения на каждом клиенте и выведите результаты в отдельной надписи. Отправка и приём сообщений описаны на странице [«Сетевой обмен»](../networking.md), а небольшой пример приведён на странице [«06: Сетевой счётчик»](06-networked-counter.md).

## Область применения [#where-it-works]

Гонка предназначена для мира. События триггеров работают и в предметах, но изменять надписи HUD можно лишь в собственном контенте скрипта. Изменения через `LocalPlayer.CharacterController`, например для обратного отсчёта, описанного ниже, действуют только на игрока этого клиента.

## Проверка [#test-it]

Воспользуйтесь кнопкой Build & Test в окне сборки CCK. В игре пересеките линию старта. Надпись с номером круга изменится на `Lap 1 / 3`, и начнётся отсчёт времени. Пройдите контрольные точки по порядку и снова пересеките линию старта, чтобы завершить круг. Намеренно пропустите одну точку, чтобы увидеть сообщение "Missed checkpoint". При отсутствии реакции проверьте, включён ли Is Trigger у коллайдера каждой контрольной точки и находится ли коллайдер на одном игровом объекте с её `Checkpoint`. Проверьте также журнал игры на наличие исключений ([«Журналы игры»](/logs/)).

## Варианты доработки [#extending-it]

| Возможность | Как добавить |
| --- | --- |
| Режим призрака | Записывайте `LocalPlayer.CharacterController.GetPosition()` при каждом `FixedUpdate` в кольцевой буфер во время лучшего круга, а при следующей попытке воспроизводите запись с помощью полупрозрачного игрового объекта-призрака. |
| Обратный отсчёт | Добавьте фазу 3-2-1-GO перед переключением `raceActive` в true, используя разницу значений `Time.time`. Вызов `LocalPlayer.CharacterController.SetImmobilized(true)` удерживает игрока на стартовой позиции до сигнала GO. |
| Время по секторам | Запоминайте `Time.time - lapStartTime` на каждой контрольной точке и выводите разницу `+/-` относительно лучшего заезда. |
| Кнопка перезапуска | Добавьте кнопку интерфейса в мировых координатах, событие On Click () которой вызывает `RaceController.ResetRace()`. |

Требования к методу для кнопки перезапуска описаны в разделе [«Привязка UnityEvent к методу скрипта»](../events.md#calling-your-methods-from-unity-events).
