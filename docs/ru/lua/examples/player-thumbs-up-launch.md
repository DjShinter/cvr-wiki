---
title: "Подбрасывание игрока жестом «большой палец вверх»"
description: "Скрипт подбрасывает локального игрока, когда тот показывает обеими руками жест «большой палец вверх»."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

Скрипт подбрасывает локального игрока, когда значение жеста для обеих рук равно `2` и соответствует жесту «большой палец вверх». Если скрипт добавлен в мир, он срабатывает всегда. На аватаре или предмете вызов `AddForce` действует, только если в мире разрешён полёт, а настройки игрока допускают управление движением из скрипта. Эти ограничения описаны в [справочнике PlayerAPI](../api/player-api#who-can-call-what).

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