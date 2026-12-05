---
title: "GameObject pois käytöstä koti-instanssissa"
description: "Poista GameObject käytöstä, kun pelaaja on koti-instanssissaan."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Tämä skripti poistaa GameObjectin käytöstä, kun olet koti-instanssissasi. Sido objekti komponentin Bound Objects -kentässä nimellä `TargetGameObject`. Skripti poistaa objektin käytöstä käynnistyessään, jos `InstancesAPI.IsHomeInstance` on tosi.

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
