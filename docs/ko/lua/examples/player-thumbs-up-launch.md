---
title: "양손 엄지 동작으로 플레이어 띄우기"
description: "양손의 엄지를 함께 들어 올리면 로컬 플레이어를 위로 띄우는 스크립트입니다."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

로컬 플레이어가 양손의 엄지를 들어 올리는 손동작(`2`)을 하면 스크립트가 플레이어를 위로 띄웁니다. 월드 스크립트로 쓰면 항상 동작하지만, 아바타나 프롭에서는 월드가 비행을 허용하고 플레이어의 이동 설정에서도 스크립트에 의한 이동을 허용할 때만 `AddForce`가 힘을 가합니다. 자세한 권한 조건은 [PlayerAPI](../api/player-api#who-can-call-what)에 나와 있습니다.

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