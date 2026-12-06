---
title: "스크립트 간 커스텀 이벤트 전달"
description: "CallGlobalFunction을 사용해 다른 Lua 스크립트에 정의된 전역 함수를 호출하는 예제입니다."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

호출을 받을 스크립트의 `CVRLuaClientBehaviour`를 `BoundObjects`에 등록해 두면, 해당 컴포넌트에서 `CallGlobalFunction("Name", ...)`을 호출해 다른 스크립트의 함수를 실행할 수 있습니다. 수신 스크립트에는 호출 시 지정한 이름의 전역 함수만 정의하면 됩니다.

## 송신 스크립트 [#sending-script]

송신 스크립트의 Bound Objects에서 수신 스크립트의 컴포넌트를 `OtherScript`로 등록합니다.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## 수신 스크립트 [#receiving-script]

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## 호출 범위와 제한 [#notes]

다른 스크립트에서 이 방식으로 호출할 수 있는 대상은 전역 함수뿐이므로, 스크립트 내부에서만 쓸 함수는 `local`로 선언합니다. 전역 함수라도 `Update`나 `OnTriggerEnter`처럼 이벤트에 쓰이는 이름으로는 호출할 수 없습니다.

두 스크립트는 같은 클라이언트에서 실행되므로 다른 플레이어에게 전달되는 데이터는 없습니다. 컴포넌트 참조를 통해 사용할 수 있는 다른 멤버는 [Lua 스크립트 컴포넌트](../api/lua-behaviour)에 나와 있습니다.
