---
title: "Affichage de texte dans l’interface"
description: "Modification depuis Lua du texte d’un composant TextMeshPro, TextMeshProUGUI ou de l’ancien composant Text de Unity UI."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Pour afficher du texte depuis un script, liez le GameObject qui contient le composant de texte sous le nom `textGameObject`. Récupérez ensuite ce composant par son nom de type (`TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` ou `UnityEngine.UI.Text`), puis affectez le texte à la propriété `text`. Le GameObject doit appartenir au même contenu que le script, car les écritures sur les objets extérieurs à ce contenu sont refusées.

## TextMeshPro sans Canvas [#textmeshpro-version-without-canvas]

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

## TextMeshPro avec Canvas [#textmeshpro-version-with-canvas]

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

## Ancien composant Text de Unity UI (déconseillé) [#legacy-unity-ui-text-not-recommended]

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
