---
title: "双手竖拇指弹射玩家"
description: "当本地玩家双手都竖起拇指时，将其向上弹射。"
tags: [lua, example]
sourceHash: "51a183292d1f"
---

当本地玩家双手都竖起拇指（手势编号为 `2`）时，这个脚本会把玩家向上弹射。作为世界脚本使用时，它始终有效。放在角色或道具上时，只有在世界允许飞行且玩家的移动设置也允许时，`AddForce` 才会生效。详情见 [PlayerAPI](../api/player-api#who-can-call-what)。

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