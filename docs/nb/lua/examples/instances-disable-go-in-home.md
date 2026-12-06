---
title: "Deaktivering av GameObject i hjemmeinstansen"
description: "Et skript som deaktiverer et GameObject når gjeldende instans er spillerens hjemmeinstans."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Skriptet deaktiverer et GameObject når spilleren er i hjemmeinstansen sin. Bind objektet som `TargetGameObject` under Bound Objects på komponenten, så deaktiverer skriptet objektet ved oppstart hvis `InstancesAPI.IsHomeInstance` er sann.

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
