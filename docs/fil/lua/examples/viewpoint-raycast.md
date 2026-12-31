---
title: "Raycast mula sa viewpoint"
description: "Avatar script na nagka-cast ng ray mula sa viewpoint ng gumagamit ng avatar patungo sa mga layer ng tubig at ng mga remote na manlalaro."
tags: [lua, example]
sourceHash: "74b99f8c2404"
---

Nagka-cast ng ray ang avatar script na ito mula sa viewpoint ng gumagamit ng avatar, sa direksiyon ng tingin nito at pini-print kung ano ang tinamaan nito. Ipinapakita rito kung paano bumuo ng layer mask mula sa `CVR.CVRLayers`, kung paano ibinabalik ng `Physics.Raycast` ang impormasyon tungkol sa tinamaan, at kung paano masusuri ng script kung saan ito tumatakbo at maaalis ang sarili kapag nasa maling lugar.

Mga remote na manlalaro at layer ng tubig lamang ang maaaring tamaan ng ray, at nagka-cast lamang ito habang `1` ang value ng core parameter na `Toggle`. Para itakda ito, buksan ang Quick Menu, pumunta sa Emotes & Toggles at pindutin ang `State 1` sa ilalim ng Toggles, ang pangalawang button (maaaring iba ang pangalan nito sa avatar, tingnan ang [Mga slot ng toggle](/avatars/override-slots-and-layers#toggle-slots)). Ibinabalik ng `Default` sa `0` ang value, at sa desktop, maaari rin itong itakda gamit ang mga keybind para sa toggle.

## Pag-set up [#setup]

1. Magdagdag ng `CVR Lua ClientBehaviour` sa anumang GameObject sa loob ng avatar, at hayaang naka-on ang "Run only for Avatar's Wearer".
2. Gumawa ng CVR Lua Script gamit ang code sa ibaba at i-drag ito sa Script Asset.
3. I-upload ang avatar.

## Code [#code]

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

## Pag-andar ng script [#how-it-works]

Sinusuri ng `Start` ang `RunningInAvatar` at `IsWornByMe` at tinatawag ang `Script.Destroy` kasama ang dahilan kung false ang alinman sa dalawa. Kapag naka-on ang toggle para sa pagpapatakbo ng script, ang gumagamit lamang ng avatar ang nagpapatakbo nito. Tinitiyak ng mga pagsusuring ito na ligtas ang script kung may kumopya nito sa prop o nag-off ng toggle. Isinusulat ng `Script.Destroy` ang mensahe nito sa `Player.log` bilang error at inaalis ang script, kaya nawawala rin ito sa Lua console. Suriin ang `Player.log` upang malaman kung bakit ito inalis.

Mga numero ang layer mask na may tig-isang bit para sa bawat layer. Bumubuo ang `bit32.lshift(1, layer)` ng mask para sa isang layer at pinagsasama ng `bit32.bor` ang dalawa. Nasa layer na `CVR.CVRLayers.PlayerNetwork` ang mga remote na manlalaro.

Bukod sa panimulang point at direksiyon, tinatanggap ng `UnityEngine.Physics.Raycast` ang distansiya, ang layer mask at kung dapat bang tamaan ang mga trigger. Dalawang value ang ibinabalik nito, `true` o `false`, at ang impormasyon tungkol sa tinamaan na may `point`, `normal` at `distance`. Para madaling basahin ang log, kada 200 frame lamang ito pinapatakbo. Sa script na aktuwal na gagamitin, gawin lamang ang raycast kapag kailangan ang resulta.

## Inaasahang output [#expected-output]

```text
print: Starting the Viewpoint Raycaster example!
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Raycast hit an object!
print: Hit point: (-1.61, 1.72, 5.73) | Hit normal: (-0.86, 0.00, -0.51) | Hit distance: 1,0413384437561
print: Shooting the Raycast...

```

Para subukan ito, gamitin ang avatar, pindutin ang `State 1` sa ilalim ng Toggles sa pahinang Emotes & Toggles ng Quick Menu, at tumingin sa ibang manlalaro o sa tubig. Lalabas sa Lua console sa Main Menu ang mga linya sa itaas para sa script. Hindi kailanman nagsisimula ang script sa client ng ibang manlalaro dahil para lamang ito sa gumagamit ng avatar.
