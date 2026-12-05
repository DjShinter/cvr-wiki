---
title: "عرض النص في الواجهة"
description: "اضبط النص من Lua في مكوّنات TextMeshPro أو TextMeshProUGUI أو UI Text القديم."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

لعرض نص من نص برمجي، اربط كائن GameObject الخاص بالنص بالاسم `textGameObject`، ثم احصل على مكوّنه `TMPro.TextMeshPro` أو `TMPro.TextMeshProUGUI` أو `UnityEngine.UI.Text` بالاسم، واضبط `text`. ضع كائن النص داخل محتواك، فالكتابة إلى أي كائن خارجه مرفوضة.

## TextMeshPro (الإصدار الذي يعمل دون Canvas)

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

## TextMeshPro (الإصدار الذي يعمل مع Canvas)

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

## مكوّن UI Text القديم في Unity (لا يُنصح به)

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
