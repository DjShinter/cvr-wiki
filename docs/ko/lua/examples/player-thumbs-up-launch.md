---
title: "양손 엄지 동작으로 플레이어 띄우기"
description: "양손의 엄지를 들어 올리면 로컬 플레이어를 위로 띄우는 월드 스크립트입니다."
tags: [lua, example]
sourceHash: "13c1cd64a0a5"
---

이 월드 스크립트는 로컬 플레이어가 양손의 엄지를 들어 올리는 손동작을 하면 공중으로 띄웁니다. `Player.Core`에서 플레이어의 손동작을 읽고 매 프레임마다 실행하는 대신 손동작당 한 번만 `LaunchCharacter`로 플레이어를 움직이는 방법을 보여 줍니다.

## 설정 [#setup]

1. 월드의 게임 오브젝트에 `CVR Lua ClientBehaviour`를 추가합니다.
2. 아래 코드로 CVR Lua Script를 만든 뒤 Script Asset에 끌어다 놓습니다.

## 코드 [#code]

```lua
UnityEngine = require("UnityEngine")

local LAUNCH_SPEED = 8 -- metres per second, straight up
local wasThumbsUp = false

-- Gesture 2 is a thumbs up.
local function isPlayerDoubleThumbsUp(player)
    return player.Core.GestureLeftIdx == 2 and player.Core.GestureRightIdx == 2
end

function Update()
    local localPlayer = PlayerAPI.LocalPlayer
    if not localPlayer then return end

    local thumbsUp = isPlayerDoubleThumbsUp(localPlayer)
    -- Launch on the frame the gesture starts, not on every frame it is held.
    if thumbsUp and not wasThumbsUp then
        -- Let go of the ground first, the way the game does for its own launches.
        localPlayer.PauseGroundConstraint()
        localPlayer.LaunchCharacter(UnityEngine.NewVector3(0, LAUNCH_SPEED, 0), true)
        print("Dual thumbs up detected! Launching local player upward.")
    end
    wasThumbsUp = thumbsUp
end
```

## 동작 원리 [#how-it-works]

`Player.Core`에는 플레이어의 Animator 핵심 파라미터 값이 들어 있습니다. `GestureLeftIdx`와 `GestureRightIdx`는 각 손의 손동작 값을 정수로 반올림한 것입니다. `2`는 엄지를 들어 올린 손동작을 뜻하며, 나머지 값은 [손동작 값](../api/player-api#gesture-values)에 나와 있습니다. 스크립트는 이전 프레임의 상태를 `wasThumbsUp`에 기록하므로 손동작을 유지해도 한 번만 위로 띄웁니다.

`LaunchCharacter(velocity, overrideVerticalVelocity)`는 플레이어의 이동 속도에 지정한 속도를 더합니다. 두 번째 인수로 `true`를 전달하면 기존 수직 속도를 더하는 대신 대체하므로 서 있든 떨어지는 중이든 같은 높이로 뛰어오릅니다. 지면에 서 있는 플레이어에게는 접지 제약이 적용되므로 띄우기 직전에 `PauseGroundConstraint()`로 0.1초 동안 이 제약을 해제합니다. 각 플레이어는 월드 스크립트의 사본을 실행하며 자기 자신만 위로 띄웁니다.

## 월드 외 콘텐츠에서의 사용 [#use-it-outside-a-world]

월드 스크립트로 사용하면 항상 동작합니다. 아바타나 프롭에서는 월드가 비행을 허용하고 플레이어가 입력 없이 이동할 수 있도록 해당 콘텐츠를 허용한 경우에만 `LaunchCharacter`, `PauseGroundConstraint`, `AddForce`가 적용됩니다. 그 외에는 아무 동작도 하지 않습니다. 자세한 규칙은 [호출 권한](../api/player-api#who-can-call-what)에 나와 있습니다.

## 테스트 [#test-it]

월드를 빌드한 뒤 VR로 접속해 양손의 엄지를 들어 올립니다. 공중으로 한 번 뛰어오릅니다. 손을 내렸다가 같은 손동작을 반복하면 또 뛰어오르며, 메인 메뉴의 Lua 콘솔에는 그때마다 메시지가 표시됩니다.
