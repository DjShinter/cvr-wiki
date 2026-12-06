---
title: "تعطيل GameObject في جلسة العالم الرئيسي للاعب"
description: "نص برمجي يعطّل GameObject إذا كانت الجلسة الحالية جلسة العالم الرئيسي للاعب."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

يعطّل هذا النص البرمجي GameObject في جلسة العالم الرئيسي للاعب. ويُربط الكائن بالاسم `TargetGameObject` ضمن حقل Bound Objects في المكوّن، ليعطّله النص عند بدء التشغيل متى تحقّق الشرط `InstancesAPI.IsHomeInstance`.

```lua

-- Start is called before the first frame update
function Start()
    -- Get the bound GameObject
    local targetGameObject = BoundObjects.TargetGameObject
    if not targetGameObject then
        print("Error! Target GameObject not bound.")
        return
    end

    -- Check if the current instance is the home instance
    local isHomeInstance = InstancesAPI.IsHomeInstance

    if isHomeInstance then
        targetGameObject:SetActive(false)
        print("The current instance is the home instance. Disabling the target GameObject.")
    else
        print("The current instance is not the home instance. The target GameObject remains active.")
    end
end

```
