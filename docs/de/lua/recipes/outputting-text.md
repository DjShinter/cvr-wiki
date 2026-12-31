---
title: "Textausgabe in der Benutzeroberfläche"
description: "Mit Lua lässt sich der Text von TextMeshPro, TextMeshProUGUI und der älteren Komponente UI Text setzen."
tags: [lua, recipes]
sourceHash: "431d6f134f50"
---

Für die Textausgabe wird zunächst das GameObject mit der Textkomponente als `textGameObject` gebunden. Die Komponente `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` oder `UnityEngine.UI.Text` wird anhand ihres Typnamens abgerufen und ihre Eigenschaft `text` gesetzt. Damit sich die abgerufene Komponente in Lua verwenden lässt, muss zuvor das zugehörige Modul (`TextMeshPro` oder `UnityEngine.UI`) geladen werden. Das Textobjekt muss zum eigenen Inhalt des Skripts gehören. Ein Schreibzugriff auf `text` außerhalb dieses Inhalts löst einen Zugriffsfehler aus und stoppt das Skript.

Wird über die Schaltfläche C neben dem Eintrag unter Bound Objects die Textkomponente selbst anstelle ihres GameObjects gebunden, entfällt der Aufruf von `GetComponent`. In diesem Fall lässt sich `BoundObjects.textGameObject.text` direkt setzen, da das Spiel für eine gebundene Komponente das passende Modul lädt.

## TextMeshPro ohne Canvas [#textmeshpro-version-without-canvas]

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

## TextMeshPro mit Canvas [#textmeshpro-version-with-canvas]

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

## Unity UI Text aus älteren Versionen (nicht empfohlen) [#legacy-unity-ui-text-not-recommended]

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

TextMeshPro-Komponenten bieten in Lua nur wenige API-Elemente (`text`, `fontSize`, `color`, `alpha`, `alignment`, `outlineColor`, `outlineWidth` und `SetText`), die in der [Bindungsübersicht](../api/bindings#textmeshpro) aufgeführt sind. Zum Testen wird der Inhalt hochgeladen und das Textobjekt im Spiel betrachtet. Dort erscheint die Zeile mit „Success“. Bleibt diese aus, lässt sich in der Lua-Konsole des Main Menu feststellen, ob die Komponente `nil` war (falscher Typname oder falsches Objekt) oder das Skript mit einem Fehler gestoppt wurde.
