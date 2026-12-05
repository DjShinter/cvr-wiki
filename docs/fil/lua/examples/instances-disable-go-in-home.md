---
title: "I-disable ang GameObject sa Home Instance"
description: "I-disable ang GameObject kapag nasa home instance ang manlalaro."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Dini-disable ng script na ito ang isang GameObject kapag nasa home instance ka. I-bind ang object bilang `TargetGameObject` sa Bound Objects ng component. Idi-disable ito ng script sa pagsisimula kapag true ang `InstancesAPI.IsHomeInstance`.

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
