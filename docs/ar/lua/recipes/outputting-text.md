---
title: "عرض النص في الواجهة"
description: "تعيين النص المعروض من Lua عبر مكوّنات TextMeshPro أو TextMeshProUGUI أو UI Text القديم."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

لعرض النص برمجيًا، يُربط GameObject الذي يحمل مكوّن النص بالاسم `textGameObject`. يبحث النص البرمجي بعد ذلك عن المكوّن باسم نوعه، سواء أكان `TMPro.TextMeshPro` أم `TMPro.TextMeshProUGUI` أم `UnityEngine.UI.Text`، ثم يعيّن قيمة الخاصية `text`. يجب أن يكون كائن النص داخل المحتوى الذي يرتبط به النص البرمجي، إذ ترفض اللعبة الكتابة إلى أيّ كائن خارج ذلك المحتوى.

## TextMeshPro من دون Canvas [#textmeshpro-version-without-canvas]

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

## TextMeshPro مع Canvas [#textmeshpro-version-with-canvas]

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

## مكوّن UI Text القديم في Unity (غير موصى به) [#legacy-unity-ui-text-not-recommended]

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
