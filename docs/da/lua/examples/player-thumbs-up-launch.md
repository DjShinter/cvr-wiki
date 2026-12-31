---
title: "Afsæt med begge tommelfingre opad"
description: "Et verdensscript, der sender den lokale spiller op i luften, når spilleren viser tommelfinger op med begge hænder."
tags: [lua, example]
sourceHash: "13c1cd64a0a5"
---

Dette verdensscript sender den lokale spiller op i luften, når spilleren viser tommelfinger op med begge hænder. Eksemplet viser, hvordan scriptet læser spillerens håndgestusser fra `Player.Core`, reagerer én gang pr. gestus frem for ved hvert billede og flytter spilleren med `LaunchCharacter`.

## Opsætning [#setup]

1. Tilføj en `CVR Lua ClientBehaviour` til et valgfrit GameObject i verdenen.
2. Opret et CVR Lua Script med koden nedenfor, og træk det ind i Script Asset.

## Kode [#code]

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

## Funktion [#how-it-works]

`Player.Core` indeholder spillerens kerneparametre til Animator, og `GestureLeftIdx` og `GestureRightIdx` angiver hver hånds gestus afrundet til et helt tal. Værdien `2` betyder tommelfinger op. De øvrige værdier fremgår af [Værdier for håndgestusser](../api/player-api#gesture-values). Scriptet gemmer tilstanden fra det foregående billede i `wasThumbsUp`, så et afsæt kun udløses én gang, når du holder gestussen.

`LaunchCharacter(velocity, overrideVerticalVelocity)` lægger en hastighed til spillerens bevægelse. Hvis andet argument er `true`, erstatter funktionen den nuværende lodrette hastighed med den angivne værdi, så springet får samme højde, uanset om spilleren står stille eller falder. Spillet holder normalt en stående spiller bundet til underlaget, så `PauseGroundConstraint()` ophæver denne binding i 0,1 sekund lige før afsættet. Hver spiller kører sin egen kopi af verdensscriptet, som kun sender den lokale spiller op i luften.

## Brug uden for en verden [#use-it-outside-a-world]

Som verdensscript virker det altid. På en avatar eller prop har `LaunchCharacter`, `PauseGroundConstraint` og `AddForce` kun virkning, hvis verdenen tillader flyvning, og spillerens indstilling for bevægelse uden input tillader indholdet. Ellers har kaldene ingen virkning. Se [Adgang til metoder](../api/player-api#who-can-call-what) for reglerne.

## Test [#test-it]

Byg verdenen, gå ind i den i VR, og vis tommelfinger op med begge hænder. Du flyver op én gang. Sænk hænderne, og gentag gestussen for at få et nyt afsæt. Lua-konsollen i hovedmenuen viser meddelelsen hver gang.
