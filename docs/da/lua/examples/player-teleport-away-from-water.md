---
title: "Teleportering fra vand"
description: "Et script, der teleporterer den lokale spiller til en fast position, så snart spilleren er helt under vand."
tags: [lua, example]
sourceHash: "214eefdd5db9"
---

Scriptet teleporterer den lokale spiller til en fast position, så snart `ImmersionDepth` når `1` og dermed angiver, at spilleren er helt under vand. Brug eksemplet som verdensscript, da avatarscripts og propscripts kun kan flytte spilleren, hvis både verdenen og spillerens bevægelsesindstillinger tillader flyvning. Betingelserne er beskrevet under [PlayerAPI](../api/player-api#who-can-call-what).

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
