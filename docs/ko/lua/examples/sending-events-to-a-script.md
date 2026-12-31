---
title: "스크립트 간 커스텀 이벤트 전달"
description: "CallGlobalFunction으로 다른 Lua 스크립트의 전역 함수를 호출하고 반환값을 사용합니다."
tags: [lua, example]
sourceHash: "0b14f24bdf3d"
---

한 스크립트의 Bound Objects에 다른 스크립트의 `CVR Lua ClientBehaviour`를 등록하면 해당 컴포넌트에서 `CallGlobalFunction("Name", ...)`을 호출해 다른 스크립트의 함수를 실행할 수 있습니다. 여러 버튼에서 하나의 컨트롤러에 정보를 보내는 등 규모가 큰 콘텐츠를 작은 스크립트로 나눌 때 사용합니다. 수신 스크립트에는 아래의 `RECEIVE_Touch`처럼 지정한 이름의 전역 함수를 스크립트 최상위에 정의하기만 하면 됩니다. 게임은 스크립트가 처음 실행된 직후 전역 함수 목록을 한 번 기록합니다. 따라서 나중에(예를 들어 `Start` 안에서) 생성한 함수는 호출되지 않으며 송신 스크립트는 `nil`을 받습니다.

이 예제에서는 트리거 영역에 들어오는 콜라이더마다 카운터 스크립트에 알리고, 카운터는 지금까지 들어온 콜라이더 수를 반환합니다. 두 스크립트는 같은 콘텐츠(아바타, 프롭 또는 월드)에 있어야 하며 월드에서 가장 쉽게 테스트할 수 있습니다.

## 설정 [#setup]

1. `Counter`라는 게임 오브젝트를 만들고 `CVR Lua ClientBehaviour`를 추가한 뒤 아래의 수신 스크립트를 지정합니다.
2. `Zone`이라는 게임 오브젝트를 만들고 Is Trigger가 활성화된 `BoxCollider`와 `CVR Lua ClientBehaviour`를 추가한 뒤 아래의 송신 스크립트를 지정합니다.
3. `Zone`의 컴포넌트에서 Bound Objects에 `OtherScript`라는 항목을 추가하고 `Counter`를 끌어다 놓은 뒤 C 버튼으로 해당 오브젝트의 `CVRLuaClientBehaviour` 컴포넌트를 선택합니다.

## 수신 스크립트 [#receiving-script]

```lua
local touches = 0

-- Global, so other scripts can call it. Everything else stays local.
function RECEIVE_Touch(whoName)
    touches = touches + 1
    print("Touched by " .. whoName .. ", " .. touches .. " times in total")
    return touches
end
```

## 송신 스크립트 [#sending-script]

```lua
-- Load the Unity types that the trigger event passes in.
UnityEngine = require("UnityEngine")

-- Called by Unity when a collider enters this trigger
function OnTriggerEnter(other)
    local counter = BoundObjects.OtherScript
    if not IsValid(counter) then return end

    local total = counter.CallGlobalFunction("RECEIVE_Touch", other.gameObject.name)
    print("The counter has seen " .. tostring(total) .. " touches")
end
```

## 동작 원리 [#how-it-works]

`CallGlobalFunction`은 수신 측의 함수를 즉시 실행하고 결과를 반환하므로 `total`에는 수신 측의 카운트가 들어갑니다. 이 방식으로 호출할 수 있는 것은 전역 함수뿐입니다. `touches`는 `local`로 선언되어 송신 측에서 읽거나 바꿀 수 없으며, 이렇게 스크립트 내부 상태를 보호할 수 있습니다.

호출을 실행할 수 없는 경우 별도의 오류 없이 실패합니다. 수신 측에 해당 함수가 없거나 스크립트가 중단된 경우 `nil`이 반환됩니다. 수신 측 함수에서 오류가 발생하면 수신 측 스크립트는 중단되지만 송신 측은 `nil`을 받고 계속 실행됩니다. 수신 측의 실행 시간도 송신 측의 1초 실행 시간 제한에 포함되므로, 수신 측이 1초를 초과하면 먼저 중단되고 송신 측도 다음 줄을 실행하는 즉시 중단됩니다. `Update`나 `OnTriggerEnter` 같은 이벤트 함수 이름은 이 방식으로 호출할 수 없습니다. 수신 측에서 해당 함수를 정의했다면 호출 시 수신 스크립트가 중단되고 예를 들어 `Update is a Game Event function, and can't be manually called!`라는 로그가 남습니다. 해당 함수가 정의되어 있지 않으면 `nil`만 반환됩니다.

두 스크립트는 같은 클라이언트에서 실행되며 다른 플레이어에게 데이터가 전송되지 않습니다. 컴포넌트 참조에서 사용할 수 있는 다른 멤버는 [Lua 스크립트 컴포넌트](../api/lua-behaviour)에 나와 있습니다.

## 테스트 [#test-it]

영역 안으로 걸어 들어갑니다. 메인 메뉴의 Lua 콘솔에서 수신 스크립트 이름 아래에는 카운터의 메시지가, 송신 스크립트 이름 아래에는 반환된 누적 횟수가 표시됩니다. 콜라이더가 들어올 때마다 두 값이 함께 증가합니다.
