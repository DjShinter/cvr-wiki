---
title: "Wyświetlanie tekstu w interfejsie"
description: "Zmiana tekstu z poziomu Lua w komponentach TextMeshPro, TextMeshProUGUI i starszym komponencie UI Text."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Pod nazwą `textGameObject` powiąż obiekt GameObject, który zawiera komponent tekstowy, a następnie pobierz komponent według pełnej nazwy typu (`TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` lub `UnityEngine.UI.Text`) i ustaw właściwość `text`. Obiekt z tekstem musi znajdować się w zawartości, do której należy skrypt, ponieważ gra odrzuca próby zapisu w zawartości zewnętrznej.

## TextMeshPro bez komponentu Canvas [#textmeshpro-version-without-canvas]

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

## TextMeshPro z komponentem Canvas [#textmeshpro-version-with-canvas]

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

## Starszy komponent Unity UI Text (użycie niezalecane) [#legacy-unity-ui-text-not-recommended]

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
