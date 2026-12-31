---
title: "아바타 착용자 시점의 레이캐스트"
description: "착용자의 시점에서 물과 원격 플레이어 레이어를 대상으로 레이캐스트를 실행하는 아바타 스크립트입니다."
tags: [lua, example]
sourceHash: "74b99f8c2404"
---

이 아바타 스크립트는 착용자가 바라보는 방향으로 레이를 쏘고 그 레이가 닿은 대상의 정보를 출력합니다. `CVR.CVRLayers`로 레이어 마스크를 구성하는 방법, `Physics.Raycast`가 충돌 정보를 반환하는 방식, 스크립트가 실행 위치를 확인하고 잘못된 곳에서 실행될 때 스스로 제거하는 방법을 보여 줍니다.

레이는 원격 플레이어와 물 레이어에만 닿으며, 핵심 파라미터 `Toggle`이 `1`인 동안에만 발사됩니다. 값을 설정하려면 퀵 메뉴에서 Emotes & Toggles로 이동해 Toggles의 두 번째 버튼인 `State 1`을 누릅니다(아바타에 따라 버튼 이름이 다를 수 있습니다. [토글 슬롯](/avatars/override-slots-and-layers#toggle-slots) 참고). `Default`를 누르면 `0`으로 돌아가며, 데스크톱에서는 토글 단축키로도 설정할 수 있습니다.

## 설정 [#setup]

1. 아바타 안의 게임 오브젝트에 `CVR Lua ClientBehaviour`를 추가하고 "Run only for Avatar's Wearer"를 활성화한 상태로 둡니다.
2. 아래 코드로 CVR Lua Script를 만든 뒤 Script Asset에 끌어다 놓습니다.
3. 아바타를 업로드합니다.

## 코드 [#code]

```lua

-- Import necessary UnityEngine components
UnityEngine = require "UnityEngine"
local CVR   = require "CVR"

function Start()
    -- Check if this script is running on an Avatar
    if not RunningInAvatar then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on Avatars only!")
        return;
    end

    -- Also check if we're the one wearing the avatar, no point in spamming other people's consoles
    if not IsWornByMe then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on for the Avatar Wearer!")
        return;
    end
    
    print("Starting the Viewpoint Raycaster example!")
end

-- The bit32 is exposed without importing. It's useful to calculate bit operations

-- Calculate the layer mask for water
local onlyWaterMask = bit32.lshift(1, CVR.CVRLayers.Water)

-- Calculate the layer mask for the remote players
local onlyRemotePlayerMask = bit32.lshift(1, CVR.CVRLayers.PlayerNetwork)

-- Combine both masks into a single one
local onlyWaterAndRemotePlayerMask = bit32.bor(onlyWaterMask, onlyRemotePlayerMask)

-- Define the maximum distance for the raycast
local maxDistance = 100.0

function Update()

    -- Lets only fire raycasts when the Core parameter toggle is 1
    -- Set it with the Toggles buttons under Emotes & Toggles in the Quick Menu
    if PlayerAPI.LocalPlayer.Core.Toggle ~= 1 then return end

    -- Only raycast every 200 frames (let's not create a lot of spam)
    if UnityEngine.Time.frameCount % 200 ~= 0 then return end

    -- Get the position of the local player view point, since that's where we're going to shoot the raycast from
    local origin = PlayerAPI.LocalPlayer.GetViewPointPosition()

    -- Get the local player viewpoint Rotation and convert into a forward direction
    -- We can do this by multiplying the Quaternion with the forward vector
    -- This result in a Vector3 with with the direction of where the player is looking at
    local forward = PlayerAPI.LocalPlayer.GetViewPointRotation() * UnityEngine.Vector3.forward

    -- Shoot a raycast from the playe's view point, that can hit the layers water and remotePlayers, and hits colliders with IsTrigger enabled
    local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterAndRemotePlayerMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Other examples:

    -- Shoot a raycast from the playe's view point, that can hit ONLY the water layers, and hits colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Shoot a raycast from the playe's view point, that can hit all layers, and ignores colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, UnityEngine.Physics.AllLayers, UnityEngine.QueryTriggerInteraction.Ignore)

    print("Shooting the Raycast...")

    -- Check if the raycast hit something
    if hit then

        print("Raycast hit an object!")

        -- Access the hit information
        local hitPoint = hitInfo.point
        local hitNormal = hitInfo.normal
        local hitDistance = hitInfo.distance

        print("Hit point: " .. hitPoint.ToString() .. " | Hit normal: " .. hitNormal.ToString() .. " | Hit distance: " .. hitDistance)

    end
end

```

## 동작 원리 [#how-it-works]

`Start`는 `RunningInAvatar`와 `IsWornByMe`를 확인하고, 둘 중 하나라도 거짓이면 중단 사유를 인수로 전달해 `Script.Destroy`를 호출합니다. 착용자만 실행하는 옵션이 켜져 있으면 착용자에게서만 스크립트가 실행됩니다. 위 검사는 스크립트를 프롭에 복사하거나 해당 옵션을 꺼도 잘못 실행되지 않도록 합니다. `Script.Destroy`는 `Player.log`에 메시지를 오류로 기록하고 스크립트를 제거하므로 Lua 콘솔에서도 스크립트가 사라집니다. 사라진 이유는 `Player.log`에서 확인합니다.

레이어 마스크는 레이어마다 한 비트씩 사용하는 숫자입니다. `bit32.lshift(1, layer)`로 한 레이어의 마스크를 만들고 `bit32.bor`로 두 마스크를 결합합니다. `CVR.CVRLayers.PlayerNetwork`는 원격 플레이어가 속한 레이어입니다.

`UnityEngine.Physics.Raycast`는 시작 지점과 방향, 거리, 레이어 마스크, 트리거에 닿을지 여부를 받으며 두 값을 반환합니다. 하나는 `true` 또는 `false`이고, 다른 하나는 `point`, `normal`, `distance`가 포함된 충돌 정보입니다. 로그를 읽기 쉽도록 예제에서는 200프레임마다 실행합니다. 실제 스크립트에서는 결과가 필요할 때 레이캐스트를 실행합니다.

## 출력 예시 [#expected-output]

```text
print: Starting the Viewpoint Raycaster example!
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Raycast hit an object!
print: Hit point: (-1.61, 1.72, 5.73) | Hit normal: (-0.86, 0.00, -0.51) | Hit distance: 1,0413384437561
print: Shooting the Raycast...

```

테스트하려면 아바타를 착용하고 퀵 메뉴의 Emotes & Toggles 화면에 있는 Toggles의 `State 1`을 누른 뒤 다른 플레이어나 물을 바라봅니다. 메인 메뉴의 Lua 콘솔에서 해당 스크립트에 대해 위와 같은 로그 줄이 표시됩니다. 스크립트는 착용자만 실행하도록 설정되어 있으므로 다른 플레이어의 클라이언트에서는 실행되지 않습니다.
