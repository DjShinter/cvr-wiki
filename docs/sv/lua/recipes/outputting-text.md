---
title: "Textvisning i gränssnittet"
description: "Text från Lua via TextMeshPro, TextMeshProUGUI eller den äldre komponenten Text (Legacy)."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Bind textens GameObject under namnet `textGameObject` för att kunna visa text från skriptet. Hämta sedan textkomponenten med dess fullständiga typnamn, `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` eller `UnityEngine.UI.Text`, och sätt värdet för `text`. Textobjektet måste ingå i skriptets eget innehåll, eftersom skrivningar till objekt utanför det innehållet nekas.

## TextMeshPro (utan Canvas) [#textmeshpro-version-without-canvas]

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

## TextMeshPro (med Canvas) [#textmeshpro-version-with-canvas]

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

## Text (Legacy) i Unity UI (avråds) [#legacy-unity-ui-text-not-recommended]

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
