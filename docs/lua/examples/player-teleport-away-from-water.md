---
title: "Teleport from Water"
description: "A world script that teleports the local player to a fixed position once they are fully under water."
tags: [lua, example]
---

This world script teleports the local player to a fixed spot as soon as they are completely under water, the way a world might send you back to shore when you dive into the deep end. It shows how to read the local player's state every frame and move them with `TeleportPlayerTo`.

## Setup

1. Your world needs water the player can swim in, made with a CCK [Fluid Volume](/cck/components/fluid-volume); without one the player is never immersed.
2. Add a `CVR Lua ClientBehaviour` to any GameObject in the world, for example an empty object named `Scripts`.
3. Create a CVR Lua Script with the code below and drag it into Script Asset. Change `(0, 10, 0)` to a safe spot in your world.

## Code

```lua
UnityEngine = require("UnityEngine")

local function isPlayerFullyImmersed(player)
    return player.ImmersionDepth >= 1
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player

    if localPlayer and isPlayerFullyImmersed(localPlayer) then
        local targetPosition = UnityEngine.NewVector3(0, 10, 0) -- Teleport to position (0, 10, 0)
        localPlayer.TeleportPlayerTo(targetPosition, false, true, false)
        print("Player fully immersed in water. Teleporting to (0, 10, 0).")
    end
end
```

## How it works

`ImmersionDepth` runs from `0` (not in water) to `1` (fully under water) and is only available for the local player. Every player runs their own copy of a world script, and each copy only ever moves its own player, so everyone is teleported by their own client.

`TeleportPlayerTo(position, interpolate, updateGround, preserveVelocity)` here moves the player instantly (no interpolation), updates their grounding at the new spot, and doesn't keep their velocity, so they don't keep sinking after the teleport.

## Use it outside a world

Keep this as a world script. World scripts may always move the player. An avatar or prop script can call the same function, but the game only applies it when the world allows flight and the player's own setting for being moved without input allows the avatar or prop (by default your own and your friends' content); otherwise the call silently does nothing. [Who can call what](../api/player-api#who-can-call-what) has the rules.

## Test it

Build the world, jump into the water and swim down until you are completely under water. You land at the target position, and the Lua console in the main menu shows the "Teleporting" message once per teleport.
