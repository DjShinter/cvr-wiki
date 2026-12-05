---
title: "03: Анимация движения по времени"
description: Объект колеблется вдоль настраиваемой оси, а открытые методы управляют движением во время выполнения.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Скрипт перемещает `Transform` вдоль оси по синусоиде вокруг начальной позиции. Так можно оживить парящий подбираемый предмет, качающуюся платформу и другие объекты, которые движутся сами по себе. Амплитуда, частота и ось заданы открытыми полями. Методы `Play`, `Stop`, `SetAmplitude` и `SetFrequency` помечены атрибутом `[ExternallyVisible]`. Их можно привязать к кнопкам и триггерам или вызывать из других скриптов. Записывать позицию можно, если цель находится внутри вашего контента (область доступа `Self`).

## Настройка сцены

Добавьте скрипт `TimedAnimator` на GameObject, а `CCKWasmProjectDescriptor` на корневой объект контента. Оставьте поле `Target` пустым, чтобы скрипт двигал Transform своего объекта, или назначьте в это поле Transform дочернего объекта.

## Код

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

Поле `cachedAxis` позволяет не вычислять `sqrt` внутри `axis.normalized` на каждом кадре. Поле `axis` остаётся открытым, чтобы вы могли менять ось в Inspector. Новое значение вступит в силу при следующем запуске движения через `Play()`.

Файл с исходным кодом `examples/03_TimedAnimator.cs`.

## Модель разрешений

| Вызов | Владелец | Область доступа |
| --- | --- | --- |
| `Transform.localPosition` (чтение) | Любой | `Self` или внешний контент |
| `Transform.localPosition` (запись) | Любой | Только `Self` |
| `Time.time` | Любой | Любая |

`Mathf.Sin` и `Vector3.normalized` выполняются в модуле WASM как обычный код C#, без вызова хоста. Если перетащить в `Target` Transform из другого контента, например другого предмета или игрока, при первой записи возникнет исключение `WasmAccessDeniedException`. На странице [«Разрешения»](../permissions.md) объясняется, почему для записи нужна область доступа `Self`.

## Зачем сохранять `originLocalPosition`

Без этого поля объект колебался бы вокруг точки `(0,0,0)` в локальных координатах. При первом вызове `Start` скрипт запоминает позицию, которую вы задали в редакторе, и использует её как центр колебаний. Атрибут `[WasmSerialized]` сохраняет закрытое поле в сериализованном состоянии. Зачем закрытым полям этот атрибут, объясняется на странице [«Сериализация»](../serialization.md).

## Что попробовать

Задайте `axis` значение `new Vector3(1f, 0f, 1f)`, чтобы объект двигался по диагонали, или замените запись в `target.localPosition` на поворот с помощью `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Если поставить атрибут `[Range(0.1f, 5f)]` на поле `frequencyHz`, в Inspector появится ползунок. Этот атрибут действует только в редакторе. Чтобы менять движение прямо в игре, привяжите `SetAmplitude(float)` к ползунку интерфейса.
