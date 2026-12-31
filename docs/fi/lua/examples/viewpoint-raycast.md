---
title: "Sädetesti katselupisteestä"
description: "Avatarin skripti tekee käyttäjän katselupisteestä sädetestin, joka kattaa vain veden ja muiden pelaajien tasot."
tags: [lua, example]
sourceHash: "74b99f8c2404"
---

Avatarin skripti lähettää säteen käyttäjän katselupisteestä katselusuuntaan ja tulostaa osumatiedot. Esimerkissä muodostetaan tasomaski tyyppiä `CVR.CVRLayers` käyttäen, luetaan metodin `Physics.Raycast` palauttamat osumatiedot sekä tarkistetaan skriptin suorituspaikka ja poistetaan skripti, jos se suoritetaan väärässä paikassa.

Säde osuu vain muihin pelaajiin ja veden tasolla oleviin kohteisiin. Skripti tekee sädetestin vain, kun ydinparametrin `Toggle` arvo on `1`. Avaa Quick Menu, siirry sivulle Emotes & Toggles ja paina Toggles-osion toista painiketta, `State 1` (painikkeen nimi voi olla avatarissa toinen, katso [Vaihtovalintojen korvauspaikat](/avatars/override-slots-and-layers#toggle-slots)). Painike `Default` palauttaa arvoksi `0`. Työpöytätilassa arvoa voi muuttaa myös vaihtovalintojen pikanäppäimillä.

## Käyttöönotto [#setup]

1. Lisää `CVR Lua ClientBehaviour` mihin tahansa avatarin GameObjectiin ja jätä "Run only for Avatar's Wearer" käyttöön.
2. Luo alla olevasta koodista CVR Lua Script ja vedä se Script Asset -kenttään.
3. Lähetä avatar.

## Koodi [#code]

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

## Toimintaperiaate [#how-it-works]

`Start` tarkistaa arvot `RunningInAvatar` ja `IsWornByMe` ja kutsuu metodia `Script.Destroy` syyn sisältävällä viestillä, jos jompikumpi arvo on epätosi. Suoritusvalinnan ollessa käytössä skripti suoritetaan joka tapauksessa vain avatarin käyttäjän peliasiakkaalla. Tarkistukset estävät tarpeettoman suorituksen myös, jos skripti kopioidaan propiin tai suoritusvalinta poistetaan käytöstä. `Script.Destroy` kirjoittaa viestinsä virheenä tiedostoon `Player.log` ja poistaa skriptin, jolloin skripti katoaa myös Lua-konsolista. Poiston syy selviää tiedostosta `Player.log`.

Tasomaskit ovat lukuja, joissa on yksi bitti tasoa kohden. `bit32.lshift(1, layer)` muodostaa yhden tason maskin ja `bit32.bor` yhdistää kaksi maskia. `CVR.CVRLayers.PlayerNetwork` on taso, jolla toiset pelaajat ovat.

Alkupisteen ja suunnan lisäksi `UnityEngine.Physics.Raycast` ottaa argumenteikseen etäisyyden, tasomaskin ja tiedon siitä, osuuko säde myös laukaisutörmäyttimiin. Metodi palauttaa kaksi arvoa, `true` tai `false` sekä osumatiedot, joissa on `point`, `normal` ja `distance`. Sädetesti tehdään vain joka 200. ruudulla, jotta loki pysyy luettavana. Varsinaisessa skriptissä testi tehtäisiin silloin, kun tulosta tarvitaan.

## Esimerkkituloste [#expected-output]

```text
print: Starting the Viewpoint Raycaster example!
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Raycast hit an object!
print: Hit point: (-1.61, 1.72, 5.73) | Hit normal: (-0.86, 0.00, -0.51) | Hit distance: 1,0413384437561
print: Shooting the Raycast...

```

Ota avatar käyttöön, paina Quick Menun Emotes & Toggles -sivun Toggles-osiossa painiketta `State 1` ja katso toista pelaajaa tai vettä. Päävalikon Lua-konsoli näyttää skriptin kohdalla yllä olevat rivit. Skripti ei käynnisty muiden pelaajien peliasiakkailla, sillä se suoritetaan vain avatarin käyttäjälle.
