---
title: "Thumbs Up Launcher"
description: "A world script that launches the local player upward when both hands make a thumbs up gesture."
tags: [lua, example]
---

This world script launches the local player into the air when they make a thumbs up with both hands. It shows how to read the player's gestures from `Player.Core`, how to act once per gesture instead of every frame, and how to move the player with `LaunchCharacter`.

## Setup

1. Add a `CVR Lua ClientBehaviour` to any GameObject in the world.
2. Create a CVR Lua Script with the code below and drag it into Script Asset.

## Code

```lua
UnityEngine = require("UnityEngine")

local LAUNCH_SPEED = 8 -- metres per second, straight up
local wasThumbsUp = false

-- Gesture 2 is a thumbs up.
local function isPlayerDoubleThumbsUp(player)
    return player.Core.GestureLeftIdx == 2 and player.Core.GestureRightIdx == 2
end

function Update()
    local localPlayer = PlayerAPI.LocalPlayer
    if not localPlayer then return end

    local thumbsUp = isPlayerDoubleThumbsUp(localPlayer)
    -- Launch on the frame the gesture starts, not on every frame it is held.
    if thumbsUp and not wasThumbsUp then
        -- Let go of the ground first, the way the game does for its own launches.
        localPlayer.PauseGroundConstraint()
        localPlayer.LaunchCharacter(UnityEngine.NewVector3(0, LAUNCH_SPEED, 0), true)
        print("Dual thumbs up detected! Launching local player upward.")
    end
    wasThumbsUp = thumbsUp
end
```

## How it works

`Player.Core` holds the player's core animator values, and `GestureLeftIdx` and `GestureRightIdx` are the gestures of each hand rounded to whole numbers: `2` is a thumbs up, and [gesture values](../api/player-api#gesture-values) lists the rest. The script remembers last frame's state in `wasThumbsUp`, so holding the gesture launches you once rather than every frame.

`LaunchCharacter(velocity, overrideVerticalVelocity)` adds the velocity to the player's movement. Passing `true` as the second argument replaces the current vertical speed instead of adding to it, so the jump is the same height whether you are standing or falling. A player standing on the ground is held to it, so `PauseGroundConstraint()` releases that hold for 0.1 seconds just before the launch. Each player runs their own copy of a world script and only launches themselves.

## Use it outside a world

As a world script it always works. On an avatar or prop, `LaunchCharacter`, `PauseGroundConstraint` and `AddForce` only take effect when the world allows flight and the player's setting for being moved without input allows the content, and otherwise do nothing. [Who can call what](../api/player-api#who-can-call-what) has the rules.

## Test it

Build the world, join it in VR and make a thumbs up with both hands. You fly up once; lower your hands and repeat to launch again. The Lua console in the main menu shows the message each time.
