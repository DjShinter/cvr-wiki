---
title: "02: Счётчик нажатий"
description: Кнопка увеличивает счётчик нажатий, значение которого отображается в надписи TextMeshPro. Связь со скриптом обеспечивает перенастройка постоянного вызова Unity.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

В этом примере нажатие кнопки вызывает метод скрипта WASM, который увеличивает счётчик. В Unity целью постоянного вызова `UnityEngine.UI.Button.onClick` служит метод с модификатором `public` и атрибутом `[ExternallyVisible]` в компоненте `ClickCounter`. При сборке CCK перенастраивает этот вызов, чтобы нажатие передавалось в модуль WASM через `TriggerScriptEvent("OnClicked")`. Значение счётчика выводится в надписи `TextMeshProUGUI`.

## Настройка сцены мира [#scene-setup-world-context]

Создайте `Canvas` с отрисовкой в мировых координатах и добавьте к нему два дочерних объекта. На первом разместите кнопку `Button` (тип `UnityEngine.UI.Button`), а на втором разместите `TextMeshProUGUI` для отображения счётчика. При необходимости добавьте вторую кнопку `Button` для сброса.

Создайте игровой объект с компонентом `ClickCounter` и перетащите надпись в его поле `Display`. В списке **OnClick ()** основной кнопки укажите компонент `ClickCounter` и выберите метод `OnClicked`, а в соответствующем списке кнопки сброса назначьте `OnResetClicked`. На корневой объект мира добавьте `CCKWasmProjectDescriptor`.

Скрипт не хранит ссылку на кнопку, поскольку `UnityEngine.UI.Button` не входит в API Unity, доступный через привязки. Связь между кнопкой и скриптом целиком обеспечивает система постоянных вызовов.

## Код [#code]

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    void Start()
    {
        Refresh();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        Refresh();
    }

    [ExternallyVisible]
    public void AddAmount(int amount)
    {
        count += amount;
        Refresh();
    }

    [ExternallyVisible]
    public void SetLabel(string label)
    {
        if (display != null) display.text = $"{label}: {count}";
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Clicks: {count}";
    }
}
```

Исходный код приведён в файле `examples/02_ClickCounter.cs`.

## Перенастройка вызова при сборке [#what-happens-at-build-time]

Для каждого `PersistentCall` в `Button.onClick`, направленного на `WasmBehaviour`, CCK меняет цель в поле `m_Target` на компонент `WasmRuntimeBehaviour`, который заменяет исходный компонент на том же игровом объекте. Когда обработчик не возвращает значение, в `m_MethodName` записывается `TriggerScriptEvent`. В случае `OnClicked` исходное имя метода `"OnClicked"` сохраняется в поле `m_StringArgument`.

При нажатии кнопки `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")` передаёт имя метода экспортированной функции модуля `scripting_call_trigger_script_event`, после чего сгенерированный диспетчер находит и вызывает `OnClicked` в нужном компоненте. Диспетчеру доступны только методы с атрибутом `[ExternallyVisible]`, поэтому добавьте этот атрибут ко всем методам, назначенным целями событий UnityEvent.

Полная схема, в том числе перенастройка с двумя вызовами для передачи типизированного аргумента, описана на странице [«Перенастройка событий Unity»](../unity-events-rewiring.md).

## Вызовы с типизированными аргументами [#typed-argument-examples]

| Метод | Перенастройка вызова |
| --- | --- |
| `AddAmount(int)` | Привяжите метод в Inspector и задайте постоянный аргумент типа int. Обработчик сборки вставит пару вызовов `set__InternalEventIntArg(42)` и `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Так же, с парой `set__InternalEventStringArg` и `TriggerScriptEventString`. |

Если у метода есть параметры, перенастройка возможна только при одном параметре. Правила привязки приведены на странице [«События»](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## Модель разрешений [#permission-model]

Когда Unity обрабатывает ввод и вызывает `Button.onClick`, постоянный вызов поступает в `WasmRuntimeBehaviour`, а оттуда через экспортированную функцию модуля доходит до метода скрипта. Для записи в `TextMeshProUGUI.text` надпись должна находиться в собственном контенте скрипта (область доступа `Self`), поэтому надпись подходит, если она находится в том же мире.

## Варианты доработки [#things-to-try]

Во второй надписи `TextMeshProUGUI` можно показывать, сколько времени прошло с последнего нажатия, вычисляя разницу между значениями `Time.time` в `Update`. Подключить к скрипту можно и ползунок, поскольку его событие `onValueChanged(float)` передаёт только один аргумент типа float. Привяжите это событие к методу с модификатором `public`, атрибутом `[ExternallyVisible]` и сигнатурой `void SetStep(float)`. Чтобы сохранять значение счётчика между сеансами, объедините этот скрипт с примером [«05: Блокнот с файловым хранилищем»](05-file-storage-notepad.md).

Типы аргументов, которые можно передать методу скрипта через событие, перечислены на странице [«События»](../events.md).
