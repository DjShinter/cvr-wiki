---
title: "엄지를 들어 플레이어 띄우기"
description: "양손으로 엄지를 들어 올리는 손동작을 하면 로컬 플레이어를 위로 띄웁니다."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

이 스크립트는 양손으로 엄지를 들어 올리면(손동작 `2`) 로컬 플레이어를 위로 띄웁니다. 월드 스크립트로 쓰면 항상 동작합니다. 아바타나 프롭에서 `AddForce`를 사용하려면 월드에서 비행을 허용하고 플레이어의 이동 설정에서도 이를 허용해야 합니다. 자세한 조건은 [PlayerAPI](../api/player-api#who-can-call-what)를 참고하세요.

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