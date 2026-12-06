---
title: "Teleportatie uit het water"
description: "Een wereldscript dat de lokale speler naar een vaste positie teleporteert zodra die volledig onder water is."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Zodra de lokale speler volledig onder water is en `ImmersionDepth` dus `1` bereikt, teleporteert dit script de speler naar een vaste positie. Gebruik het als wereldscript, want een avatar- of propscript kan de speler alleen verplaatsen als zowel de wereld als de bewegingsinstellingen van de speler vliegen toestaan. Die voorwaarden staan bij [PlayerAPI](../api/player-api#who-can-call-what).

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