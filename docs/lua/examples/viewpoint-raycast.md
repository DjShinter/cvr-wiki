---
title: "Viewpoint Raycaster"
description: "An avatar script that raycasts from the wearer's viewpoint against the water and remote player layers."
tags: [lua, example]
---

This avatar script casts a ray from where the wearer is looking and prints what it hits. It shows how to build a layer mask from `CVR.CVRLayers`, how `Physics.Raycast` returns its hit information, and how a script can check where it runs and remove itself when it is in the wrong place.

The ray only hits remote players and the water layer, and it only fires while your `Toggle` core parameter is `1`. To set it, open the Quick Menu, go to Emotes & Toggles and press `State 1` under Toggles, the second button (your avatar may have renamed it, see [Toggle slots](/avatars/override-slots-and-layers#toggle-slots)). `Default` sets it back to `0`, and on desktop the toggle keybinds set it too.

## Setup

1. Add a `CVR Lua ClientBehaviour` to any GameObject inside your avatar, and leave "Run only for Avatar's Wearer" on.
2. Create a CVR Lua Script with the code below and drag it into Script Asset.
3. Upload the avatar.

## Code

```lua

-- Import necessary UnityEngine components
UnityEngine = require "UnityEngine"
local CVR   = require "CVR"

function Start()
    -- Check if this script is running on an Avatar
    if not RunningInAvatar then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on Avatars only!")
        return;
    end

    -- Also check if we're the one wearing the avatar, no point in spamming other people's consoles
    if not IsWornByMe then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on for the Avatar Wearer!")
        return;
    end
    
    print("Starting the Viewpoint Raycaster example!")
end

-- The bit32 is exposed without importing. It's useful to calculate bit operations

-- Calculate the layer mask for water
local onlyWaterMask = bit32.lshift(1, CVR.CVRLayers.Water)

-- Calculate the layer mask for the remote players
local onlyRemotePlayerMask = bit32.lshift(1, CVR.CVRLayers.PlayerNetwork)

-- Combine both masks into a single one
local onlyWaterAndRemotePlayerMask = bit32.bor(onlyWaterMask, onlyRemotePlayerMask)

-- Define the maximum distance for the raycast
local maxDistance = 100.0

function Update()

    -- Lets only fire raycasts when the Core parameter toggle is 1
    -- Set it with the Toggles buttons under Emotes & Toggles in the Quick Menu
    if PlayerAPI.LocalPlayer.Core.Toggle ~= 1 then return end

    -- Only raycast every 200 frames (let's not create a lot of spam)
    if UnityEngine.Time.frameCount % 200 ~= 0 then return end

    -- Get the position of the local player view point, since that's where we're going to shoot the raycast from
    local origin = PlayerAPI.LocalPlayer.GetViewPointPosition()

    -- Get the local player viewpoint Rotation and convert into a forward direction
    -- We can do this by multiplying the Quaternion with the forward vector
    -- This result in a Vector3 with with the direction of where the player is looking at
    local forward = PlayerAPI.LocalPlayer.GetViewPointRotation() * UnityEngine.Vector3.forward

    -- Shoot a raycast from the playe's view point, that can hit the layers water and remotePlayers, and hits colliders with IsTrigger enabled
    local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterAndRemotePlayerMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Other examples:

    -- Shoot a raycast from the playe's view point, that can hit ONLY the water layers, and hits colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Shoot a raycast from the playe's view point, that can hit all layers, and ignores colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, UnityEngine.Physics.AllLayers, UnityEngine.QueryTriggerInteraction.Ignore)

    print("Shooting the Raycast...")

    -- Check if the raycast hit something
    if hit then

        print("Raycast hit an object!")

        -- Access the hit information
        local hitPoint = hitInfo.point
        local hitNormal = hitInfo.normal
        local hitDistance = hitInfo.distance

        print("Hit point: " .. hitPoint.ToString() .. " | Hit normal: " .. hitNormal.ToString() .. " | Hit distance: " .. hitDistance)

    end
end

```

## How it works

`Start` checks `RunningInAvatar` and `IsWornByMe` and calls `Script.Destroy` with a reason when either is false. With the run toggle on, only the wearer runs the script anyway; the checks keep it safe if someone copies it onto a prop or turns the toggle off. `Script.Destroy` writes its message to `Player.log` as an error and removes the script, so the script also disappears from the Lua console; look in `Player.log` to see why it left.

Layer masks are numbers with one bit per layer. `bit32.lshift(1, layer)` makes the mask for one layer and `bit32.bor` combines two. `CVR.CVRLayers.PlayerNetwork` is the layer remote players are on.

With a start point and a direction, `UnityEngine.Physics.Raycast` takes the distance, the layer mask and whether to hit triggers, and returns two values: `true` or `false`, and the hit information with `point`, `normal` and `distance`. Running it only every 200 frames keeps the log readable; a real script would raycast when it needs the answer.

## Expected output

```text
print: Starting the Viewpoint Raycaster example!
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Raycast hit an object!
print: Hit point: (-1.61, 1.72, 5.73) | Hit normal: (-0.86, 0.00, -0.51) | Hit distance: 1,0413384437561
print: Shooting the Raycast...

```

To test it, wear the avatar, press `State 1` under Toggles on the Quick Menu's Emotes & Toggles page, and look at another player or at water. The Lua console in the main menu shows the lines above for your script. On anyone else's client the script never starts, because it only runs for the wearer.
