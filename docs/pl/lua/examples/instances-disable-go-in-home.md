---
title: "Wyłączanie obiektu GameObject w instancji domowej"
description: "Wyłączanie obiektu GameObject, gdy gracz przebywa w swojej instancji domowej."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Skrypt wyłącza obiekt GameObject, gdy bieżąca instancja jest instancją domową gracza. Na liście Bound Objects komponentu przypisz obiekt pod nazwą `TargetGameObject`. Przy uruchomieniu skrypt wyłączy przypisany obiekt, jeśli `InstancesAPI.IsHomeInstance` ma wartość prawdziwą.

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
