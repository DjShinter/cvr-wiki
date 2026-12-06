---
title: "双手竖起拇指触发的向上弹射"
description: "本地玩家双手同时做出竖起拇指的手势时，脚本将其向上弹射。"
tags: [lua, example]
sourceHash: "51a183292d1f"
---

本地玩家双手都做出竖起拇指的手势（手势值为 `2`）时，脚本会将玩家向上弹射。这个效果在世界脚本中始终可用。如果将脚本挂载到 avatar 或道具上，只有世界允许飞行，且玩家的移动设置允许该脚本控制移动时，`AddForce` 才会生效。相关限制见 [PlayerAPI](../api/player-api#who-can-call-what)。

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