---
title: "Se téléporter hors de l’eau"
description: "Téléportez le joueur local à une position précise dès qu’il est entièrement immergé."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Ce script téléporte le joueur local à une position fixe dès qu’il est entièrement sous l’eau, quand `ImmersionDepth` atteint `1`. Utilisez-le comme script de monde. Les scripts d’avatar et de prop peuvent déplacer le joueur uniquement si le monde autorise le vol et si les paramètres de déplacement du joueur le permettent. Consultez la page [PlayerAPI](../api/player-api#who-can-call-what) pour plus de détails.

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
