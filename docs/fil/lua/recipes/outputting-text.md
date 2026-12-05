---
title: "Pagpapakita ng Text sa UI"
description: "Itakda mula sa Lua ang text ng mga component na TextMeshPro, TextMeshProUGUI o lumang UI Text."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Para magpakita ng text mula sa script, i-bind bilang `textGameObject` ang GameObject ng text. Kunin ang component nito ayon sa pangalan, `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` o `UnityEngine.UI.Text`, saka itakda ang `text`. Kailangang nasa sarili mong content ang text object dahil bawal magsulat sa anumang nasa labas nito.

## TextMeshPro (bersiyong walang Canvas)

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

## TextMeshPro (bersiyong may Canvas)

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

## Lumang Unity UI Text (di inirerekomenda)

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
