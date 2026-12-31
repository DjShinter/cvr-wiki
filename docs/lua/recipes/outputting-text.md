---
title: "How to output text into UI"
description: "Set text on TextMeshPro, TextMeshProUGUI or legacy UI Text components from Lua."
tags: [lua, recipes]
---

To show text from a script, bind the text GameObject as `textGameObject`, get its `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` or `UnityEngine.UI.Text` component by name, and set `text`. Load the module the component comes from first (`TextMeshPro` or `UnityEngine.UI`), so the component you get back works in Lua. The text object has to be inside your own content: setting `text` on anything else raises an access error and stops the script.

If you bind the text component itself instead of its GameObject (with the C button next to the Bound Objects entry), you can skip `GetComponent` and set `BoundObjects.textGameObject.text` directly; the game loads the right module for a bound component.

## TextMeshPro (version without canvas)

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

## TextMeshPro (version with canvas)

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

## Legacy Unity UI Text (not recommended)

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

TextMeshPro components in Lua only have a few members (`text`, `fontSize`, `color`, `alpha`, `alignment`, `outlineColor`, `outlineWidth` and `SetText`), listed in the [Bindings Catalog](../api/bindings#textmeshpro). To test, upload the content and look at the text object: it shows the "Success" line. If it doesn't, the Lua console in the main menu tells you whether the component was `nil` (wrong type name or object) or the script stopped with an error.
