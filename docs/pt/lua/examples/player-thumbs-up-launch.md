---
title: "Lançar o jogador com o gesto de polegar para cima"
description: "Lance o jogador local para cima quando ele fizer o gesto de polegar para cima com as duas mãos."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

Este script lança o jogador local para cima quando ele faz o gesto de polegar para cima (gesto `2`) com as duas mãos. Em um script de mundo, isso sempre funciona. Em um avatar ou prop, `AddForce` só tem efeito se o mundo permitir o voo e as configurações de movimento do jogador também autorizarem a ação. Veja [PlayerAPI](../api/player-api#who-can-call-what).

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