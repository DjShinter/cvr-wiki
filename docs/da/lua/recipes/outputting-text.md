---
title: "Vis tekst i brugerfladen"
description: "Brug Lua til at ændre teksten i TextMeshPro, TextMeshProUGUI eller den ældre UI Text-komponent."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Hvis du vil vise tekst fra et script, skal du binde tekstens GameObject som `textGameObject`, hente dets `TMPro.TextMeshPro`-, `TMPro.TextMeshProUGUI`- eller `UnityEngine.UI.Text`-komponent via typenavnet og sætte `text`. Tekstobjektet skal ligge i dit eget indhold, fordi spillet afviser forsøg på at skrive til objekter uden for dit indhold.

## TextMeshPro (version uden Canvas)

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

## TextMeshPro (version med Canvas)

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

## Ældre Unity UI Text (frarådes)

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
