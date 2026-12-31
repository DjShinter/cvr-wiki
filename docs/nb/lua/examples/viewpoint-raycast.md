---
title: "Raycast fra spillerens synspunkt"
description: "Et avatarskript som gjør en raycast fra synspunktet til spilleren som bruker avataren, mot lagene for vann og spillere på andre klienter."
tags: [lua, example]
sourceHash: "74b99f8c2404"
---

Dette avatarskriptet kaster en stråle fra synspunktet til spilleren som bruker avataren, i blikkretningen, og skriver ut hva strålen treffer. Eksemplet viser hvordan du lager en lagmaske fra `CVR.CVRLayers`, hvordan `Physics.Raycast` returnerer treffinformasjon, og hvordan skriptet kan sjekke hvor det kjører og fjerne seg selv hvis det kjører på feil sted.

Strålen kan bare treffe spillere på andre klienter og vannlaget, og skriptet kaster den bare mens kjerneparameteren `Toggle` har verdien `1`. Åpne Quick Menu, gå til Emotes & Toggles og trykk på `State 1` (den andre knappen under Toggles) for å angi verdien. På avataren din kan knappen ha fått et annet navn, se [Plasser for vekslevalg](/avatars/override-slots-and-layers#toggle-slots). `Default` setter verdien tilbake til `0`, og i skrivebordsmodus kan du også endre verdien med hurtigtastene for vekslevalgene.

## Oppsett [#setup]

1. Legg til en `CVR Lua ClientBehaviour` på et valgfritt GameObject i avataren, og la "Run only for Avatar's Wearer" være aktivert.
2. Opprett et CVR Lua Script med koden nedenfor, og dra det til Script Asset.
3. Last opp avataren.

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

## Virkemåte [#how-it-works]

`Start` sjekker `RunningInAvatar` og `IsWornByMe`. Hvis en av dem er usann, kaller funksjonen `Script.Destroy` med en begrunnelse. Når innstillingen for å kjøre skriptet bare for eieren er aktivert, kjører skriptet uansett bare hos spilleren som bruker avataren. Sjekkene sikrer riktig virkemåte hvis noen kopierer skriptet til en prop eller deaktiverer innstillingen. `Script.Destroy` skriver meldingen som en feil i `Player.log` og fjerner skriptet, slik at det også forsvinner fra Lua-konsollen. Se i `Player.log` for å finne årsaken.

Lagmasker er tall med én bit per lag. `bit32.lshift(1, layer)` lager masken for ett lag, og `bit32.bor` kombinerer to masker. `CVR.CVRLayers.PlayerNetwork` er laget for spillere på andre klienter.

I tillegg til et startpunkt og en retning tar `UnityEngine.Physics.Raycast` imot avstanden, lagmasken og et valg om strålen skal treffe triggercollidere. Funksjonen returnerer to verdier, `true` eller `false`, og treffinformasjonen med `point`, `normal` og `distance`. Ved å utføre en raycast bare for hvert 200. bilde holder eksemplet loggen oversiktlig. I praksis ville et skript gjort en raycast når det trenger svaret.

## Forventet utskrift [#expected-output]

```text
print: Starting the Viewpoint Raycaster example!
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Raycast hit an object!
print: Hit point: (-1.61, 1.72, 5.73) | Hit normal: (-0.86, 0.00, -0.51) | Hit distance: 1,0413384437561
print: Shooting the Raycast...

```

Test ved å bruke avataren, trykke på `State 1` under Toggles på siden Emotes & Toggles i Quick Menu og se mot en annen spiller eller mot vannet. Lua-konsollen i hovedmenyen viser linjene ovenfor for skriptet ditt. På andre spilleres klienter starter skriptet aldri, siden det bare kjører for spilleren som bruker avataren.
