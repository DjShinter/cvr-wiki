---
title: "UI へのテキスト表示"
description: "Lua から TextMeshPro、TextMeshProUGUI、旧式の UI Text コンポーネントに表示する文字列を設定します。"
tags: [lua, recipes]
sourceHash: "431d6f134f50"
---

スクリプトからテキストを表示するには、テキストのゲームオブジェクトを `textGameObject` として登録し、`TMPro.TextMeshPro`、`TMPro.TextMeshProUGUI`、`UnityEngine.UI.Text` のうち使用するコンポーネントを型名で取得して、`text` を設定します。取得したコンポーネントを Lua から操作できるように、先に対応するモジュール（`TextMeshPro` または `UnityEngine.UI`）を読み込みます。テキストのオブジェクトはスクリプトが属するコンテンツ内に置く必要があります。コンテンツ外のオブジェクトの `text` を設定しようとするとアクセスエラーが発生し、スクリプトが停止します。

ゲームオブジェクトの代わりにテキストコンポーネントそのものを登録する場合（Bound Objects の項目の横にある C ボタンを使用）、`GetComponent` を省いて `BoundObjects.textGameObject.text` を直接設定できます。登録したコンポーネントに対応するモジュールはゲームが読み込みます。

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

Lua から TextMeshPro コンポーネントで利用できるメンバーは `text`、`fontSize`、`color`、`alpha`、`alignment`、`outlineColor`、`outlineWidth`、`SetText` に限られます。一覧は[バインディング一覧](../api/bindings#textmeshpro)にあります。テストするには、コンテンツをアップロードしてテキストのオブジェクトに「Success」を含む行が表示されることを確認します。表示されない場合は、メインメニューの Lua コンソールで、型名やオブジェクトの指定が間違っていてコンポーネントが `nil` になったのか、エラーでスクリプトが停止したのかを確認できます。
