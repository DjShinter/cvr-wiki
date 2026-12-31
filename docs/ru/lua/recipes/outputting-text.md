---
title: "Вывод текста в интерфейсе"
description: "Запись текста из Lua в компоненты TextMeshPro, TextMeshProUGUI или устаревший UI Text."
tags: [lua, recipes]
sourceHash: "431d6f134f50"
---

Для вывода текста из скрипта привяжите игровой объект с текстом под именем `textGameObject`, получите его компонент `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` или `UnityEngine.UI.Text` по имени типа и задайте свойство `text`. Сначала подключите модуль, которому соответствует компонент (`TextMeshPro` или `UnityEngine.UI`), чтобы полученный компонент был доступен из Lua. Объект с текстом должен входить в собственный контент скрипта. Попытка записать `text` у любого другого объекта вызывает ошибку доступа и останавливает скрипт.

При привязке непосредственно текстового компонента вместо его игрового объекта (кнопка C рядом с записью в Bound Objects) можно обойтись без `GetComponent` и задать значение `BoundObjects.textGameObject.text` напрямую. Игра сама подключает нужный модуль для привязанного компонента.

## TextMeshPro (без Canvas) [#textmeshpro-version-without-canvas]

```lua
UnityEngine = require("UnityEngine")
TextMeshPro = require("TextMeshPro")

function Start()
    -- Bind the gameObject and use GetComponent
    local textGameObject = BoundObjects.textGameObject
    print(textGameObject)
    local textComponentFromGameObject = textGameObject.GetComponent("TMPro.TextMeshPro")
    print(textComponentFromGameObject)

    -- Change text
    textComponentFromGameObject.text = "TextMeshPro - Success"
end
```

## TextMeshPro (с Canvas) [#textmeshpro-version-with-canvas]

```lua
UnityEngine = require("UnityEngine")
TextMeshPro = require("TextMeshPro")

function Start()
    -- Bind the gameObject and use GetComponent
    local textGameObject = BoundObjects.textGameObject
    print(textGameObject)
    local textComponentFromGameObject = textGameObject.GetComponent("TMPro.TextMeshProUGUI")
    print(textComponentFromGameObject)

    -- Change text
    textComponentFromGameObject.text = "TextMeshProUGUI - Success"
end
```

## Устаревший Unity UI Text (не рекомендуется) [#legacy-unity-ui-text-not-recommended]

```lua
UnityEngine = require("UnityEngine")
UI = require("UnityEngine.UI")

function Start()
    -- Bind the gameObject and use GetComponent
    local textGameObject = BoundObjects.textGameObject
    print(textGameObject)
    local textComponentFromGameObject = textGameObject.GetComponent("UnityEngine.UI.Text")
    print(textComponentFromGameObject)

    -- Change text
    textComponentFromGameObject.text = "Text (Legacy) - Success"
end
```

У компонентов TextMeshPro в Lua доступно лишь несколько членов (`text`, `fontSize`, `color`, `alpha`, `alignment`, `outlineColor`, `outlineWidth` и `SetText`). Они перечислены в [каталоге привязок](../api/bindings#textmeshpro). Для проверки загрузите контент и посмотрите на объект с текстом. На нём появится строка со словом «Success». Если её нет, в консоли Lua в главном меню можно узнать, был ли получен `nil` (неверное имя типа или объект) или скрипт остановился с ошибкой.
