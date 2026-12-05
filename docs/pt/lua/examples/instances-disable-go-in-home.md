---
title: "Desativar um GameObject no mundo inicial"
description: "Desative um GameObject quando a instância atual for a do mundo inicial do jogador."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Este script desativa um GameObject quando você está na instância do seu mundo inicial. Vincule o objeto com o nome `TargetGameObject` em Bound Objects no componente. Ao iniciar, o script desativa o objeto se `InstancesAPI.IsHomeInstance` for verdadeiro.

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
