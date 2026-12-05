---
title: "Mag-teleport Paalis sa Tubig"
description: "I-teleport ang lokal na manlalaro sa isang tiyak na posisyon kapag lubog na lubog siya sa tubig."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Ite-teleport ng script na ito ang lokal na manlalaro sa isang nakatakdang posisyon kapag lubog na lubog na siya sa tubig, ibig sabihin, umabot na ang `ImmersionDepth` sa `1`. Gamitin ito bilang world script. Sa avatar o prop, maigalaw lang ng script ang manlalaro kung pinapayagan ang flight sa world at pinapayagan din ito ng mga setting ng manlalaro para sa paggalaw. Tingnan ang paliwanag sa [PlayerAPI](../api/player-api#who-can-call-what).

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
