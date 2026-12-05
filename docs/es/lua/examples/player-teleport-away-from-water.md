---
title: "Salir del agua por teletransporte"
description: "Teletransporta al jugador local a una posición concreta cuando se sumerge por completo."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Este script teletransporta al jugador local a una posición fija cuando se sumerge por completo, es decir, cuando `ImmersionDepth` llega a `1`. Úsalo como script de mundo. Los scripts de avatares y objetos generables solo pueden mover al jugador si el mundo permite volar y los ajustes de movimiento del jugador lo permiten, como se explica en [PlayerAPI](../api/player-api#who-can-call-what).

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