---
title: "Uppåtkraft med handgesten tummen upp"
description: "Ett världsskript som skjuter den lokala spelaren uppåt när spelaren gör tummen upp med båda händerna."
tags: [lua, example]
sourceHash: "13c1cd64a0a5"
---

Världsskriptet skjuter den lokala spelaren upp i luften när spelaren gör tummen upp med båda händerna. Exemplet visar hur spelarens gester läses från `Player.Core`, hur en åtgärd utförs en gång per gest i stället för varje bildruta och hur spelaren flyttas med `LaunchCharacter`.

## Konfiguration [#setup]

1. Lägg till en `CVR Lua ClientBehaviour` på valfritt GameObject i världen.
2. Skapa en CVR Lua Script-resurs med koden nedan och dra den till Script Asset.

## Kod [#code]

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

`Player.Core` innehåller spelarens kärnparametrar för Animator. `GestureLeftIdx` och `GestureRightIdx` anger respektive hands gest avrundad till heltal. `2` motsvarar tummen upp, och övriga värden finns under [gestvärden](../api/player-api#gesture-values). Skriptet sparar föregående bildrutas tillstånd i `wasThumbsUp`, så spelaren skjuts uppåt bara en gång även om gesten hålls kvar i flera bildrutor.

`LaunchCharacter(velocity, overrideVerticalVelocity)` lägger till hastigheten i spelarens rörelse. Med `true` som andra argument ersätts den aktuella vertikala hastigheten i stället för att ökas, så hoppet blir lika högt oavsett om spelaren står still eller faller. En spelare som står på marken hålls kvar mot den, så `PauseGroundConstraint()` släpper den begränsningen i 0,1 sekunder precis innan spelaren skjuts iväg. Varje spelare kör en egen kopia av världsskriptet och skjuts bara uppåt på den egna klienten.

## Användning utanför världar [#use-it-outside-a-world]

Som världsskript fungerar exemplet alltid. På en avatar eller prop har `LaunchCharacter`, `PauseGroundConstraint` och `AddForce` bara effekt när världen tillåter flygning och spelarens inställning för förflyttning utan insignal tillåter innehållet. I övriga fall har anropen ingen effekt. Villkoren beskrivs under [Vilka anrop som är tillåtna](../api/player-api#who-can-call-what).

## Testning [#test-it]

Bygg världen, anslut i VR och gör tummen upp med båda händerna. Spelaren flyger upp en gång. Sänk händerna och upprepa gesten för att skjutas upp igen. Lua-konsolen i huvudmenyn visar meddelandet varje gång.
