---
title: "Visa text i gränssnittet"
description: "Ange text i komponenterna TextMeshPro, TextMeshProUGUI eller den äldre UI Text från Lua."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Om du vill visa text från ett skript binder du spelobjektet med texten som `textGameObject`, hämtar dess komponent `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` eller `UnityEngine.UI.Text` med hjälp av typnamnet och tilldelar ett värde till `text`. Textobjektet måste ligga i ditt eget innehåll eftersom skriptet saknar behörighet att ändra objekt utanför det.

## TextMeshPro (utan Canvas)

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

## TextMeshPro (med Canvas)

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

## Äldre Unity UI Text (avråds)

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
