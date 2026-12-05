---
title: "从水中传送出去"
description: "在本地玩家完全浸没在水中时，将其传送到指定位置。"
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

当本地玩家完全浸没，也就是 `ImmersionDepth` 达到 `1` 时，这个脚本会把玩家传送到固定位置。把它用作世界脚本。角色和道具上的脚本只有在世界允许飞行且玩家的移动设置也允许时，才能移动玩家。详情见 [PlayerAPI](../api/player-api#who-can-call-what)。

```lua
UnityEngine = require("UnityEngine")

local function isPlayerFullyImmersed(player)
    return player.ImmersionDepth == 1
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player
    
    if localPlayer and isPlayerFullyImmersed(localPlayer) then
        local targetPosition = UnityEngine.NewVector3(0, 10, 0) -- Teleport to position (0, 10, 0)
        localPlayer:TeleportPlayerTo(targetPosition, false, true, false)
        print("Player fully immersed in water. Teleporting to (0, 10, 0).")
    end
end
```