---
title: "Teleport from Water"
description: "Teleport the local player to a specific position when they are fully immersed in water."
tags: [lua, example]
---

This script teleports the local player to a fixed position once they are fully under water, meaning `ImmersionDepth` reaches `1`. Use it as a world script. Avatar and prop scripts can only move the player when the world allows flight and the player's movement settings allow it, as explained in [PlayerAPI](../api/player-api#who-can-call-what).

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