---
title: "Teleporttaus vedestä"
description: "Teleporttaa paikallinen pelaaja määrättyyn paikkaan, kun hän on kokonaan veden alla."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Tämä skripti teleporttaa paikallisen pelaajan ennalta määrättyyn paikkaan, kun hän on kokonaan veden alla eli kun `ImmersionDepth` saavuttaa arvon `1`. Käytä sitä maailmaskriptinä. Avatarin tai esineen skripti voi siirtää pelaajaa vain, jos maailma sallii lentämisen ja pelaajan liikkumisasetukset sallivat siirron. Katso [PlayerAPI](../api/player-api#who-can-call-what).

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