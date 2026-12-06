---
title: "Inaktivering av ett GameObject i hemvärldsinstansen"
description: "Ett Lua-skript som inaktiverar ett GameObject när spelaren befinner sig i sin hemvärldsinstans."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Skriptet inaktiverar ett GameObject när spelaren befinner sig i sin hemvärldsinstans. Objektet kopplas till `TargetGameObject` under Bound Objects i skriptkomponenten. När skriptet startar kontrollerar det `InstancesAPI.IsHomeInstance` och inaktiverar objektet om värdet är sant.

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
