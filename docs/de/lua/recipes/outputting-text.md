---
title: "Text in der Benutzeroberfläche ausgeben"
description: "Setze aus Lua den Text einer Komponente vom Typ TextMeshPro, TextMeshProUGUI oder Unity UI Text (Legacy)."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Um aus einem Skript Text anzuzeigen, binde das GameObject mit dem Text als `textGameObject`. Suche darauf anhand des Typnamens nach der Komponente `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` oder `UnityEngine.UI.Text` und setze `text`. Das Textobjekt muss zu deinen eigenen Inhalten gehören, denn Schreibzugriffe auf fremde Inhalte sind gesperrt.

## TextMeshPro (Variante ohne Canvas)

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

## TextMeshPro (Variante mit Canvas)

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

## Unity UI Text (Legacy, nicht empfohlen)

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
