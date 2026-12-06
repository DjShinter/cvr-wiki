---
title: "Отключение GameObject в домашнем экземпляре"
description: "Скрипт отключает игровой объект, если текущий экземпляр мира является домашним для игрока."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Скрипт отключает игровой объект в домашнем экземпляре мира. Привяжите объект под именем `TargetGameObject` в списке Bound Objects компонента. При запуске скрипт проверит `InstancesAPI.IsHomeInstance` и отключит объект, если текущий экземпляр мира домашний для локального игрока.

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
