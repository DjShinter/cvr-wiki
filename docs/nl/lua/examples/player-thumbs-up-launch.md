---
title: "Lancering met twee opgestoken duimen"
description: "Een Lua-script dat de lokale speler omhoog lanceert zodra die beide duimen opsteekt."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

Zodra de lokale speler beide duimen opsteekt (gebaar `2`), lanceert het script de speler omhoog. Als wereldscript werkt het altijd. Op een avatar of prop heeft `AddForce` alleen effect als zowel de wereld als de bewegingsinstellingen van de speler vliegen toestaan. Die voorwaarden staan bij [PlayerAPI](../api/player-api#who-can-call-what).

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