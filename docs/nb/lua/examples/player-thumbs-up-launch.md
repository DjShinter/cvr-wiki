---
title: "Oppskyting med tommel opp"
description: "Et skript som skyter den lokale spilleren opp i luften når begge hendene viser tommel opp."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

Når den lokale spilleren viser tommel opp med begge hender (håndbevegelse `2`), skyter skriptet spilleren opp i luften. Dette virker alltid som verdensskript, mens `AddForce` på en avatar eller prop bare har virkning hvis verdenen tillater flyging og spillerens bevegelsesinnstillinger tillater at skript styrer bevegelsen. Vilkårene er beskrevet i [PlayerAPI](../api/player-api#who-can-call-what).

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
