---
title: "UI 텍스트 출력"
description: "Lua에서 TextMeshPro, TextMeshProUGUI 또는 레거시 UI의 Text 컴포넌트에 표시할 텍스트를 설정합니다."
tags: [lua, recipes]
sourceHash: "431d6f134f50"
---

스크립트에서 텍스트를 표시하려면 텍스트 게임 오브젝트를 `textGameObject`로 연결하고 `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI`, `UnityEngine.UI.Text` 중 해당 컴포넌트를 타입 이름으로 가져온 뒤 `text`를 설정합니다. 조회한 컴포넌트를 Lua에서 사용할 수 있도록 해당 컴포넌트가 속한 모듈(`TextMeshPro` 또는 `UnityEngine.UI`)을 먼저 불러옵니다. 텍스트 오브젝트는 스크립트와 같은 콘텐츠 안에 있어야 합니다. 다른 콘텐츠의 오브젝트에서 `text`를 설정하면 접근 오류가 발생하고 스크립트가 중지됩니다.

게임 오브젝트 대신 텍스트 컴포넌트 자체를 연결하면(Bound Objects 항목 옆의 C 버튼 사용) `GetComponent`를 호출하지 않고 `BoundObjects.textGameObject.text`를 직접 설정할 수 있습니다. 연결된 컴포넌트에 필요한 모듈은 게임이 자동으로 불러옵니다.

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

## 레거시 Unity UI Text (사용 비권장) [#legacy-unity-ui-text-not-recommended]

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

Lua에서 TextMeshPro 컴포넌트로 사용할 수 있는 멤버는 `text`, `fontSize`, `color`, `alpha`, `alignment`, `outlineColor`, `outlineWidth`, `SetText`로 제한됩니다. 자세한 내용은 [바인딩 목록](../api/bindings#textmeshpro)에 나와 있습니다. 테스트하려면 콘텐츠를 업로드하고 텍스트 오브젝트에 "Success"가 포함된 문구가 표시되는지 확인합니다. 표시되지 않으면 메인 메뉴의 Lua 콘솔에서 컴포넌트가 `nil`인지(타입 이름이나 오브젝트가 잘못된 경우), 또는 오류로 스크립트가 중지되었는지 확인할 수 있습니다.
