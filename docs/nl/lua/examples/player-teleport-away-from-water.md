---
title: "Uit het water teleporteren"
description: "Teleporteer de lokale speler naar een vaste positie zodra die volledig ondergedompeld is."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Dit script teleporteert de lokale speler naar een vaste positie zodra die volledig ondergedompeld is, dus zodra `ImmersionDepth` de waarde `1` bereikt. Gebruik het als wereldscript. Scripts op avatars en props kunnen de speler alleen verplaatsen als zowel de wereld als de bewegingsinstellingen van de speler vliegen toestaan. Zie [PlayerAPI](../api/player-api#who-can-call-what).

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