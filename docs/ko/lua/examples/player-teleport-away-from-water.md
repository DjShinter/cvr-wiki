---
title: "물에 잠긴 플레이어의 텔레포트"
description: "물에 완전히 잠긴 로컬 플레이어를 지정한 위치로 텔레포트시키는 스크립트입니다."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

이 스크립트는 로컬 플레이어가 물에 완전히 잠겨 `ImmersionDepth`가 `1`에 도달하면 플레이어를 미리 정한 위치로 텔레포트시킵니다. 아바타나 프롭의 스크립트로 플레이어를 옮기려면 월드에서 비행을 허용하고 플레이어의 이동 설정에서도 스크립트에 의한 이동을 허용해야 하므로, 이 예제는 월드에 연결합니다. 자세한 권한 조건은 [PlayerAPI](../api/player-api#who-can-call-what)에 나와 있습니다.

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