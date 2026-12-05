---
title: "GameObject uitschakelen in je thuisinstantie"
description: "Schakel een GameObject uit als de huidige instantie de thuisinstantie van de speler is."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Dit script schakelt een GameObject uit als je in je thuisinstantie bent. Koppel het object op de component bij Bound Objects onder de naam `TargetGameObject`. Bij het starten schakelt het script het object uit als `InstancesAPI.IsHomeInstance` waar is.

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
