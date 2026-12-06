---
title: "Propulsion du joueur avec les deux pouces levés"
description: "Un script qui propulse le joueur local vers le haut lorsqu’il lève les deux pouces."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

Lorsque le joueur local fait le geste du pouce levé (geste `2`) des deux mains, le script le propulse vers le haut. La propulsion fonctionne dans tous les cas avec un script de monde. Sur un avatar ou un prop, en revanche, `AddForce` n’a d’effet que si le monde autorise le vol et que les paramètres de déplacement du joueur le permettent, comme le précise la page [PlayerAPI](../api/player-api#who-can-call-what).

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
