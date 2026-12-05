---
title: "Skyt spilleren opp med tomlene"
description: "Skyt den lokale spilleren opp i lufta når begge hendene viser tommel opp."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

Dette skriptet skyter den lokale spilleren opp i lufta når begge hendene viser tommel opp (håndbevegelse `2`). Som verdensskript virker det alltid. På en avatar eller rekvisitt virker `AddForce` bare hvis verdenen tillater flyging og spillerens bevegelsesinnstillinger tillater at skriptet flytter spilleren. Se [PlayerAPI](../api/player-api#who-can-call-what).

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
