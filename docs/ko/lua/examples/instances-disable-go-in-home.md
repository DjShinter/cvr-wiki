---
title: "홈 인스턴스의 게임 오브젝트 비활성화"
description: "플레이어가 홈 인스턴스에 있을 때 지정한 게임 오브젝트를 비활성화하는 Lua 예제입니다."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

이 스크립트를 사용하면 홈 인스턴스에서 지정한 게임 오브젝트를 비활성화할 수 있습니다. 컴포넌트의 Bound Objects에서 대상 오브젝트를 `TargetGameObject`로 바인딩하면, 스크립트가 시작될 때 `InstancesAPI.IsHomeInstance` 값이 참인 경우에만 해당 오브젝트를 비활성화합니다.

```lua

-- Start is called before the first frame update
function Start()
    -- Get the bound GameObject
    local targetGameObject = BoundObjects.TargetGameObject
    if not targetGameObject then
        print("Error! Target GameObject not bound.")
        return
    end

    -- Check if the current instance is the home instance
    local isHomeInstance = InstancesAPI.IsHomeInstance

    if isHomeInstance then
        targetGameObject:SetActive(false)
        print("The current instance is the home instance. Disabling the target GameObject.")
    else
        print("The current instance is not the home instance. The target GameObject remains active.")
    end
end

```
