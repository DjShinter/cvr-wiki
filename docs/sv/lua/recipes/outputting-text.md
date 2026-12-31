---
title: "Textvisning i gränssnittet"
description: "Text från Lua via TextMeshPro, TextMeshProUGUI eller den äldre komponenten Text (Legacy) i Unity UI."
tags: [lua, recipes]
sourceHash: "431d6f134f50"
---

Bind textobjektets GameObject under namnet `textGameObject` för att visa text från ett skript. Hämta komponenten med typnamnet `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` eller `UnityEngine.UI.Text` och tilldela `text` ett värde. Läs först in modulen som komponenten tillhör (`TextMeshPro` eller `UnityEngine.UI`) så att den hämtade komponenten fungerar i Lua. Textobjektet måste finnas inom skriptets eget innehåll. Skrivning till `text` på andra objekt orsakar ett åtkomstfel som stoppar skriptet.

Om själva textkomponenten binds i stället för dess GameObject (med knappen C bredvid posten i Bound Objects) kan anropet till `GetComponent` utelämnas och `BoundObjects.textGameObject.text` tilldelas ett värde direkt. Spelet läser in rätt modul för en bunden komponent.

## TextMeshPro (utan Canvas) [#textmeshpro-version-without-canvas]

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

## TextMeshPro (med Canvas) [#textmeshpro-version-with-canvas]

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

## Text (Legacy) i Unity UI (avråds) [#legacy-unity-ui-text-not-recommended]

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

TextMeshPro-komponenter i Lua har bara ett fåtal medlemmar (`text`, `fontSize`, `color`, `alpha`, `alignment`, `outlineColor`, `outlineWidth` och `SetText`), som finns i [Bindningskatalogen](../api/bindings#textmeshpro). Ladda upp innehållet för att testa och kontrollera att textobjektet visar raden med "Success". Om raden uteblir visar Lua-konsolen i huvudmenyn om komponenten var `nil` (fel typnamn eller objekt) eller om skriptet stoppades av ett fel.
