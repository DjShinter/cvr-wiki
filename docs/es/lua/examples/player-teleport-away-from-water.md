---
title: "Teletransporte desde el agua"
description: "Un script que teletransporta al jugador local a una posición concreta cuando queda totalmente sumergido."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

En cuanto el jugador local queda totalmente sumergido, es decir, cuando `ImmersionDepth` alcanza `1`, el script lo teletransporta a una posición fija. El ejemplo está pensado para usarse como script de mundo, ya que los scripts de avatares y props solo pueden mover al jugador si tanto el mundo como los ajustes de movimiento del jugador permiten el vuelo. Las condiciones de acceso se detallan en [PlayerAPI](../api/player-api#who-can-call-what).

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