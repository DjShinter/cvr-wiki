---
title: "Вывод текста в интерфейсе"
description: "Запись текста из Lua в компоненты TextMeshPro, TextMeshProUGUI или устаревший UI Text."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Для вывода текста привяжите игровой объект с текстовым компонентом под именем `textGameObject`, найдите на нём компонент по полному имени типа (`TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` или `UnityEngine.UI.Text`) и задайте значение свойства `text`. Игровой объект должен входить в собственный контент скрипта, поскольку запись за его пределами запрещена.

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
