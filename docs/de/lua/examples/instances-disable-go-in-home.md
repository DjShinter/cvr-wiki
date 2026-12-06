---
title: "Deaktivierung eines GameObjects in der Heimatinstanz"
description: "Ein Lua-Skript, das ein GameObject deaktiviert, wenn die aktuelle Instanz die Heimatinstanz des Spielers ist."
tags: [lua, example]
sourceHash: "8bfea190b284"
---

Das Skript deaktiviert ein GameObject, wenn sich der Spieler in seiner Heimatinstanz befindet. Dazu wird das Objekt in der Komponente unter Bound Objects als `TargetGameObject` gebunden. Ist `InstancesAPI.IsHomeInstance` beim Start wahr, deaktiviert das Skript das gebundene Objekt.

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
