---
title: "Teleportera ur vattnet"
description: "Teleportera den lokala spelaren till en bestämd position när spelaren är helt under vatten."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Skriptet teleporterar den lokala spelaren till en fast position så fort spelaren är helt under vatten, alltså när `ImmersionDepth` når `1`. Använd det som världsskript. Avatar- och propskript kan bara flytta spelaren om både världen och spelarens rörelseinställningar tillåter flygning. Läs mer i [PlayerAPI](../api/player-api#who-can-call-what).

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
