---
title: "Desactivar un GameObject en tu instancia de inicio"
description: "Desactiva un GameObject cuando la instancia actual es la instancia de inicio del jugador."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Este script desactiva un GameObject cuando estás en tu instancia de inicio. Vincula el objeto con el nombre `TargetGameObject` en Bound Objects del componente. Al iniciarse, el script desactiva el objeto si `InstancesAPI.IsHomeInstance` es verdadero.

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
