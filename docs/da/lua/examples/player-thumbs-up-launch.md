---
title: "Afsæt med begge tommelfingre opad"
description: "Et script, der giver den lokale spiller et skub opad, når spilleren viser tommel op med begge hænder."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

Scriptet giver den lokale spiller et skub opad, når begge hænder viser tommel op (håndgestus `2`). Som verdensscript virker det altid, mens `AddForce` i et avatarscript eller propscript kun har virkning, hvis både verdenen og spillerens bevægelsesindstillinger tillader flyvning. Betingelserne er beskrevet under [PlayerAPI](../api/player-api#who-can-call-what).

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
