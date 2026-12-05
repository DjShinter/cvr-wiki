---
title: "Désactiver un GameObject dans l’instance d’accueil"
description: "Désactive un GameObject lorsque le joueur se trouve dans son instance d’accueil."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Ce script désactive un GameObject lorsque vous êtes dans votre instance d’accueil. Associez l’objet à la clé `TargetGameObject` dans la liste Bound Objects du composant. Au démarrage, le script désactive l’objet si `InstancesAPI.IsHomeInstance` est vrai.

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
