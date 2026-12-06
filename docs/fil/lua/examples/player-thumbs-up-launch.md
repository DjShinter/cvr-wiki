---
title: "Pagtulak paitaas gamit ang thumbs up"
description: "Itinutulak ng script paitaas ang lokal na manlalaro kapag parehong naka-thumbs up ang dalawang kamay."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

Itinutulak ng script paitaas ang lokal na manlalaro kapag sabay na naka-thumbs up ang dalawang kamay (galaw ng kamay na may value na `2`). Palaging gumagana ang script sa world. Sa avatar o prop, may epekto lamang ang `AddForce` kung pinapayagan ng world ang flight at pinahihintulutan ng mga setting sa paggalaw ng manlalaro ang pagtulak, gaya ng nakasaad sa [PlayerAPI](../api/player-api#who-can-call-what).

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
