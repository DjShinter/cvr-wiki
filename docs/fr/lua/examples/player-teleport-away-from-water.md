---
title: "Téléportation hors de l’eau"
description: "Un script qui téléporte le joueur local à une position prédéfinie dès qu’il est entièrement immergé."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Ce script téléporte le joueur local à une position fixe dès que `ImmersionDepth` atteint `1`, c’est-à-dire dès que le joueur est entièrement sous l’eau. Utilisez-le comme script de monde. Comme le précise la page [PlayerAPI](../api/player-api#who-can-call-what), un script d’avatar ou de prop ne peut déplacer le joueur que si le monde autorise le vol et que les paramètres de déplacement du joueur le permettent.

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
