---
title: "Teletransporte para fora da água"
description: "O script teletransporta o jogador local para uma posição definida assim que ele fica totalmente submerso."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Assim que o jogador local fica totalmente submerso, o valor de `ImmersionDepth` chega a `1` e o script o teletransporta para uma posição fixa. Use o exemplo como script de mundo, pois scripts de avatares e props só podem mover o jogador se o mundo permitir o voo e as configurações de movimento do jogador autorizarem a ação, como explica a página [PlayerAPI](../api/player-api#who-can-call-what).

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