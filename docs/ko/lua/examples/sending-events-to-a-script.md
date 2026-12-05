---
title: "스크립트에 커스텀 이벤트 보내기"
description: "CallGlobalFunction으로 다른 Lua 스크립트의 전역 함수를 호출합니다."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

한 스크립트에서 다른 스크립트의 함수를 호출하려면 상대 스크립트의 `CVRLuaClientBehaviour`를 `BoundObjects`에 연결하고, 연결한 컴포넌트에 `CallGlobalFunction("Name", ...)`을 호출하세요. 호출을 받는 스크립트에는 지정한 이름의 전역 함수만 있으면 됩니다.

## 보내는 스크립트

보내는 쪽의 Bound Objects에 받는 쪽의 컴포넌트를 `OtherScript`로 등록하세요.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## 받는 스크립트

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## 사용 시 참고 사항

이 방법으로는 전역 함수만 호출할 수 있습니다. 다른 스크립트에서 호출할 수 없게 하려면 함수를 `local`로 선언하세요. `Update`나 `OnTriggerEnter` 같은 이벤트 함수는 이 방법으로 호출할 수 없습니다.

두 스크립트는 같은 클라이언트에서 실행되며 다른 플레이어에게는 아무것도 전송하지 않습니다. Lua Behaviour 레퍼런스에서 사용할 수 있는 다른 멤버는 [Lua Behaviour](../api/lua-behaviour)에서 확인하세요.
