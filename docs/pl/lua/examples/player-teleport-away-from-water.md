---
title: "Teleportacja z wody"
description: "Teleportowanie lokalnego gracza do ustalonej pozycji po całkowitym zanurzeniu w wodzie."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Gdy lokalny gracz zanurzy się całkowicie w wodzie, czyli gdy `ImmersionDepth` osiągnie wartość `1`, skrypt teleportuje go do ustalonej pozycji. Dodaj go jako skrypt świata, ponieważ skrypty avatarów i propów mogą przemieszczać gracza tylko wtedy, gdy zarówno świat, jak i ustawienia ruchu gracza zezwalają na lot. Zasady dostępu do tych operacji opisuje [PlayerAPI](../api/player-api#who-can-call-what).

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
