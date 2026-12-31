---
title: "회전하는 큐브"
description: "큐브를 임의로 정한 축을 중심으로 회전시키고 10초마다 근처의 임의 지점으로 옮기는 프롭 스크립트입니다."
tags: [lua, example]
sourceHash: "c2ffbb3623db"
---

이 프롭은 임의의 축을 중심으로 회전하다가 10초마다 시작 위치 근처의 임의 지점으로 순간 이동하고 회전축을 새로 정합니다. 스크립팅 팀에서 처음으로 테스트한 사례이며 대부분의 스크립트에 쓰이는 기본 구성을 보여 줍니다. `Start`에서 초기 설정을 하고 `Update`에서 매 프레임 자신이 속한 오브젝트의 트랜스폼을 조금씩 변경합니다.

## 초기 설정 [#setup]

1. 큐브를 만들고 `CVR Spawnable`을 추가해 큐브를 프롭의 루트로 지정합니다.
2. 같은 큐브에 `CVR Lua ClientBehaviour`를 추가합니다. "Run only for Prop's Spawner"는 켜 둡니다.
3. 아래 코드로 `funnycube.lua`라는 CVR Lua Script를 만들고 Script Asset 필드에 드래그합니다.
4. 큐브를 프롭으로 업로드합니다.

## 코드 [#code]

```lua
-- First use case from the scripting team's notes: a cube that spins on a random
-- axis and jumps to a random spot near its start every 10 seconds.
UnityEngine = require("UnityEngine")

local Time = UnityEngine.Time
local UnityRandom = UnityEngine.Random

local SPIN_DEGREES_PER_SECOND = 90
local AXES = {
    UnityEngine.Vector3(1, 0, 0), UnityEngine.Vector3(0, 1, 0), UnityEngine.Vector3(0, 0, 1),
    UnityEngine.Vector3(-1, 0, 0), UnityEngine.Vector3(0, -1, 0), UnityEngine.Vector3(0, 0, -1),
}

local originalPosition = nil
local rotationAxis = nil
local nextChange = 0.0

function Start()
    math.randomseed(math.floor(Time.realtimeSinceStartup))
    -- Reading a position gives a copy, so this keeps the starting point.
    originalPosition = transform.position
    print("Funny Cube started")
end

function Update()
    if Time.realtimeSinceStartup > nextChange then
        rotationAxis = AXES[math.random(1, #AXES)]
        transform.position = originalPosition + UnityRandom.insideUnitSphere
        nextChange = Time.realtimeSinceStartup + 10.0
    end
    -- Scale by deltaTime so the cube spins at the same speed at any frame rate.
    transform.Rotate(rotationAxis * (SPIN_DEGREES_PER_SECOND * Time.deltaTime))
end
```

## 동작 방식 [#how-it-works]

컴포넌트가 프롭의 루트에 있으므로 `transform`은 프롭 전체에 해당합니다. 프롭은 스크립트가 속한 콘텐츠이므로 스크립트로 움직일 수 있습니다. 컴포넌트를 자식 오브젝트에 추가하면 해당 자식만 움직입니다.

`transform.position`은 값 타입이므로 읽을 때 복사본을 받습니다. 따라서 큐브가 움직여도 `originalPosition`은 시작 위치를 유지합니다. 벡터는 `+`와 `*` 연산을 지원합니다. 새 위치는 시작 위치에 반지름 1 m인 구 안의 임의 오프셋을 더한 값이고, 프레임마다 적용되는 회전량은 회전축에 해당 프레임의 회전 각도를 곱한 값입니다.

게임에서 찾아 호출해야 하는 이벤트 함수와 `UnityEngine`을 제외하면 모두 `local`로 선언합니다. 이렇게 하면 다른 스크립트에서 큐브의 상태를 읽거나 변경할 수 없습니다.

이전 버전의 예제에서는 프롭을 동기화하려고 매 프레임 프롭의 `CVRSpawnable`에서 `ForceUpdate()`를 호출했습니다. 현재 게임 빌드에서는 아무 동작도 하지 않으며 기존 스크립트를 계속 로드할 수 있도록 남겨 둔 메서드이므로 이 예제에서는 생략했습니다.

## 테스트 [#test-it]

프롭을 소환합니다. 프롭이 회전하기 시작하고 10초마다 순간 이동하며 메인 메뉴의 Lua 콘솔에는 `funnycube`의 로그로 `print: Funny Cube started`가 표시됩니다.

"Run only for Prop's Spawner"가 켜져 있으므로 프롭을 소환한 플레이어의 클라이언트에서만 스크립트를 실행하지만 큐브의 움직임은 모든 플레이어에게 보입니다. 소환한 플레이어의 클라이언트가 프롭의 루트를 움직이면 프롭의 위치 동기화를 통해 회전과 순간 이동이 다른 플레이어에게도 전달됩니다. 친구에게 프롭을 지켜봐 달라고 해서 확인할 수 있습니다. 이와 같은 스크립트에서는 토글을 켜 둡니다. 토글을 끄면 각 플레이어의 스크립트가 같은 동기화 대상 프롭을 서로 다른 임의의 값으로 움직여 다른 클라이언트가 적용한 값을 계속 덮어씁니다.
