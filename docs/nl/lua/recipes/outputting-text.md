---
title: "Tekst in de interface"
description: "Tekst uit een Lua-script instellen op TextMeshPro, TextMeshProUGUI of de verouderde Text-component van Unity UI."
tags: [lua, recipes]
sourceHash: "431d6f134f50"
---

Koppel om tekst vanuit een script weer te geven het GameObject voor de tekstweergave als `textGameObject`. Haal de component `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` of `UnityEngine.UI.Text` op via de typenaam en stel `text` in. Laad vooraf de module waartoe de component behoort (`TextMeshPro` of `UnityEngine.UI`), zodat de opgehaalde component bruikbaar is in Lua. Het tekstobject moet binnen de eigen content van het script vallen. Het instellen van `text` op een object daarbuiten veroorzaakt een toegangsfout waardoor het script stopt.

Koppel eventueel de tekstcomponent zelf in plaats van het bijbehorende GameObject (met de knop C naast de vermelding onder Bound Objects). Dan kan de aanroep van `GetComponent` achterwege blijven en kan het script rechtstreeks `BoundObjects.textGameObject.text` instellen. Het spel laadt automatisch de juiste module voor een gekoppelde component.

## TextMeshPro zonder Canvas [#textmeshpro-version-without-canvas]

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

## TextMeshPro met Canvas [#textmeshpro-version-with-canvas]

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

## Text (Legacy) van Unity UI (afgeraden) [#legacy-unity-ui-text-not-recommended]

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

Voor TextMeshPro-componenten zijn in Lua slechts enkele API-elementen beschikbaar (`text`, `fontSize`, `color`, `alpha`, `alignment`, `outlineColor`, `outlineWidth` en `SetText`). Ze staan in het [bindingsoverzicht](../api/bindings#textmeshpro). Upload de content om het script te testen en bekijk het tekstobject. Daarop verschijnt de regel met "Success". Gebeurt dat niet, dan is in de Lua-console in het hoofdmenu te zien of de component `nil` was (verkeerde typenaam of verkeerd object) of het script door een fout is gestopt.
