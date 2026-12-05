---
title: "Как вывести текст в интерфейс"
description: "Задайте из Lua текст в компонентах TextMeshPro, TextMeshProUGUI или устаревшем UI Text."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Чтобы вывести текст из скрипта, привяжите текстовый GameObject под именем `textGameObject`, получите по имени его компонент `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` или `UnityEngine.UI.Text` и задайте свойство `text`. Текстовый объект должен находиться внутри собственного контента скрипта. Запись во внешний контент запрещена.

## TextMeshPro (без Canvas)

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

## TextMeshPro (с Canvas)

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

## Устаревший Unity UI Text (не рекомендуется)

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
