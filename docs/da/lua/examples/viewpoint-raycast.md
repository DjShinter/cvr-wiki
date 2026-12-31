---
title: "Raycast fra spillerens synsposition"
description: "Et avatarscript, der udfører et raycast fra synspositionen hos den spiller, der bruger avataren mod lagene for vand og andre spillere end den lokale."
tags: [lua, example]
sourceHash: "74b99f8c2404"
---

Dette avatarscript sender en stråle ud i blikretningen hos den spiller, der bruger avataren, og skriver, hvad strålen rammer. Eksemplet viser, hvordan en lagmaske opbygges med `CVR.CVRLayers`, hvordan `Physics.Raycast` returnerer oplysninger om en træffer, og hvordan et script kan kontrollere, hvor det kører, og fjerne sig selv, hvis det kører det forkerte sted.

Strålen kan kun ramme andre spillere end den lokale samt vandlaget, og scriptet udfører kun raycastet, mens kerneparameteren `Toggle` er `1`. Åbn Quick Menu, gå til Emotes & Toggles, og tryk på den anden knap under Toggles, `State 1`, for at ændre værdien (avataren kan have et andet navn på knappen, se [Pladser til erstatningsklip for skiftetilstande](/avatars/override-slots-and-layers#toggle-slots)). `Default` sætter værdien tilbage til `0`. I skrivebordstilstand kan værdien også ændres med tastaturgenvejene til Toggles.

## Opsætning [#setup]

1. Tilføj en `CVR Lua ClientBehaviour` til et valgfrit GameObject på avataren, og lad "Run only for Avatar's Wearer" være slået til.
2. Opret et CVR Lua Script med koden nedenfor, og træk det ind i Script Asset.
3. Upload avataren.

## Kode [#code]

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

## Funktion [#how-it-works]

`Start` kontrollerer `RunningInAvatar` og `IsWornByMe` og kalder `Script.Destroy` med en begrundelse, hvis en af værdierne er falsk. Når indstillingen for kun at køre scriptet hos ejeren er slået til, kører kun spilleren, der bruger avataren, scriptet. Kontrollerne sikrer, at scriptet heller ikke fortsætter, hvis nogen kopierer det til en prop eller slår indstillingen fra. `Script.Destroy` skriver sin meddelelse som en fejl i `Player.log` og fjerner scriptet, så det også forsvinder fra Lua-konsollen. Årsagen fremgår af `Player.log`.

Lagmasker er tal med én bit pr. lag. `bit32.lshift(1, layer)` danner masken for ét lag, og `bit32.bor` kombinerer to masker. `CVR.CVRLayers.PlayerNetwork` er laget for andre spillere end den lokale.

Ud over startpositionen og retningen modtager `UnityEngine.Physics.Raycast` afstanden, lagmasken og en angivelse af, om strålen skal ramme triggere. Metoden returnerer to værdier, `true` eller `false` samt oplysningerne om træfferen med `point`, `normal` og `distance`. Eksemplet udfører kun raycastet for hvert 200. billede, så loggen er overskuelig. I et script til almindelig brug udføres raycastet, når resultatet skal bruges.

## Forventet logudskrift [#expected-output]

```text
print: Starting the Viewpoint Raycaster example!
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Raycast hit an object!
print: Hit point: (-1.61, 1.72, 5.73) | Hit normal: (-0.86, 0.00, -0.51) | Hit distance: 1,0413384437561
print: Shooting the Raycast...

```

Test scriptet ved at tage avataren på, trykke på `State 1` under Toggles på siden Emotes & Toggles i Quick Menu og se på en anden spiller eller på vand. Lua-konsollen i hovedmenuen viser ovenstående linjer for scriptet. Scriptet starter aldrig på andre spilleres klienter, fordi det kun kører hos den spiller, der bruger avataren.
