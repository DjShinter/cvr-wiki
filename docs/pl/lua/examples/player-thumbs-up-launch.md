---
title: "Wybicie gracza gestem kciuka w górę"
description: "Wybij lokalnego gracza w górę, gdy uniesie oba kciuki."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

Ten skrypt wybija lokalnego gracza w górę, gdy gracz uniesie oba kciuki (gest `2` na obu dłoniach). W skrypcie świata działa zawsze. Na awatarze lub rekwizycie `AddForce` zadziała tylko wtedy, gdy zarówno świat, jak i ustawienia ruchu gracza pozwalają na lot. Szczegóły znajdziesz na stronie [PlayerAPI](../api/player-api#who-can-call-what).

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
