---
title: "Disable GO at Home"
description: "Disable a GameObject when the current instance is the player's home instance."
tags: [lua, example]
---

This script turns off a GameObject when you are in your home instance. Bind the object as `TargetGameObject` in the component's Bound Objects, and the script disables it on start when `InstancesAPI.IsHomeInstance` is true.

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
