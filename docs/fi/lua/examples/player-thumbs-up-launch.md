---
title: "Sinkaisu kahdella peukulla"
description: "Sinkauta paikallinen pelaaja ylöspäin, kun hän näyttää peukkua molemmilla käsillä."
tags: [lua, example]
sourceHash: "51a183292d1f"
---

Tämä skripti sinkauttaa paikallisen pelaajan ylöspäin, kun hän näyttää peukkua molemmilla käsillä (käsiele `2`). Maailmaskriptinä se toimii aina. Avatarin tai esineen skriptissä `AddForce` vaikuttaa vain, jos maailma sallii lentämisen ja pelaajan liikkumisasetukset sallivat sen. Katso [PlayerAPI](../api/player-api#who-can-call-what).

```lua

UnityEngine = require("UnityEngine")

-- Function to check if both hands of a player are doing a thumbs up gesture
local function isPlayerDoubleThumbsUp(player)
    return player.Core.GestureLeftIdx == 2 and player.Core.GestureRightIdx == 2
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player
    
    if localPlayer and isPlayerDoubleThumbsUp(localPlayer) then
        local upwardForce = UnityEngine.NewVector3(0, 1000, 0) -- Create an upward force vector
        localPlayer:AddForce(upwardForce, UnityEngine.ForceMode.Impulse)
        print("Dual thumbs up detected! Launching local player upward.")
    end
end

```