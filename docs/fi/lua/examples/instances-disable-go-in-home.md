---
title: "GameObjectin poistaminen käytöstä koti-instanssissa"
description: "Skripti poistaa GameObjectin käytöstä, kun nykyinen instanssi on pelaajan koti-instanssi."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Skripti poistaa GameObjectin käytöstä pelaajan koti-instanssissa. Lisää objekti komponentin Bound Objects -kenttään nimellä `TargetGameObject`, niin skripti poistaa objektin käytöstä käynnistyessään, jos `InstancesAPI.IsHomeInstance` on tosi.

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
