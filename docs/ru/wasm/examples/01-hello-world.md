---
title: "01: Привет, мир!"
description: "Минимальный скрипт WASM, который пишет в журнал при вызове Start и OnDestroy, а в Update считает кадры."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Соберите этот скрипт первым, чтобы проверить инструменты сборки перед работой над своим проектом. Он наследуется от `WasmBehaviour`, пишет в журнал через `Debug.Log`, читает `Time.time` и сериализует одно закрытое поле типа `int`. Все эти операции доступны скриптам миров и предметов.

## Настройка сцены

Вам понадобится один GameObject внутри корневого объекта контента и компонент `CCKWasmProjectDescriptor` на самом корневом объекте. Добавьте скрипт `HelloWorld` на GameObject или внесите его в список `includedScripts` в дескрипторе.

## Код

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    public int logEveryNFrames = 60;

    [WasmSerialized] private int frames;

    void Start()
    {
        Debug.Log("HelloWorld: script started.");
    }

    void Update()
    {
        if (logEveryNFrames <= 0) return;
        frames++;
        if (frames % logEveryNFrames == 0)
        {
            Debug.Log($"HelloWorld: frame {frames}, t={Time.time:F2}s");
        }
    }

    void OnDestroy()
    {
        Debug.Log("HelloWorld: script stopped.");
    }
}
```

Файл с исходным кодом `examples/01_HelloWorld.cs`.

## Что появится в журнале

После загрузки контента в консоли появится строка `HelloWorld: script started.`, а затем скрипт будет писать в журнал каждые `logEveryNFrames` кадров. Значение по умолчанию равно 60, то есть при 60 кадрах в секунду запись появляется примерно раз в секунду. Чтобы отключить регулярные записи, задайте `0` или отрицательное значение. Когда экземпляр скрипта освобождается, например при телепортации в другое место или выгрузке мира, появится запись `HelloWorld: script stopped.`

## Как работает скрипт

`public int logEveryNFrames = 60;` объявляет открытое поле. Оно сериализуется по умолчанию, и его значение можно менять в Inspector в Unity.

`[WasmSerialized] private int frames;` объявляет закрытое поле, которое сериализуется благодаря атрибуту. При сборке его значение записывается в модуль, и при каждой повторной загрузке контента счёт начинается с этого значения.

`Debug.Log` пишет в журнал CVR через привязку, которую в игре реализовали вручную (`DebugLinks`). Свойство `Time.time` доступно через привязку только для чтения и возвращает число секунд с момента загрузки сцены.

## Модель разрешений

`Debug.Log` не проверяет доступ, а проверка `Time.time` пропускает любого владельца и любую цель. Поэтому `HelloWorld` работает и в мирах, и в предметах. Текущее состояние поддержки скриптов для аватаров описано на странице [«Контекст аватара»](avatar/index.md).

## Что попробовать

Когда скрипт заработает, измените `logEveryNFrames` в Inspector, пересоберите контент и проверьте, что новое значение применилось. Добавьте `void OnEnable() => Debug.Log("Enabled");` и `void OnDisable() => Debug.Log("Disabled");`, чтобы видеть, когда компонент включается и отключается. Если пометить `logEveryNFrames` атрибутом `[NonWasmSerialized]`, изменения этого поля в Inspector больше не будут передаваться в среду выполнения.

На странице [«События»](../events.md) перечислены другие события Unity, обработчики которых можно добавить. Правила применения атрибутов описаны на странице [«Сериализация»](../serialization.md).
