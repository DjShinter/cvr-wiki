---
title: "Pagpapakita ng text sa UI"
description: "Pagtatakda mula sa Lua ng text ng mga component na TextMeshPro, TextMeshProUGUI o lumang UI Text."
tags: [lua, recipes]
sourceHash: "431d6f134f50"
---

Upang magpakita ng text mula sa script, i-bind bilang `textGameObject` ang GameObject na naglalaman ng text component, kunin ayon sa pangalan ang component na `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` o `UnityEngine.UI.Text`, at itakda ang `text`. I-load muna ang module na pinagmulan ng component (`TextMeshPro` o `UnityEngine.UI`) upang magamit sa Lua ang makukuhang component. Kailangang nasa sariling content ng script ang text object. Kapag itinakda ang `text` sa anumang ibang object, maglalabas ito ng error tungkol sa access at hihinto ang script.

Kung ang mismong text component ang i-bind sa halip na ang GameObject nito (gamit ang button na C sa tabi ng entry sa Bound Objects), puwedeng laktawan ang `GetComponent` at direktang itakda ang `BoundObjects.textGameObject.text`. Nilo-load ng laro ang tamang module para sa component na naka-bind.

## TextMeshPro na walang Canvas [#textmeshpro-version-without-canvas]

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

## TextMeshPro na may Canvas [#textmeshpro-version-with-canvas]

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

## Lumang Unity UI Text (hindi na inirerekomendang gamitin) [#legacy-unity-ui-text-not-recommended]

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

Iilan lamang ang mga member ng TextMeshPro component sa Lua (`text`, `fontSize`, `color`, `alpha`, `alignment`, `outlineColor`, `outlineWidth` at `SetText`). Nakalista ang mga ito sa [Katalogo ng mga Binding](../api/bindings#textmeshpro). Upang mag-test, i-upload ang content at tingnan ang text object. Ipinapakita nito ang linyang may "Success". Kung hindi ito lumabas, makikita sa Lua console sa Main Menu kung `nil` ang component (mali ang pangalan ng type o ang object) o kung huminto ang script dahil sa error.
