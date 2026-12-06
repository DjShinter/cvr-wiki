---
title: "Tekstin näyttäminen käyttöliittymässä Lualla"
description: "Lua-skripti voi asettaa tekstin TextMeshPro- ja TextMeshProUGUI-komponentteihin sekä vanhanmalliseen UI Text -komponenttiin."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Sido tekstiä näyttävä GameObject nimellä `textGameObject` ja hae siitä nimellä `TMPro.TextMeshPro`-, `TMPro.TextMeshProUGUI`- tai `UnityEngine.UI.Text`-komponentti. Aseta sitten komponentin `text`-ominaisuuden arvoksi näytettävä teksti. Tekstiobjektin on kuuluttava skriptin omaan sisältöön, sillä Lua estää kirjoittamisen kyseisen sisällön ulkopuolisiin objekteihin.

## TextMeshPro ilman Canvas-komponenttia [#textmeshpro-version-without-canvas]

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

## TextMeshPro Canvas-komponentin kanssa [#textmeshpro-version-with-canvas]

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

## Vanha Unity UI Text -komponentti (käyttöä ei suositella) [#legacy-unity-ui-text-not-recommended]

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
