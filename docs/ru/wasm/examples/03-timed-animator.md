---
title: "03: Анимация движения по синусоиде"
description: Объект колеблется вдоль заданной оси. Управлять движением во время выполнения можно через публичные методы.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Скрипт смещает `Transform` вдоль заданной оси, причём отклонение от исходной позиции меняется по синусоиде. Такое движение подходит для парящих предметов, которые можно взять, для покачивающихся платформ и подобных анимаций в состоянии покоя. Амплитуда, частота и ось задаются публичными полями, а методы `Play`, `Stop`, `SetAmplitude` и `SetFrequency` помечены атрибутом `[ExternallyVisible]`, поэтому их можно привязать к кнопкам интерфейса и триггерам или вызывать из других скриптов. Изменять позицию можно только у объектов в собственном контенте скрипта (область доступа `Self`).

## Настройка сцены [#scene-setup]

Прикрепите скрипт `TimedAnimator` к одному игровому объекту и добавьте `CCKWasmProjectDescriptor` на корневой объект контента. Оставьте поле `Target` пустым, чтобы скрипт перемещал объект, к которому прикреплён, или назначьте в это поле компонент Transform одного из дочерних объектов корня.

## Код [#code]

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

Скрипт хранит нормализованную ось в поле `cachedAxis`, чтобы не вычислять `sqrt` внутри `axis.normalized` на каждом кадре. Поле `axis` остаётся публичным, поэтому ось можно менять в окне Inspector, но новое значение применяется только при следующем вызове `Play()`.

Исходный код приведён в файле `examples/03_TimedAnimator.cs`.

## Модель разрешений [#permission-model]

| Вызов | Владелец | Область доступа |
| --- | --- | --- |
| `Transform.localPosition` (чтение) | Любой | `Self` или внешний контент |
| `Transform.localPosition` (запись) | Любой | Только `Self` |
| `Time.time` | Любой | Любая |

Вычисления `Mathf.Sin` и `Vector3.normalized` выполняются обычным кодом C# внутри модуля WASM и не требуют обращения к хосту. Если перетащить в поле `Target` компонент Transform из внешнего контента, например с другого предмета или объекта игрока, уже первая попытка изменить позицию вызовет исключение `WasmAccessDeniedException`. Почему для записи нужна область доступа `Self`, поясняется на странице [«Разрешения»](../permissions.md).

## Сохранение исходной позиции в `originLocalPosition` [#why-store-originlocalposition]

Без сохранённой позиции объект колебался бы вокруг начала локальных координат `(0,0,0)`, даже если в редакторе он размещён в другой точке. Чтобы центр колебаний совпадал с заданной в редакторе позицией, скрипт запоминает её при первом вызове `Start`. Благодаря атрибуту `[WasmSerialized]` закрытое поле входит в сериализованное состояние. Зачем закрытым полям нужен этот атрибут, поясняется на странице [«Сериализация»](../serialization.md).

## Варианты доработки [#things-to-try]

Для движения по диагонали задайте полю `axis` значение `new Vector3(1f, 0f, 1f)`. Если нужен поворот, замените запись в `target.localPosition` выражением `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Чтобы частоту можно было задавать ползунком в окне Inspector, добавьте атрибут `[Range(0.1f, 5f)]` к полю `frequencyHz`. Атрибут действует только в редакторе. Для изменения движения во время игры привяжите `SetAmplitude(float)` к ползунку интерфейса.
