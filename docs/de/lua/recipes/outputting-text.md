---
title: "Textausgabe in der Benutzeroberfläche"
description: "Ein Lua-Skript kann den angezeigten Text in TextMeshPro, TextMeshProUGUI und der älteren Komponente Unity UI Text setzen."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Für die Textausgabe wird das GameObject mit der Textkomponente als `textGameObject` gebunden. Das Skript ruft die Komponente anhand ihres Typnamens `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` oder `UnityEngine.UI.Text` ab und setzt anschließend die Eigenschaft `text`. Das Textobjekt muss zu demselben Inhalt gehören wie das Skript, da Schreibzugriffe außerhalb dieses Inhalts abgewiesen werden.

## TextMeshPro ohne Canvas [#textmeshpro-version-without-canvas]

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

## TextMeshPro mit Canvas [#textmeshpro-version-with-canvas]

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

## Unity UI Text aus älteren Versionen (nicht empfohlen) [#legacy-unity-ui-text-not-recommended]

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
