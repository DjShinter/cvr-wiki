---
title: "Desativação de um GameObject no mundo inicial"
description: "Script que desativa um GameObject na instância do mundo inicial do jogador."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Este script desativa um GameObject quando o jogador está na instância do mundo inicial. Em Bound Objects do componente, vincule o objeto como `TargetGameObject` para que o script o desative ao iniciar, caso `InstancesAPI.IsHomeInstance` seja verdadeiro.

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
