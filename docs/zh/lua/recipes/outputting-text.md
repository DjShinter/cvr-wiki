---
title: "在 UI 中显示文本"
description: "用 Lua 设置 TextMeshPro、TextMeshProUGUI 或旧版 UI Text 组件的文本。"
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

要用脚本显示文本，先绑定承载文本的 GameObject，将它命名为 `textGameObject`。再按名称获取上面的 `TMPro.TextMeshPro`、`TMPro.TextMeshProUGUI` 或 `UnityEngine.UI.Text` 组件，并设置 `text`。文本对象必须位于你自己的内容中，运行时会拒绝对内容外部对象的写入。

## TextMeshPro（不使用 Canvas）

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

## TextMeshPro（使用 Canvas）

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

## 旧版 Unity UI Text（不推荐）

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
