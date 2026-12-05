---
title: "Wyświetlanie tekstu w interfejsie"
description: "Ustaw tekst komponentu TextMeshPro, TextMeshProUGUI lub starszego komponentu UI Text z poziomu Lua."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Żeby wyświetlić tekst ze skryptu, powiąż obiekt GameObject z tekstem jako `textGameObject`. Pobierz jego komponent po nazwie (`TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` lub `UnityEngine.UI.Text`) i ustaw właściwość `text`. Obiekt z tekstem musi należeć do twojej zawartości, bo gra odrzuca próby zapisu poza nią.

## TextMeshPro (wersja bez komponentu Canvas)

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

## TextMeshPro (wersja z komponentem Canvas)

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

## Starszy komponent Unity UI Text (odradzany)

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
