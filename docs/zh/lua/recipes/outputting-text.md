---
title: "UI 文本显示"
description: "通过 Lua 修改 TextMeshPro、TextMeshProUGUI 或旧版 UI Text 组件显示的文本。"
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

要通过脚本显示文本，先绑定承载文本组件的游戏对象，将绑定项命名为 `textGameObject`，再按类型名获取其 `TMPro.TextMeshPro`、`TMPro.TextMeshProUGUI` 或 `UnityEngine.UI.Text` 组件，并设置 `text` 属性。文本对象必须位于脚本所在的内容中，因为运行时会拒绝写入该内容以外的对象。

## TextMeshPro（无 Canvas） [#textmeshpro-version-without-canvas]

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

## TextMeshPro（有 Canvas） [#textmeshpro-version-with-canvas]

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

## 旧版 Unity UI Text（不推荐） [#legacy-unity-ui-text-not-recommended]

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
