---
title: "Impulso com o gesto de polegar para cima"
description: "O gesto de polegar para cima com as duas mãos faz o script lançar o jogador local para cima."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

Quando o jogador local faz o gesto de polegar para cima (gesto `2`) com as duas mãos, o script o lança para cima. Em um script de mundo, o gesto sempre aciona o impulso. Em avatares e props, `AddForce` só tem efeito se o mundo permitir o voo e as configurações de movimento do jogador autorizarem a ação, como explica a página [PlayerAPI](../api/player-api#who-can-call-what).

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