---
title: "Propulser le joueur avec les pouces levés"
description: "Propulsez le joueur local vers le haut lorsqu’il lève les deux pouces."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

Ce script propulse le joueur local vers le haut lorsque ses deux mains font le geste du pouce levé (geste `2`). Dans un script de monde, le geste fonctionne dans tous les cas. Sur un avatar ou un prop, `AddForce` agit uniquement si le monde autorise le vol et si les paramètres de déplacement du joueur le permettent. Consultez la page [PlayerAPI](../api/player-api#who-can-call-what) pour plus de détails.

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
