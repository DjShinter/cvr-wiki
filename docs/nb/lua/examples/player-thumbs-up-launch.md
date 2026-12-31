---
title: "Oppskyting med tommel opp"
description: "Et verdensskript som skyter den lokale spilleren opp i luften når begge hendene viser tommel opp."
tags: [lua, example]
sourceHash: "13c1cd64a0a5"
---

Dette verdensskriptet skyter den lokale spilleren opp i luften når spilleren viser tommel opp med begge hender. Eksemplet viser hvordan du leser håndbevegelsene fra `Player.Core`, reagerer én gang per håndbevegelse fremfor for hvert bilde og flytter spilleren med `LaunchCharacter`.

## Oppsett [#setup]

1. Legg til en `CVR Lua ClientBehaviour` på et valgfritt GameObject i verdenen.
2. Opprett et CVR Lua Script med koden nedenfor, og dra det til Script Asset.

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

## Virkemåte [#how-it-works]

`Player.Core` inneholder spillerens kjerneverdier for Animator. `GestureLeftIdx` og `GestureRightIdx` angir håndbevegelsene for hver hånd, avrundet til heltall. `2` betyr tommel opp, og de andre verdiene står under [Verdier for håndbevegelser](../api/player-api#gesture-values). Skriptet husker tilstanden fra forrige bilde i `wasThumbsUp`, slik at spilleren skytes opp én gang og ikke for hvert bilde så lenge håndbevegelsen holdes.

`LaunchCharacter(velocity, overrideVerticalVelocity)` legger hastigheten til spillerens bevegelse. Med `true` som andre argument erstattes den gjeldende vertikale hastigheten, slik at hopphøyden blir den samme enten spilleren står stille eller faller. En spiller som står på bakken, holdes fast til den. Derfor opphever `PauseGroundConstraint()` bakkebindingen i 0,1 sekunder rett før oppskytingen. Hver spiller kjører sin egen kopi av verdensskriptet og skyter bare seg selv opp i luften.

## Bruk utenfor en verden [#use-it-outside-a-world]

Som verdensskript virker dette alltid. På en avatar eller prop har `LaunchCharacter`, `PauseGroundConstraint` og `AddForce` bare virkning hvis verdenen tillater flyging og spillerens innstilling for bevegelse uten inndata tillater innholdet. Ellers gjør kallene ingenting. Se reglene under [Tilgang til funksjoner](../api/player-api#who-can-call-what).

## Testing [#test-it]

Bygg verdenen, gå inn i den i VR og vis tommel opp med begge hender. Du skytes opp én gang. Senk hendene og gjenta bevegelsen for å skytes opp på nytt. Lua-konsollen i hovedmenyen viser meldingen hver gang.
