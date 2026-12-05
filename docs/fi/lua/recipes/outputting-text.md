---
title: "Tekstin näyttäminen käyttöliittymässä"
description: "Aseta TextMeshPro-, TextMeshProUGUI- tai vanhanmallisen UI Text -komponentin teksti Luasta."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Kun haluat näyttää tekstiä skriptistä, sido tekstin GameObject nimellä `textGameObject`. Hae siitä nimellä komponentti `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` tai `UnityEngine.UI.Text` ja aseta sen ominaisuus `text`. Tekstiobjektin pitää kuulua omaan sisältöösi, sillä skripti saa muuttaa vain oman sisältönsä objekteja.

## TextMeshPro ilman Canvas-komponenttia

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

## TextMeshPro Canvas-komponentin kanssa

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

## Vanhanmallinen Unity UI Text (käyttöä ei suositella)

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
