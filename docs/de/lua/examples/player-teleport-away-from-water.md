---
title: "Teleport aus dem Wasser"
description: "Ein Weltskript teleportiert den lokalen Spieler an eine festgelegte Position, sobald er vollständig untergetaucht ist."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Dieses Beispiel ist für den Einsatz als Weltskript vorgesehen. Es teleportiert den lokalen Spieler an eine festgelegte Position, sobald er vollständig unter Wasser ist, also wenn `ImmersionDepth` den Wert `1` erreicht. Avatar- und Prop-Skripte können den Spieler nur bewegen, wenn sowohl die Welt als auch die Bewegungseinstellungen des Spielers das Fliegen zulassen. Die Voraussetzungen sind unter [PlayerAPI](../api/player-api#who-can-call-what) beschrieben.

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
