---
title: "完全浸没时的传送"
description: "本地玩家完全没入水中时，脚本将其传送到指定位置。"
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

本地玩家完全没入水中、`ImmersionDepth` 达到 `1` 时，脚本就会将玩家传送到固定位置。此示例用作世界脚本。对于 avatar 或道具脚本，世界必须允许飞行，且玩家的移动设置必须允许该脚本控制移动，脚本才能移动玩家。相关限制见 [PlayerAPI](../api/player-api#who-can-call-what)。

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