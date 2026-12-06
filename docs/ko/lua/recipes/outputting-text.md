---
title: "UI 텍스트 출력"
description: "Lua에서 TextMeshPro, TextMeshProUGUI 또는 레거시 UI의 Text 컴포넌트에 표시할 텍스트를 지정하는 방법입니다."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

텍스트를 표시할 게임 오브젝트를 `textGameObject`로 연결한 뒤, `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI`, `UnityEngine.UI.Text` 중 해당 컴포넌트를 타입 이름으로 가져와 `text`에 표시할 내용을 지정합니다. 스크립트가 콘텐츠 밖의 오브젝트에 값을 쓰려 하면 거부되므로 텍스트 오브젝트는 스크립트와 같은 콘텐츠 안에 둡니다.

## TextMeshPro (Canvas 미사용) [#textmeshpro-version-without-canvas]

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

## TextMeshPro (Canvas 사용) [#textmeshpro-version-with-canvas]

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

## 레거시 Unity UI의 Text (사용 비권장) [#legacy-unity-ui-text-not-recommended]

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
