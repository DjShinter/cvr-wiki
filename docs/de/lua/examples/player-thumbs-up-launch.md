---
title: "Mit beiden Daumen hoch abheben"
description: "Schleudere den lokalen Spieler nach oben, wenn er mit beiden Händen die Daumen-hoch-Geste macht."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

Dieses Skript schleudert den lokalen Spieler nach oben, wenn er beide Daumen hebt (Geste `2`). Als Weltskript funktioniert es immer. Auf einem Avatar oder Prop wirkt `AddForce` nur, wenn die Welt das Fliegen erlaubt und die Bewegungseinstellungen des Spielers es zulassen. Einzelheiten findest du unter [PlayerAPI](../api/player-api#who-can-call-what).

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
