---
title: "Impulso con ambos pulgares en alto"
description: "Un script que impulsa al jugador local hacia arriba al detectar el gesto del pulgar levantado en ambas manos."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

El script impulsa al jugador local hacia arriba al detectar el gesto `2` en ambas manos, con los pulgares levantados. El impulso funciona siempre si el script forma parte de un mundo. En un avatar o un prop, `AddForce` solo aplica la fuerza si tanto el mundo como los ajustes de movimiento del jugador permiten el vuelo, tal como se detalla en [PlayerAPI](../api/player-api#who-can-call-what).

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