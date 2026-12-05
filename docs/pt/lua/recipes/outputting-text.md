---
title: "Como exibir texto na interface"
description: "Use Lua para definir o texto de um componente TextMeshPro, TextMeshProUGUI ou do componente legado UI Text."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Para exibir texto com um script, vincule o GameObject de texto como `textGameObject`, obtenha pelo nome o componente `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` ou `UnityEngine.UI.Text` e defina `text`. O objeto de texto deve estar dentro do seu conteúdo, pois o jogo bloqueia alterações fora dele.

## TextMeshPro (versão sem canvas)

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

## TextMeshPro (versão com canvas)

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

## Unity UI Text legado (uso desaconselhado)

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
