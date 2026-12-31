---
title: "Visning af tekst i brugerfladen"
description: "Angiv tekst fra Lua i komponenterne TextMeshPro, TextMeshProUGUI eller den ældre UI Text."
tags: [lua, recipes]
sourceHash: "431d6f134f50"
---

For at vise tekst fra et script skal du binde det GameObject, der indeholder tekstkomponenten, som `textGameObject`, slå komponenten `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` eller `UnityEngine.UI.Text` op via typenavnet og angive værdien af `text`. Indlæs først det modul, som komponenten hører til (`TextMeshPro` eller `UnityEngine.UI`), så den returnerede komponent kan bruges i Lua. Tekstobjektet skal være en del af dit eget indhold. Hvis scriptet skriver til `text` på et andet objekt, udløser spillet en adgangsfejl og stopper scriptet.

Hvis du binder selve tekstkomponenten i stedet for dens GameObject (med knappen C ud for posten under Bound Objects), kan du springe `GetComponent` over og skrive direkte til `BoundObjects.textGameObject.text`. Spillet indlæser det relevante modul for en bundet komponent.

## TextMeshPro uden Canvas [#textmeshpro-version-without-canvas]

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

## TextMeshPro med Canvas [#textmeshpro-version-with-canvas]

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

## Den ældre Unity UI Text-komponent (frarådes) [#legacy-unity-ui-text-not-recommended]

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

TextMeshPro-komponenter har kun få medlemmer i Lua (`text`, `fontSize`, `color`, `alpha`, `alignment`, `outlineColor`, `outlineWidth` og `SetText`), som står i [bindingskataloget](../api/bindings#textmeshpro). Upload indholdet, og se på tekstobjektet for at afprøve scriptet. Objektet viser linjen med "Success". Hvis den ikke vises, kan du se i Lua-konsollen i hovedmenuen, om komponenten var `nil` (forkert typenavn eller objekt), eller om scriptet stoppede med en fejl.
