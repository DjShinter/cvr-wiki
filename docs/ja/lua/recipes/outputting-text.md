---
title: "UI へのテキスト表示"
description: "Lua から TextMeshPro、TextMeshProUGUI、旧式の UI Text コンポーネントの表示内容を設定します。"
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

Lua からテキストを表示するには、表示先のゲームオブジェクトを `textGameObject` として登録します。そのオブジェクトから `TMPro.TextMeshPro`、`TMPro.TextMeshProUGUI`、`UnityEngine.UI.Text` のうち使うコンポーネントを型名で取得し、`text` に表示する文字列を設定します。外部コンテンツへの書き込みは拒否されるため、表示先のゲームオブジェクトはスクリプトが属するコンテンツ内に置く必要があります。

## TextMeshPro（Canvas なし） [#textmeshpro-version-without-canvas]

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

## TextMeshPro（Canvas あり） [#textmeshpro-version-with-canvas]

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

## 旧式の Unity UI Text（非推奨） [#legacy-unity-ui-text-not-recommended]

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
