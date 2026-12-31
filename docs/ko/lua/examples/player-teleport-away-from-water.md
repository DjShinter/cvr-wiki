---
title: "물에 잠긴 플레이어의 텔레포트"
description: "로컬 플레이어가 물에 완전히 잠기면 지정한 위치로 텔레포트시키는 월드 스크립트입니다."
tags: [lua, example]
sourceHash: "4aacf3572580"
---

이 월드 스크립트는 깊은 물에 잠수한 플레이어를 물가로 되돌려 보내는 것처럼, 로컬 플레이어가 물에 완전히 잠기는 순간 지정된 위치로 텔레포트시킵니다. 매 프레임 로컬 플레이어의 상태를 읽고 `TeleportPlayerTo`로 이동시키는 방법을 보여 줍니다.

## 설정 [#setup]

1. CCK의 [Fluid Volume](/cck/components/fluid-volume)으로 플레이어가 수영할 수 있는 물을 월드에 만듭니다. 이 컴포넌트가 없으면 플레이어는 물에 잠긴 상태가 되지 않습니다.
2. 월드의 게임 오브젝트(예를 들어 `Scripts`라는 빈 오브젝트)에 `CVR Lua ClientBehaviour`를 추가합니다.
3. 아래 코드로 CVR Lua Script를 만든 뒤 Script Asset에 끌어다 놓습니다. `(0, 10, 0)`을 월드 내의 안전한 위치로 바꿉니다.

## 코드 [#code]

```lua
UnityEngine = require("UnityEngine")

local function isPlayerFullyImmersed(player)
    return player.ImmersionDepth >= 1
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player

    if localPlayer and isPlayerFullyImmersed(localPlayer) then
        local targetPosition = UnityEngine.NewVector3(0, 10, 0) -- Teleport to position (0, 10, 0)
        localPlayer.TeleportPlayerTo(targetPosition, false, true, false)
        print("Player fully immersed in water. Teleporting to (0, 10, 0).")
    end
end
```

## 동작 원리 [#how-it-works]

`ImmersionDepth`는 `0`(물에 들어가 있지 않음)부터 `1`(완전히 잠김)까지의 값을 가지며 로컬 플레이어에 대해서만 사용할 수 있습니다. 각 플레이어는 월드 스크립트의 사본을 실행하고 해당 사본은 로컬 플레이어만 이동시키므로, 모두 각자의 클라이언트에서 텔레포트합니다.

여기서 `TeleportPlayerTo(position, interpolate, updateGround, preserveVelocity)`는 보간 없이 플레이어를 즉시 이동시키고 새 위치의 접지 상태를 갱신합니다. 기존 속도를 유지하지 않으므로 텔레포트한 뒤에도 계속 가라앉는 현상을 방지합니다.

## 월드 외 콘텐츠에서의 사용 [#use-it-outside-a-world]

이 예제는 월드 스크립트로 사용합니다. 월드 스크립트는 항상 플레이어를 이동시킬 수 있습니다. 아바타나 프롭의 스크립트에서도 같은 함수를 호출할 수 있지만, 월드가 비행을 허용하고 플레이어의 입력 없이 이동할 수 있도록 해당 아바타나 프롭을 허용한 경우에만 적용됩니다(기본값은 자신과 친구의 콘텐츠). 이 조건을 충족하지 않으면 호출해도 아무 동작도 하지 않고 오류도 발생하지 않습니다. 자세한 규칙은 [호출 권한](../api/player-api#who-can-call-what)에 나와 있습니다.

## 테스트 [#test-it]

월드를 빌드한 뒤 물에 뛰어들어 완전히 잠길 때까지 아래로 헤엄칩니다. 지정한 위치에 도착하며, 메인 메뉴의 Lua 콘솔에는 텔레포트할 때마다 "Teleporting"이 포함된 메시지가 한 번 표시됩니다.
