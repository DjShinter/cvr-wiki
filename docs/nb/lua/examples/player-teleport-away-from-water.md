---
title: "Teleporter ut av vannet"
description: "Teleporter den lokale spilleren til en bestemt posisjon når spilleren er helt under vann."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Dette skriptet teleporterer den lokale spilleren til en fast posisjon så snart spilleren er helt under vann, altså når `ImmersionDepth` når `1`. Bruk det som et verdensskript. Skript på avatarer og rekvisitter kan bare flytte spilleren hvis verdenen tillater flyging og spillerens bevegelsesinnstillinger tillater at skriptet flytter spilleren. Se [PlayerAPI](../api/player-api#who-can-call-what).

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
