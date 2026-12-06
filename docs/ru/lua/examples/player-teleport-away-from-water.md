---
title: "Телепортация из воды"
description: "Телепортация локального игрока в заданную точку при полном погружении в воду."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Скрипт телепортирует локального игрока в заданную точку, как только `ImmersionDepth` достигает `1`, что соответствует полному погружению в воду. Используйте этот скрипт в мире. Скрипты аватаров и предметов могут перемещать игрока, только если в мире разрешён полёт, а настройки игрока допускают управление движением из скрипта. Эти ограничения описаны в [справочнике PlayerAPI](../api/player-api#who-can-call-what).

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