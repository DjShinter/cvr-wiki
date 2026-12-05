---
title: "Vis tekst i brukergrensesnittet"
description: "Sett teksten på TextMeshPro, TextMeshProUGUI eller den eldre UI Text-komponenten fra Lua."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

For å vise tekst fra et skript binder du tekstens GameObject som `textGameObject`, henter komponenten `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` eller `UnityEngine.UI.Text` med typenavnet og setter `text`. Tekstobjektet må ligge i ditt eget innhold, for skrivetilgang til objekter utenfor innholdet avvises.

## TextMeshPro (uten Canvas)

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

## Eldre Unity UI Text (frarådes)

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
