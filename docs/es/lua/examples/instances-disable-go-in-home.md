---
title: "Desactivación de un GameObject en la instancia de inicio"
description: "Script que desactiva un GameObject si la instancia actual es la de inicio del jugador."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Este script desactiva un GameObject cuando el jugador se encuentra en su instancia de inicio. Para configurarlo, se vincula el objeto con el nombre `TargetGameObject` en el campo Bound Objects del componente. Al iniciarse, el script desactiva ese objeto si `InstancesAPI.IsHomeInstance` indica que la instancia actual es la de inicio.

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
