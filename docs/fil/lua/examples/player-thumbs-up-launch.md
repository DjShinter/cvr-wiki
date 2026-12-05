---
title: "Paglunsad sa Manlalaro Gamit ang Thumbs Up"
description: "Ilunsad ang lokal na manlalaro paitaas kapag naka-thumbs up ang dalawang kamay niya."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

Inilulunsad ng script na ito ang lokal na manlalaro paitaas kapag naka-thumbs up ang dalawang kamay niya (galaw ng kamay na may value na `2`). Lagi itong gumagana bilang world script. Sa avatar o prop, gumagana lang ang `AddForce` kung pinapayagan ang flight sa world at pinapayagan din ito ng mga setting ng manlalaro para sa paggalaw. Tingnan ang paliwanag sa [PlayerAPI](../api/player-api#who-can-call-what).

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