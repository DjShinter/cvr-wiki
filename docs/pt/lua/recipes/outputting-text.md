---
title: "Exibição de texto na interface"
description: "Um script Lua pode definir o texto de um TextMeshPro, de um TextMeshProUGUI ou de um UI Text legado."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Para exibir texto a partir de um script, vincule o GameObject de texto como `textGameObject`. Em seguida, obtenha o componente pelo nome, `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` ou `UnityEngine.UI.Text`, e defina o valor de `text`. O GameObject de texto precisa fazer parte do mesmo conteúdo que o script, pois o jogo recusa operações de escrita fora desse conteúdo.

## TextMeshPro (versão sem canvas) [#textmeshpro-version-without-canvas]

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

## TextMeshPro (versão com canvas) [#textmeshpro-version-with-canvas]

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

## Unity UI Text legado (uso não recomendado) [#legacy-unity-ui-text-not-recommended]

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
