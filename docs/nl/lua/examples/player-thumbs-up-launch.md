---
title: "Lancering met twee opgestoken duimen"
description: "Een wereldscript dat de lokale speler omhoog lanceert wanneer die beide duimen opsteekt."
tags: [lua, example]
sourceHash: "13c1cd64a0a5"
---

Dit wereldscript lanceert de lokale speler de lucht in zodra die beide duimen opsteekt. Het voorbeeld laat zien hoe een script handgebaren uitleest via `Player.Core`, één keer per gebaar reageert in plaats van elk frame, en de speler verplaatst met `LaunchCharacter`.

## Configuratie [#setup]

1. Voeg een `CVR Lua ClientBehaviour` toe aan een GameObject in de wereld.
2. Maak een CVR Lua Script aan met de onderstaande code en sleep het naar Script Asset.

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

## Werking [#how-it-works]

`Player.Core` bevat de kernwaarden van de Animator van de speler. `GestureLeftIdx` en `GestureRightIdx` bevatten de afgeronde gebaarwaarden van beide handen. De waarde `2` staat voor een opgestoken duim. Zie [Gebaarwaarden](../api/player-api#gesture-values) voor de overige waarden. Het script bewaart de toestand van het vorige frame in `wasThumbsUp`, zodat het vasthouden van het gebaar slechts één lancering veroorzaakt.

`LaunchCharacter(velocity, overrideVerticalVelocity)` voegt de opgegeven snelheid toe aan de beweging van de speler. Met `true` als tweede argument wordt de huidige verticale snelheid vervangen, zodat de sprong even hoog is als de speler stilstaat of valt. Het spel houdt een speler op de grond vast aan de ondergrond. `PauseGroundConstraint()` heft die begrenzing vlak voor de lancering gedurende 0,1 seconde op. Elke speler voert een eigen exemplaar van het wereldscript uit en lanceert uitsluitend zichzelf.

## Gebruik buiten een wereld [#use-it-outside-a-world]

Als wereldscript werkt het voorbeeld altijd. Op een avatar of prop hebben `LaunchCharacter`, `PauseGroundConstraint` en `AddForce` alleen effect als de wereld vliegen toestaat en de persoonlijke instelling van de speler voor verplaatsingen zonder eigen invoer de content toestaat. Anders hebben de aanroepen geen effect. Zie [Toegangsrechten per methode](../api/player-api#who-can-call-what) voor de voorwaarden.

## Testen [#test-it]

Bouw de wereld, betreed deze in VR en steek beide duimen op. De speler vliegt eenmaal omhoog. Laat de handen zakken en herhaal het gebaar voor een nieuwe lancering. In de Lua-console in het hoofdmenu verschijnt elke keer de melding.
