---
title: "UI にテキストを表示する"
description: "Lua から TextMeshPro、TextMeshProUGUI、旧式の UI Text コンポーネントにテキストを設定します。"
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

スクリプトからテキストを表示するには、テキストを表示する GameObject を `textGameObject` としてバインドしてください。次に、`TMPro.TextMeshPro`、`TMPro.TextMeshProUGUI`、`UnityEngine.UI.Text` のいずれかのコンポーネントを名前で取得し、`text` を設定します。外部コンテンツへの書き込みは拒否されるため、テキストを表示するオブジェクトは自分のコンテンツ内に配置してください。

## TextMeshPro（Canvas を使わない場合）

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

## TextMeshPro（Canvas を使う場合）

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

## 旧式の Unity UI Text（非推奨）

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
