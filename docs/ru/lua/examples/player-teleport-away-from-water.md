---
title: "Телепортация из воды"
description: "Телепортируйте локального игрока в заданную точку при полном погружении в воду."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Скрипт телепортирует локального игрока в заданную точку, как только тот полностью погружается в воду и `ImmersionDepth` достигает `1`. Используйте его как скрипт мира. Скрипты на аватарах и предметах могут перемещать игрока, только если в мире разрешён полёт и настройки перемещения игрока это допускают. Подробнее об этом на странице [PlayerAPI](../api/player-api#who-can-call-what).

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