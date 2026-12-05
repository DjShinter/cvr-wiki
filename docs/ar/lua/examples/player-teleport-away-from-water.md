---
title: "النقل الآني من الماء"
description: "انقل اللاعب المحلي آنيًا إلى موضع محدّد عندما يغمره الماء بالكامل."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

ينقل هذا النص البرمجي اللاعب المحلي آنيًا إلى موضع ثابت فور أن يغمره الماء بالكامل، أي عندما تبلغ قيمة `ImmersionDepth` الرقم `1`. استخدمه كنص برمجي للعالم. لا تستطيع نصوص الشخصيات الافتراضية والعناصر القابلة للاستدعاء تحريك اللاعب إلا إذا سمح العالم بالطيران وسمحت إعدادات الحركة لدى اللاعب بذلك، كما توضّح صفحة [PlayerAPI](../api/player-api#who-can-call-what).

```lua
UnityEngine = require("UnityEngine")

local function isPlayerFullyImmersed(player)
    return player.ImmersionDepth == 1
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player
    
    if localPlayer and isPlayerFullyImmersed(localPlayer) then
        local targetPosition = UnityEngine.NewVector3(0, 10, 0) -- Teleport to position (0, 10, 0)
        localPlayer:TeleportPlayerTo(targetPosition, false, true, false)
        print("Player fully immersed in water. Teleporting to (0, 10, 0).")
    end
end
```