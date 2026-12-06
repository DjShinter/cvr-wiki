---
title: "Deaktivering af et GameObject i hjemmeinstansen"
description: "Et script, der deaktiverer et GameObject, når den aktuelle instans er spillerens hjemmeinstans."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Scriptet deaktiverer et GameObject, når spilleren er i sin hjemmeinstans. Bind objektet som `TargetGameObject` i komponentens Bound Objects, så scriptet kan deaktivere det, hvis `InstancesAPI.IsHomeInstance` er sand ved start.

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
