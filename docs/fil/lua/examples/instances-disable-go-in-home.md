---
title: "Pag-disable ng GameObject sa Home Instance"
description: "Halimbawang script na nagdi-disable ng isang GameObject kapag home instance ng manlalaro ang kasalukuyang instance."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Dini-disable ng script na ito ang isang GameObject kapag nasa home instance ang lokal na manlalaro. Sa Bound Objects ng component, i-bind ang GameObject bilang `TargetGameObject` upang ma-disable ito sa pagsisimula ng script kung true ang `InstancesAPI.IsHomeInstance`.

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
