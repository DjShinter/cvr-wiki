---
title: "Deaktiver et GameObject hjemme"
description: "Deaktiver et GameObject når spilleren er i sin egen hjemmeinstans."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Dette skriptet deaktiverer et GameObject når du er i hjemmeinstansen din. Bind objektet til navnet `TargetGameObject` under Bound Objects på komponenten. Skriptet deaktiverer objektet ved oppstart hvis `InstancesAPI.IsHomeInstance` er sann.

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
