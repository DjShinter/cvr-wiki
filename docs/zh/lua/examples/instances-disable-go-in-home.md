---
title: "在主世界实例中禁用 GameObject"
description: "当玩家所在的实例是自己的主世界实例时，禁用一个 GameObject。"
tags: [lua, example]
sourceHash: "8bfea190b284"
---

这个脚本会在你进入自己的主世界实例时禁用一个 GameObject。在组件的 Bound Objects 中将对象绑定为 `TargetGameObject`。脚本启动时，如果 `InstancesAPI.IsHomeInstance` 为真，就会禁用这个对象。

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
