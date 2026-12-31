---
title: "03: Анимация движения по синусоиде"
description: Объект колеблется вдоль настраиваемой оси. Движением можно управлять во время выполнения через публичные методы.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "e03f6d5cd6b1"
---

Этот скрипт перемещает `Transform` по синусоиде относительно исходной позиции. Такое движение подходит для парящих предметов, которые можно взять, покачивающихся платформ и подобных анимаций в состоянии покоя. Амплитуда, частота и ось задаются в окне Inspector, а методы `Play`, `Stop`, `SetAmplitude` и `SetFrequency` имеют атрибут `[ExternallyVisible]`, поэтому их можно вызывать из кнопок интерфейса, компонента `CVR Interactable` или других скриптов. Скрипт работает в мире или предмете.

## Настройка сцены [#scene-setup]

1. Добавьте компонент `TimedAnimator` на игровой объект в мире или предмете.
2. Оставьте поле `Target` пустым, чтобы перемещать этот игровой объект, или перетащите в поле другой компонент Transform из того же мира или предмета.
3. Задайте `Axis`, `Amplitude` (в метрах) и `Frequency Hz`. Снимите флажок `Auto Start`, если движение должно запускаться кнопкой.
4. При необходимости назначьте кнопкам методы `Play` и `Stop` в их списках On Click (), как показано в примере [02: Счётчик нажатий](02-click-counter.md).

## Код [#code]

Скрипт работает в мире или предмете.

```csharp
using UnityEngine;
using WasmScripting;

public partial class TimedAnimator : WasmBehaviour
{
    public Transform target;
    public Vector3 axis = Vector3.up;
    public float amplitude = 1.0f;
    public float frequencyHz = 0.5f;
    public bool autoStart = true;

    [WasmSerialized] private Vector3 originLocalPosition;
    [WasmSerialized] private Vector3 cachedAxis;
    [WasmSerialized] private bool running;
    [WasmSerialized] private float startTime;

    void Start()
    {
        if (target == null) target = transform;
        originLocalPosition = target.localPosition;
        cachedAxis = axis.normalized;
        if (autoStart) Play();
    }

    void Update()
    {
        if (!running || target == null) return;
        float t = Time.time - startTime;
        float offset = Mathf.Sin(t * frequencyHz * 2f * Mathf.PI) * amplitude;
        target.localPosition = originLocalPosition + cachedAxis * offset;
    }

    [ExternallyVisible]
    public void Play()
    {
        if (running) return;
        cachedAxis = axis.normalized;
        running = true;
        startTime = Time.time;
    }

    [ExternallyVisible]
    public void Stop()
    {
        running = false;
        if (target != null) target.localPosition = originLocalPosition;
    }

    [ExternallyVisible]
    public void SetAmplitude(float a) => amplitude = Mathf.Max(0f, a);

    [ExternallyVisible]
    public void SetFrequency(float hz) => frequencyHz = Mathf.Max(0.01f, hz);
}
```

Скрипт также можно скачать по ссылке [/assets/examples/03_TimedAnimator.cs](/assets/examples/03_TimedAnimator.cs).

Поле `cachedAxis` позволяет не нормализовать ось на каждом кадре. Поле `axis` остаётся публичным, чтобы ось можно было настроить в окне Inspector, но изменение вступает в силу только при следующем вызове `Play()`.

## Сохранение исходной позиции в `originLocalPosition` [#why-store-originlocalposition]

Без этого поля объект колебался бы вокруг точки `(0,0,0)` в локальных координатах вместо позиции, заданной в редакторе. Скрипт запоминает начальную позицию при вызове `Start`, чтобы сохранить размещение объекта. Атрибут `[WasmSerialized]` означает лишь, что значение поля сохраняется на момент сборки. Скрипт всё равно начинает работу заново при каждой загрузке (см. правила на странице [Сериализация](../serialization.md)).

## Поддерживаемые типы контента [#where-it-works]

Считывать данные компонента Transform можно у любого объекта, но запись в `localPosition` доступна только для объектов собственного контента скрипта. Для скрипта мира это объекты сцены мира, для скрипта предмета это объекты внутри его иерархии. Если перетащить в поле `Target` компонент Transform из другого контента, например из предмета другого игрока или аватара, первая же запись вызовет исключение с сообщением о том, что цель не относится к собственному контенту скрипта. Ошибка появится в журнале игры. Вызов `Mathf.Sin` и операции с векторами выполняются внутри скрипта и доступны везде, а `Time.time` работает в мирах и предметах. На аватаре обращение к `Time.time` и вызовы Transform в текущей сборке игры вызывают исключения ([Примеры для аватаров](avatar/index.md)).

Каждый клиент выполняет собственную копию скрипта, поэтому движение не синхронизируется между игроками. У каждого колебания начинаются в момент загрузки контента, так что два игрока могут видеть объект в разных фазах колебания. Для мира это обычно несущественно. Если фазы должны совпадать, используйте для расчёта фазы общее значение, передаваемое по [сети](../networking.md).

## Проверка работы [#test-it]

Используйте Build & Test в панели сборки CCK и убедитесь, что объект движется. Если кнопки настроены, нажмите Stop, чтобы вернуть объект в исходную позицию, затем Play, чтобы снова запустить движение.

## Варианты доработки [#things-to-try]

Задайте полю `axis` значение `new Vector3(1f, 0f, 1f)` для движения по диагонали или замените запись в `target.localPosition` на поворот с помощью `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Добавление атрибута `[Range(0.1f, 5f)]` к полю `frequencyHz` даёт ползунок в окне Inspector (он действует только в редакторе, атрибуты `[Header]` и `[Tooltip]` тоже работают, а `[Min]` и `[TextArea]` приводят к ошибке сборки в текущем модуле CCK). Привязка `SetAmplitude(float)` к ползунку интерфейса позволяет настраивать движение прямо в игре.
