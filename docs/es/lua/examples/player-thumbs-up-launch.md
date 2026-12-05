---
title: "Impulso con los dos pulgares arriba"
description: "Impulsa al jugador local hacia arriba cuando levanta los pulgares de ambas manos."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

Este script impulsa al jugador local hacia arriba cuando levanta los pulgares de ambas manos (gesto `2`). Como script de mundo, funciona siempre. En un avatar o un objeto generable, `AddForce` solo aplica el impulso si el mundo permite volar y los ajustes de movimiento del jugador lo permiten, como se explica en [PlayerAPI](../api/player-api#who-can-call-what).

```lua

UnityEngine = require("UnityEngine")

-- Function to check if both hands of a player are doing a thumbs up gesture
local function isPlayerDoubleThumbsUp(player)
    return player.Core.GestureLeftIdx == 2 and player.Core.GestureRightIdx == 2
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player
    
    if localPlayer and isPlayerDoubleThumbsUp(localPlayer) then
        local upwardForce = UnityEngine.NewVector3(0, 1000, 0) -- Create an upward force vector
        localPlayer:AddForce(upwardForce, UnityEngine.ForceMode.Impulse)
        print("Dual thumbs up detected! Launching local player upward.")
    end
end

```