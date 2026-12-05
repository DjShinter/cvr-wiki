---
title: "02: Счётчик нажатий"
description: Кнопка увеличивает счётчик в надписи TextMeshPro за счёт перенастройки постоянного вызова Unity.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

В этом примере кнопка вызывает метод скрипта WASM. Постоянный вызов `UnityEngine.UI.Button.onClick` указывает на открытый (`public`) метод с атрибутом `[ExternallyVisible]` в компоненте `ClickCounter`. При сборке CCK перенастраивает вызов так, чтобы нажатие дошло до модуля WASM через `TriggerScriptEvent("OnClicked")`. Счётчик отображается в надписи `TextMeshProUGUI`.

## Настройка сцены (контекст мира)

Создайте `Canvas` в мировых координатах и добавьте два дочерних объекта: кнопку `Button` (`UnityEngine.UI.Button`) и надпись `TextMeshProUGUI` для счётчика. Можно добавить вторую кнопку `Button` для сброса.

Добавьте GameObject с компонентом `ClickCounter` и перетащите надпись в поле `Display`. В списке **OnClick ()** кнопки укажите компонент `ClickCounter` и выберите `OnClicked`. В списке кнопки сброса укажите `OnResetClicked`. Добавьте `CCKWasmProjectDescriptor` на корневой объект мира.

Скрипту не нужна ссылка на кнопку. Тип `UnityEngine.UI.Button` недоступен через привязки Unity, и связь со скриптом целиком обеспечивает система постоянных вызовов.

## Код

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

Файл с исходным кодом `examples/02_ClickCounter.cs`.

## Что происходит при сборке

Для каждого `PersistentCall` в `Button.onClick`, который указывает на `WasmBehaviour`, поле `m_Target` перенаправляется на заменяющий его компонент `WasmRuntimeBehaviour` на том же GameObject. В `m_MethodName` записывается `TriggerScriptEvent`, если обработчик не возвращает значение, как `OnClicked`. Исходное имя метода `"OnClicked"` сохраняется в `m_StringArgument`.

Во время выполнения нажатие вызывает `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`. Имя метода передаётся экспортированной функции модуля `scripting_call_trigger_script_event`. Сгенерированный диспетчер находит `OnClicked` в этом компоненте и вызывает его. Диспетчеру доступны только методы с атрибутом `[ExternallyVisible]`, поэтому ставьте его на каждый метод, который хотите вызывать через UnityEvent.

На странице [«Перенастройка событий Unity»](../unity-events-rewiring.md) описан весь механизм, включая пару вызовов для передачи типизированного аргумента.

## Примеры типизированных аргументов

| Метод | Перенастройка вызова |
| --- | --- |
| `AddAmount(int)` | Привяжите метод в Inspector и задайте постоянный аргумент типа int. Обработчик сборки вставит пару вызовов `set__InternalEventIntArg(42)` и `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Так же, с парой `set__InternalEventStringArg` и `TriggerScriptEventString`. |

При наличии аргументов перенастройка работает только для методов с одним аргументом. Правила описаны на странице [«События»](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## Модель разрешений

Unity обрабатывает ввод и вызывает `Button.onClick`. Затем постоянный вызов проходит через `WasmRuntimeBehaviour` и экспортированную функцию модуля и доходит до вашего метода. Записывать в `TextMeshProUGUI.text` можно, если надпись находится внутри вашего контента (область доступа `Self`). Надпись в том же мире этому условию соответствует.

## Что попробовать

Добавьте вторую надпись `TextMeshProUGUI`, которая показывает время с последнего нажатия. Для этого вычисляйте разницу по `Time.time` в `Update`. Можно подключить ползунок. Направьте его `onValueChanged(float)` на открытый (`public`) метод с атрибутом `[ExternallyVisible]` и сигнатурой `void SetStep(float)`. Вызов с одним аргументом типа float поддерживается. Чтобы сохранять счётчик между сеансами, воспользуйтесь примером [«05: Блокнот с файловым хранилищем»](05-file-storage-notepad.md).

На странице [«События»](../events.md) перечислены типы аргументов, которые может принимать метод скрипта.
