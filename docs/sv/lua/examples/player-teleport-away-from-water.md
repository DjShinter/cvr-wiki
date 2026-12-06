---
title: "Teleportering ur vatten"
description: "Ett skript som teleporterar den lokala spelaren till en bestämd position när spelaren hamnar helt under vatten."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

När den lokala spelaren hamnar helt under vatten, vilket motsvarar att `ImmersionDepth` når `1`, teleporterar skriptet spelaren till en förutbestämd position. Använd exemplet som världsskript. För avatar- och propskript går det bara att flytta spelaren om både världen och spelarens rörelseinställningar tillåter flygning. Villkoren beskrivs i [PlayerAPI](../api/player-api#who-can-call-what).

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
