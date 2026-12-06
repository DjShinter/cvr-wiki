---
title: "النقل الآني عند الغمر بالماء"
description: "نص برمجي ينقل اللاعب المحلي آنيًا إلى موضع محدّد عند غمره بالكامل بالماء."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

ما إن يغمر الماء اللاعب المحلي بالكامل، أي حين تصل قيمة `ImmersionDepth` إلى `1`، حتى ينقله هذا النص البرمجي آنيًا إلى موضع ثابت. المثال مخصّص للعالم، إذ لا تستطيع النصوص البرمجية المرتبطة بالأفاتارات أو العناصر القابلة للاستدعاء تحريك اللاعب إلا إذا سمح العالم بالطيران وسمحت به إعدادات حركة اللاعب، وفق الشروط الموضّحة في صفحة [PlayerAPI](../api/player-api#who-can-call-what).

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