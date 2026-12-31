---
title: "Tekstvisning i brukergrensesnittet"
description: "Endring av tekst fra Lua i TextMeshPro, TextMeshProUGUI eller den eldre UI Text-komponenten."
tags: [lua, recipes]
sourceHash: "431d6f134f50"
---

Hvis et skript skal vise tekst, binder du GameObject-et med teksten som `textGameObject`. Slå opp komponenten `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` eller `UnityEngine.UI.Text` etter navn, og sett egenskapen `text`. Last først inn modulen komponenten tilhører (`TextMeshPro` eller `UnityEngine.UI`), slik at komponenten oppslaget returnerer, fungerer i Lua. Tekstobjektet må ligge i ditt eget innhold. Forsøk på å sette `text` på andre objekter fører til en tilgangsfeil som stopper skriptet.

Hvis du binder selve tekstkomponenten i stedet for GameObject-et (med C-knappen ved siden av oppføringen i Bound Objects), kan du hoppe over `GetComponent` og sette `BoundObjects.textGameObject.text` direkte. Spillet laster inn riktig modul for en bundet komponent.

## TextMeshPro (uten Canvas) [#textmeshpro-version-without-canvas]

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

## Eldre Unity UI Text (frarådes) [#legacy-unity-ui-text-not-recommended]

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

TextMeshPro-komponenter har bare noen få medlemmer i Lua (`text`, `fontSize`, `color`, `alpha`, `alignment`, `outlineColor`, `outlineWidth` og `SetText`), som er oppført i [Bindingsoversikten](../api/bindings#textmeshpro). Test ved å laste opp innholdet og se på tekstobjektet. Det skal vise linjen med «Success». Hvis teksten uteblir, kan du se i Lua-konsollen i hovedmenyen om komponenten var `nil` (feil typenavn eller objekt), eller om skriptet stoppet med en feil.
