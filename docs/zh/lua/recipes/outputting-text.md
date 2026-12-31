---
title: "UI 文本显示"
description: "通过 Lua 设置 TextMeshPro、TextMeshProUGUI 或旧版 UI Text 组件显示的文本。"
tags: [lua, recipes]
sourceHash: "431d6f134f50"
---

要通过脚本显示文本，先将承载文本的 GameObject 绑定为 `textGameObject`，再按类型名获取其 `TMPro.TextMeshPro`、`TMPro.TextMeshProUGUI` 或 `UnityEngine.UI.Text` 组件，并设置 `text` 属性。应先加载组件所属的模块（`TextMeshPro` 或 `UnityEngine.UI`），才能在 Lua 中使用获取到的组件。文本对象必须位于脚本所属的内容内，尝试设置其他对象的 `text` 会引发访问错误并停止脚本。

如果通过 Bound Objects 条目旁的 C 按钮直接绑定文本组件，无需绑定其 GameObject 并调用 `GetComponent`，可以直接设置 `BoundObjects.textGameObject.text`。游戏会为已绑定的组件加载相应模块。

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

在 Lua 中，TextMeshPro 组件只提供少量成员（`text`、`fontSize`、`color`、`alpha`、`alignment`、`outlineColor`、`outlineWidth` 和 `SetText`），详见[绑定目录](../api/bindings#textmeshpro)。测试时，上传内容并查看文本对象，应能看到带有“Success”的一行文本。如果没有显示，可在主菜单的 Lua 控制台中查看是组件值为 `nil`（类型名或对象有误），还是脚本因错误而停止。
