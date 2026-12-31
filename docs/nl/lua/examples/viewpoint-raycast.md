---
title: "Raycast vanuit het kijkpunt"
description: "Een avatarscript dat vanuit het kijkpunt van de speler die de avatar draagt een raycast uitvoert tegen de lagen voor water en andere spelers."
tags: [lua, example]
sourceHash: "74b99f8c2404"
---

Dit avatarscript stuurt een straal in de kijkrichting van de speler die de avatar draagt en schrijft naar de console wat de straal raakt. Het voorbeeld laat zien hoe een script een laagmasker samenstelt met `CVR.CVRLayers`, welke informatie `Physics.Raycast` bij een treffer teruggeeft en hoe een script de eigen uitvoercontext kan controleren en zichzelf op de verkeerde plek kan verwijderen.

De straal raakt alleen andere spelers en de waterlaag. De raycast wordt uitsluitend uitgevoerd zolang de kernparameter `Toggle` van de lokale speler op `1` staat. Open het Quick Menu, ga naar Emotes & Toggles en druk onder Toggles op `State 1`, de tweede knop. De knop kan voor de avatar een andere naam hebben, zie [Toggle-slots](/avatars/override-slots-and-layers#toggle-slots). Met `Default` gaat de waarde terug naar `0`. In desktopmodus is de waarde ook met de sneltoetsen voor Toggles in te stellen.

## Configuratie [#setup]

1. Voeg een `CVR Lua ClientBehaviour` toe aan een GameObject binnen de avatar en laat "Run only for Avatar's Wearer" ingeschakeld.
2. Maak een CVR Lua Script aan met de onderstaande code en sleep het naar Script Asset.
3. Upload de avatar.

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

## Werking [#how-it-works]

`Start` controleert `RunningInAvatar` en `IsWornByMe` en roept `Script.Destroy` met een reden aan als een van beide onwaar is. Als de schakelaar voor uitvoering alleen door de drager aanstaat, draait het script uitsluitend bij die speler. Dankzij de controles stopt het script ook als het naar een prop wordt gekopieerd of de schakelaar wordt uitgezet en een andere speler de avatar draagt. `Script.Destroy` schrijft de melding als fout naar `Player.log` en verwijdert het script, waardoor het ook uit de Lua-console verdwijnt. In `Player.log` staat de reden.

Laagmaskers zijn getallen met één bit per laag. `bit32.lshift(1, layer)` maakt het masker voor één laag en `bit32.bor` combineert twee maskers. `CVR.CVRLayers.PlayerNetwork` is de laag waarop andere spelers zich bevinden.

Naast een startpunt en een richting verwacht `UnityEngine.Physics.Raycast` de afstand, het laagmasker en de instelling die bepaalt of de straal triggers raakt. De functie geeft twee waarden terug, `true` of `false` en de informatie over de treffer met `point`, `normal` en `distance`. Door slechts eenmaal per 200 frames een raycast uit te voeren blijft het logbestand leesbaar. Voer een raycast in een script uit wanneer het resultaat nodig is.

## Verwachte uitvoer [#expected-output]

```text
print: Starting the Viewpoint Raycaster example!
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Raycast hit an object!
print: Hit point: (-1.61, 1.72, 5.73) | Hit normal: (-0.86, 0.00, -0.51) | Hit distance: 1,0413384437561
print: Shooting the Raycast...

```

Draag de avatar om het script te testen, druk op `State 1` onder Toggles op de pagina Emotes & Toggles van het Quick Menu en kijk naar een andere speler of naar water. In de Lua-console in het hoofdmenu verschijnen de bovenstaande regels bij het script. Op de client van een andere speler start het script nooit, omdat het alleen voor de drager van de avatar wordt uitgevoerd.
