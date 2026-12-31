---
title: "Affichage de texte dans l’interface"
description: "Modification depuis Lua du texte des composants TextMeshPro, TextMeshProUGUI ou de l’ancien composant Text de Unity UI."
tags: [lua, recipes]
sourceHash: "431d6f134f50"
---

Pour afficher du texte depuis un script, liez le GameObject de texte sous le nom `textGameObject`, récupérez son composant `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` ou `UnityEngine.UI.Text` par son nom de type, puis renseignez la propriété `text`. Chargez d’abord le module qui expose le composant (`TextMeshPro` ou `UnityEngine.UI`) afin que le composant récupéré soit utilisable en Lua. L’objet de texte doit appartenir au même contenu que le script. Toute tentative de modifier la propriété `text` d’un objet extérieur déclenche une erreur d’accès et arrête le script.

Si le composant de texte lui-même est lié à la place de son GameObject (avec le bouton C à côté de l’entrée dans Bound Objects), il est possible de se passer de `GetComponent` et de renseigner directement `BoundObjects.textGameObject.text`. Le jeu charge le module approprié pour un composant lié.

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
UI = require("UnityEngine.UI")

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

Les composants TextMeshPro n’exposent que quelques membres en Lua (`text`, `fontSize`, `color`, `alpha`, `alignment`, `outlineColor`, `outlineWidth` et `SetText`), répertoriés dans le [Catalogue des liaisons](../api/bindings#textmeshpro). Pour tester, envoyez le contenu et observez l’objet de texte, qui doit afficher la ligne contenant « Success ». Si le texte ne s’affiche pas, la console Lua du menu principal permet de savoir si le composant valait `nil` (nom de type ou objet incorrect) ou si le script s’est arrêté à la suite d’une erreur.
