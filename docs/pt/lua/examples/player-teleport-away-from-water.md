---
title: "Teletransporte para fora da água"
description: "Teletransporte o jogador local para uma posição específica quando ele ficar totalmente submerso."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Este script teletransporta o jogador local para uma posição fixa assim que ele fica totalmente submerso, ou seja, quando `ImmersionDepth` chega a `1`. Use o script em um mundo. Scripts de avatar e de prop só podem mover o jogador se o mundo permitir o voo e as configurações de movimento do jogador também autorizarem a ação. Veja [PlayerAPI](../api/player-api#who-can-call-what).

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