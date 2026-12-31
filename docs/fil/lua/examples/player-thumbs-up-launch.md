---
title: "Pagtulak paitaas gamit ang thumbs up"
description: "World script na nagtutulak paitaas sa lokal na manlalaro kapag parehong naka-thumbs up ang dalawang kamay."
tags: [lua, example]
sourceHash: "13c1cd64a0a5"
---

Itinutulak ng world script na ito ang lokal na manlalaro paitaas sa ere kapag parehong naka-thumbs up ang dalawang kamay. Ipinapakita rito kung paano basahin ang mga galaw ng kamay ng manlalaro mula sa `Player.Core`, magpatakbo ng aksiyon nang isang beses sa bawat galaw sa halip na sa bawat frame, at ilipat ang manlalaro gamit ang `LaunchCharacter`.

## Pag-set up [#setup]

1. Magdagdag ng `CVR Lua ClientBehaviour` sa anumang GameObject sa world.
2. Gumawa ng CVR Lua Script gamit ang code sa ibaba at i-drag ito sa Script Asset.

## Code [#code]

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

## Pag-andar ng script [#how-it-works]

Nasa `Player.Core` ang mga value ng core parameter ng Animator ng manlalaro, at nasa `GestureLeftIdx` at `GestureRightIdx` ang galaw ng bawat kamay na ni-round sa buong numero. Ang `2` ay thumbs up, at nakalista ang iba pa sa [Mga value ng galaw ng kamay](../api/player-api#gesture-values). Itinatago ng script sa `wasThumbsUp` ang state mula sa naunang frame, kaya isang beses lamang itinutulak paitaas ang manlalaro habang nananatili ang galaw, sa halip na sa bawat frame.

Idinaragdag ng `LaunchCharacter(velocity, overrideVerticalVelocity)` ang velocity sa paggalaw ng manlalaro. Kapag `true` ang pangalawang argument, pinapalitan ang kasalukuyang bilis sa patayong direksiyon sa halip na dagdagan ito, kaya pareho ang taas ng talon nakatayo man o nahuhulog ang manlalaro. Kapag nakatayo sa lupa ang manlalaro, pinananatili siyang nakasayad dito, kaya inaalis ng `PauseGroundConstraint()` ang pagpigil na ito sa loob ng 0.1 segundo bago ang pagtulak. May sariling kopya ng world script ang bawat manlalaro at sarili lamang niya ang naitutulak paitaas.

## Paggamit sa labas ng world [#use-it-outside-a-world]

Palagi itong gumagana bilang world script. Sa avatar o prop, may epekto lamang ang `LaunchCharacter`, `PauseGroundConstraint` at `AddForce` kung pinapayagan ng world ang flight at pinahihintulutan ng setting ng manlalaro para sa paglipat nang walang input ang content. Kung hindi, walang epekto ang mga ito. Nasa [Mga pahintulot sa pagtawag ng method](../api/player-api#who-can-call-what) ang mga patakaran.

## Pagsubok [#test-it]

I-build ang world, sumali rito sa VR at mag-thumbs up gamit ang dalawang kamay. Isang beses lilipad paitaas ang manlalaro. Ibaba ang mga kamay at ulitin ang galaw para sa panibagong pagtulak. Sa bawat pagtulak, lalabas ang mensahe sa Lua console sa Main Menu.
