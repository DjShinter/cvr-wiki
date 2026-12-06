---
title: "Pag-teleport mula sa tubig"
description: "Pag-teleport ng lokal na manlalaro sa nakatakdang posisyon kapag ganap na siyang nakalubog sa tubig."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Sa sandaling ganap na makalubog sa tubig ang lokal na manlalaro, aabot ang `ImmersionDepth` sa `1` at ite-teleport siya ng script sa nakatakdang posisyon. Gamitin ito bilang world script dahil sa avatar o prop, maaari lamang ilipat ng script ang manlalaro kung pinapayagan ng world ang flight at pinahihintulutan ng mga setting sa paggalaw ng manlalaro ang paglipat, gaya ng ipinaliliwanag sa [PlayerAPI](../api/player-api#who-can-call-what).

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
