---
title: "물에서 텔레포트"
description: "로컬 플레이어가 물에 완전히 잠기면 지정된 위치로 텔레포트합니다."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

이 스크립트는 로컬 플레이어가 물에 완전히 잠겨 `ImmersionDepth`가 `1`이 되면 미리 정한 위치로 텔레포트시킵니다. 월드 스크립트로 사용하세요. 아바타나 프롭의 스크립트가 플레이어를 이동시키려면 월드에서 비행을 허용하고 플레이어의 이동 설정에서도 이를 허용해야 합니다. 자세한 조건은 [PlayerAPI](../api/player-api#who-can-call-what)를 참고하세요.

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