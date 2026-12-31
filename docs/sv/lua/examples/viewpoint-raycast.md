---
title: "Stråltest från vypunkten"
description: "Ett avatarskript som testar en stråle från bärarens vypunkt mot lagren för vatten och andra spelare."
tags: [lua, example]
sourceHash: "74b99f8c2404"
---

Avatarskriptet skickar en stråle i bärarens blickriktning och skriver ut vad den träffar. Exemplet visar hur en lagermask skapas utifrån `CVR.CVRLayers`, hur `Physics.Raycast` returnerar träffinformation och hur ett skript kan kontrollera var det körs och ta bort sig självt om det körs i fel kontext.

Strålen kan bara träffa andra spelare och vattenlagret, och skickas bara när kärnparametern `Toggle` har värdet `1`. Öppna Quick Menu, gå till Emotes & Toggles och tryck på den andra knappen, `State 1`, under Toggles. Knappen kan ha fått ett annat namn på avataren, se [platser för växlingslägen](/avatars/override-slots-and-layers#toggle-slots). `Default` återställer värdet till `0`. I skrivbordsläge kan värdet även ställas in med tangentbindningarna för växlingslägena.

## Konfiguration [#setup]

1. Lägg till en `CVR Lua ClientBehaviour` på valfritt GameObject i avataren och låt "Run only for Avatar's Wearer" vara markerat.
2. Skapa en CVR Lua Script-resurs med koden nedan och dra den till Script Asset.
3. Ladda upp avataren.

## Kod [#code]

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

`Start` kontrollerar `RunningInAvatar` och `IsWornByMe` och anropar `Script.Destroy` med en motivering om något av värdena är false. Om kryssrutan för skriptkörning är markerad körs skriptet ändå bara för spelaren som bär avataren. Kontrollerna skyddar om skriptet kopieras till en prop eller kryssrutan avmarkeras. `Script.Destroy` skriver sitt meddelande som ett fel i `Player.log` och tar bort skriptet, som då även försvinner från Lua-konsolen. Orsaken till att skriptet försvann finns i `Player.log`.

Lagermasker är tal med en bit per lager. `bit32.lshift(1, layer)` skapar masken för ett lager och `bit32.bor` kombinerar två masker. `CVR.CVRLayers.PlayerNetwork` är lagret för andra spelare.

Utöver startpunkten och riktningen tar `UnityEngine.Physics.Raycast` emot avståndet, lagermasken och en inställning för om strålen ska träffa colliders som fungerar som utlösare. Metoden returnerar två värden: `true` eller `false`, samt träffinformationen med `point`, `normal` och `distance`. Testet körs bara var 200:e bildruta för att hålla loggen läsbar. I ett färdigt skript skulle stråltestet utföras när resultatet behövs.

## Förväntad utskrift [#expected-output]

```text
print: Starting the Viewpoint Raycaster example!
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Raycast hit an object!
print: Hit point: (-1.61, 1.72, 5.73) | Hit normal: (-0.86, 0.00, -0.51) | Hit distance: 1,0413384437561
print: Shooting the Raycast...

```

Ta på avataren, tryck på `State 1` under Toggles på sidan Emotes & Toggles i Quick Menu och titta på en annan spelare eller på vatten. Lua-konsolen i huvudmenyn visar raderna ovan för skriptet. På andra spelares klienter startar skriptet aldrig, eftersom det bara körs för spelaren som bär avataren.
