---
title: "تعطيل GameObject في عالمك الرئيسي"
description: "عطّل كائن GameObject حين تكون الجلسة الحالية جلسة العالم الرئيسي للاعب."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

يعطّل هذا النص البرمجي كائن GameObject عندما تكون في جلسة عالمك الرئيسي. اربط الكائن باسم `TargetGameObject` في حقل Bound Objects في المكوّن. يعطّله النص البرمجي عند بدء التشغيل إذا كانت `InstancesAPI.IsHomeInstance` صحيحة.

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
