---
title: "主世界实例中的 GameObject 禁用示例"
description: "在本地玩家的主世界实例中禁用指定的 GameObject。"
tags: [lua, example]
sourceHash: "8bfea190b284"
---

此脚本用于在本地玩家的主世界实例中禁用指定的 GameObject。在组件的 Bound Objects 中将目标对象绑定为 `TargetGameObject`，脚本启动时若 `InstancesAPI.IsHomeInstance` 为真，就会禁用该对象。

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
