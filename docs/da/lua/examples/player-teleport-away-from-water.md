---
title: "Teleportering væk fra vand"
description: "Teleportér den lokale spiller til en bestemt position, når spilleren er helt nedsænket i vand."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Scriptet teleporterer den lokale spiller til en fast position, så snart spilleren er helt under vand, og `ImmersionDepth` når `1`. Brug det som verdensscript. Scripts på avatarer og props kan kun flytte spilleren, hvis verdenen tillader flyvning, og spillerens bevægelsesindstillinger tillader det. Se [PlayerAPI](../api/player-api#who-can-call-what).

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