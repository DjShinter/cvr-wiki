---
title: "GameObject in der Heimatinstanz deaktivieren"
description: "Deaktiviere ein GameObject, wenn der Spieler in seiner Heimatinstanz ist."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Dieses Skript schaltet ein GameObject aus, wenn du in deiner Heimatinstanz bist. Binde das Objekt als `TargetGameObject` unter Bound Objects in der Komponente. Beim Start deaktiviert das Skript das Objekt, wenn `InstancesAPI.IsHomeInstance` wahr ist.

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
