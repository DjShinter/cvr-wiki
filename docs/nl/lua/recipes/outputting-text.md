---
title: "Tekst in de interface tonen"
description: "Stel vanuit Lua de tekst in van een TextMeshPro-, TextMeshProUGUI- of Text (Legacy)-component."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Koppel het GameObject dat de tekst toont onder de naam `textGameObject`. Zoek de component `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` of `UnityEngine.UI.Text` op naam op en stel `text` in. Het tekstobject moet deel uitmaken van je eigen content. Schrijfbewerkingen naar objecten daarbuiten worden geweigerd.

## TextMeshPro (versie zonder Canvas)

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

## TextMeshPro (versie met Canvas)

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

## Text (Legacy) van Unity UI (afgeraden)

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
