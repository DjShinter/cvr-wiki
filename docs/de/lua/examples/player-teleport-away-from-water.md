---
title: "Aus dem Wasser teleportieren"
description: "Teleportiere den lokalen Spieler an eine feste Position, sobald er vollständig unter Wasser ist."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Dieses Skript teleportiert den lokalen Spieler an eine feste Position, sobald er vollständig unter Wasser ist und `ImmersionDepth` den Wert `1` erreicht. Verwende es als Weltskript. Avatar- und Prop-Skripte können den Spieler nur bewegen, wenn die Welt das Fliegen erlaubt und die Bewegungseinstellungen des Spielers es zulassen. Einzelheiten findest du unter [PlayerAPI](../api/player-api#who-can-call-what).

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
