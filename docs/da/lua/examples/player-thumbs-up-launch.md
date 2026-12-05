---
title: "Skyd spilleren op med begge tommelfingre"
description: "Skyd den lokale spiller opad, når spilleren giver tommel op med begge hænder."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

Scriptet skyder den lokale spiller opad, når spilleren giver tommel op med begge hænder (gestus `2`). Som verdensscript virker det altid. På en avatar eller prop virker `AddForce` kun, hvis verdenen tillader flyvning, og spillerens bevægelsesindstillinger tillader det. Se [PlayerAPI](../api/player-api#who-can-call-what).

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