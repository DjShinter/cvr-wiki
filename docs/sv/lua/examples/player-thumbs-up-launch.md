---
title: "Uppåtkraft med handgesten tummen upp"
description: "Ett skript som skjuter den lokala spelaren uppåt när spelaren gör tummen upp med båda händerna."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

När den lokala spelaren gör tummen upp med båda händerna (gest `2`) skjuter skriptet spelaren uppåt. Som världsskript fungerar exemplet alltid, medan `AddForce` på en avatar eller prop bara har effekt om både världen och spelarens rörelseinställningar tillåter flygning. Villkoren beskrivs i [PlayerAPI](../api/player-api#who-can-call-what).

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
