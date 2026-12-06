---
title: "Teleportering ut av vannet"
description: "Et verdensskript som teleporterer den lokale spilleren til en fast posisjon når spilleren er helt under vann."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Når den lokale spilleren er helt under vann, det vil si ved en `ImmersionDepth` på `1`, teleporterer skriptet spilleren til en fast posisjon. Bruk eksemplet som verdensskript, siden avatar- og propskript bare kan flytte spilleren hvis verdenen tillater flyging og spillerens bevegelsesinnstillinger tillater at skript styrer bevegelsen. Vilkårene er beskrevet i [PlayerAPI](../api/player-api#who-can-call-what).

```lua
UnityEngine = require("UnityEngine")

local function isPlayerFullyImmersed(player)
    return player.ImmersionDepth == 1
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player
    
    if localPlayer and isPlayerFullyImmersed(localPlayer) then
        local targetPosition = UnityEngine.NewVector3(0, 10, 0) -- Teleport to position (0, 10, 0)
        localPlayer:TeleportPlayerTo(targetPosition, false, true, false)
        print("Player fully immersed in water. Teleporting to (0, 10, 0).")
    end
end
```
