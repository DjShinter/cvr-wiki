---
title: "Teleportacja z wody"
description: "Przenieś lokalnego gracza w wybrane miejsce, gdy całkowicie zanurzy się w wodzie."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Ten skrypt teleportuje lokalnego gracza w ustalone miejsce, gdy gracz znajdzie się całkowicie pod wodą, czyli gdy `ImmersionDepth` osiągnie wartość `1`. Użyj go jako skryptu świata. Skrypty awatarów i rekwizytów mogą przemieszczać gracza tylko wtedy, gdy zarówno świat, jak i ustawienia ruchu gracza pozwalają na lot. Szczegóły znajdziesz na stronie [PlayerAPI](../api/player-api#who-can-call-what).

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
