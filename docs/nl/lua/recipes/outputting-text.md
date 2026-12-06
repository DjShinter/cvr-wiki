---
title: "Tekst in de interface"
description: "Tekst uit een Lua-script weergeven met TextMeshPro, TextMeshProUGUI of de verouderde component Text (Legacy)."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Koppel het GameObject voor de tekstweergave als `textGameObject`, haal de component op via de typenaam `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` of `UnityEngine.UI.Text` en stel `text` in. Het GameObject moet binnen dezelfde content vallen als het script, omdat de runtime wijzigingen aan objecten daarbuiten weigert.

## TextMeshPro zonder Canvas [#textmeshpro-version-without-canvas]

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

## TextMeshPro met Canvas [#textmeshpro-version-with-canvas]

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

## Text (Legacy) van Unity UI (afgeraden) [#legacy-unity-ui-text-not-recommended]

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
