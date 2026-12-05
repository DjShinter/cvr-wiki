---
title: "Mostrar texto en la interfaz"
description: "Cambia desde Lua el texto de los componentes TextMeshPro, TextMeshProUGUI o el componente clásico UI Text."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Para mostrar texto desde un script, vincula el GameObject de texto con el nombre `textGameObject`. Busca por nombre su componente `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` o `UnityEngine.UI.Text` y asigna un valor a `text`. El objeto de texto debe estar dentro de tu propio contenido. El juego rechaza las escrituras fuera de él.

## TextMeshPro (versión sin Canvas)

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

## TextMeshPro (versión con Canvas)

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

## Unity UI Text clásico (desaconsejado)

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
