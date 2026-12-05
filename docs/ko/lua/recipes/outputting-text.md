---
title: "UI에 텍스트 출력하기"
description: "Lua에서 TextMeshPro, TextMeshProUGUI 또는 레거시 UI Text 컴포넌트의 텍스트를 설정합니다."
tags: [lua, recipes]
sourceHash: "3db8c718060b"
---

스크립트에서 텍스트를 표시하려면 텍스트 GameObject를 `textGameObject`로 연결하세요. 그런 다음 `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI`, `UnityEngine.UI.Text` 중 해당하는 컴포넌트를 이름으로 가져와 `text`를 설정하세요. 스크립트가 자기 콘텐츠 밖의 오브젝트에 값을 쓰려고 하면 거부되므로 텍스트 오브젝트는 스크립트와 같은 콘텐츠 안에 있어야 합니다.

## TextMeshPro (Canvas 없이 사용)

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

## TextMeshPro (Canvas에서 사용)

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

## 레거시 Unity UI Text (권장하지 않음)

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
