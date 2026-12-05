---
title: "Inaktivera ett GameObject i hemvärlden"
description: "Inaktivera ett GameObject när den aktuella instansen är spelarens hemvärldsinstans."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Det här skriptet inaktiverar ett GameObject när du är i din hemvärldsinstans. Bind objektet som `TargetGameObject` under Bound Objects på komponenten. När skriptet startar inaktiverar det objektet om `InstancesAPI.IsHomeInstance` är sant.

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
