---
title: "Pagpapakita ng text sa UI"
description: "Pagtatakda mula sa Lua ng text na ipinapakita ng TextMeshPro, TextMeshProUGUI o lumang UI Text."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Upang magpakita ng text mula sa script, i-bind ang GameObject na magpapakita nito bilang `textGameObject`, kunin ayon sa pangalan ang component na `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` o `UnityEngine.UI.Text`, at saka itakda ang `text`. Kailangang kabilang ang GameObject sa mismong content ng script dahil tinatanggihan ang anumang pagsulat sa labas ng content na iyon.

## TextMeshPro na walang Canvas [#textmeshpro-version-without-canvas]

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

## TextMeshPro na may Canvas [#textmeshpro-version-with-canvas]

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

## Lumang Unity UI Text (hindi na inirerekomendang gamitin) [#legacy-unity-ui-text-not-recommended]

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
