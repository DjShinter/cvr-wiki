---
title: "عرض النص في الواجهة"
description: "تعيين النص المعروض من Lua عبر مكوّنات TextMeshPro أو TextMeshProUGUI أو UI Text القديم."
tags: [lua, recipes]
sourceHash: "431d6f134f50"
---

لعرض النص برمجيًا، يُربط كائن GameObject الذي يحمل النص بالاسم `textGameObject`، ثم يُبحث عن مكوّنه بالاسم، سواء أكان `TMPro.TextMeshPro` أم `TMPro.TextMeshProUGUI` أم `UnityEngine.UI.Text`، وتُعيَّن قيمة الخاصية `text`. يلزم أولًا تحميل الوحدة التي ينتمي إليها المكوّن (`TextMeshPro` أو `UnityEngine.UI`) حتى يمكن استخدام المكوّن الذي تعيده دالة البحث في Lua. ويجب أن يكون كائن النص داخل المحتوى الذي يتبعه النص البرمجي، لأن تعيين `text` على أي كائن خارجه يتسبّب في خطأ في الوصول ويوقف النص البرمجي.

عند ربط مكوّن النص نفسه بدلًا من كائن GameObject الذي يحمله (باستخدام الزر C بجوار الإدخال في Bound Objects)، يمكن الاستغناء عن `GetComponent` وتعيين `BoundObjects.textGameObject.text` مباشرةً. تحمّل اللعبة الوحدة المناسبة للمكوّن المربوط تلقائيًا.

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

لا تتيح مكوّنات TextMeshPro في Lua سوى عدد قليل من الأعضاء (`text` و`fontSize` و`color` و`alpha` و`alignment` و`outlineColor` و`outlineWidth` و`SetText`)، وترد في [دليل الربط](../api/bindings#textmeshpro). ولاختبار المثال، يُرفع المحتوى ويُفحص كائن النص الذي يُفترض أن يعرض السطر المتضمّن كلمة "Success". وإذا لم يظهر، توضّح وحدة تحكّم Lua في القائمة الرئيسية ما إذا كانت قيمة المكوّن `nil` (بسبب خطأ في اسم النوع أو الكائن) أم أن النص البرمجي توقف بسبب خطأ.
