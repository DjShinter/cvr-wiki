---
title: "Désactivation d’un GameObject dans l’instance d’accueil"
description: "Un script qui désactive un GameObject lorsque l’instance actuelle est celle d’accueil du joueur."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Ce script désactive un GameObject dans l’instance d’accueil du joueur. Dans la liste Bound Objects du composant, associez le GameObject à la clé `TargetGameObject` pour que le script puisse le désactiver au démarrage si `InstancesAPI.IsHomeInstance` vaut vrai.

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
