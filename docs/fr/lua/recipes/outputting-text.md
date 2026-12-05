---
title: "Afficher du texte dans l’interface"
description: "Modifiez depuis Lua le texte d’un composant TextMeshPro, TextMeshProUGUI ou de l’ancien composant UI Text."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Pour afficher du texte depuis un script, liez le GameObject qui porte le texte sous le nom `textGameObject`. Récupérez son composant `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` ou `UnityEngine.UI.Text` par son nom de type, puis définissez la propriété `text`. L’objet de texte doit faire partie de votre propre contenu. Les écritures sur les objets extérieurs à ce contenu sont refusées.

## TextMeshPro (version sans Canvas)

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

## TextMeshPro (version avec Canvas)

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

## Ancien composant Unity UI Text (déconseillé)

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
