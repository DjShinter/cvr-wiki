---
title: "Teleportatie uit het water"
description: "Een wereldscript dat de lokale speler naar een vaste positie teleporteert zodra die volledig onder water is."
tags: [lua, example]
sourceHash: "4aacf3572580"
---

Dit wereldscript teleporteert de lokale speler naar een vaste plek zodra die volledig onder water is, bijvoorbeeld om een speler die in diep water duikt terug te brengen naar de oever. Het voorbeeld laat zien hoe een script elk frame de toestand van de lokale speler uitleest en de speler met `TeleportPlayerTo` verplaatst.

## Configuratie [#setup]

1. Maak in de wereld water waarin spelers kunnen zwemmen met een [Fluid Volume](/cck/components/fluid-volume) van de CCK. Zonder deze component raakt de speler nooit ondergedompeld.
2. Voeg een `CVR Lua ClientBehaviour` toe aan een GameObject in de wereld, bijvoorbeeld een leeg object met de naam `Scripts`.
3. Maak een CVR Lua Script aan met de onderstaande code en sleep het naar Script Asset. Vervang `(0, 10, 0)` door een veilige positie in de wereld.

## Code [#code]

```lua
UnityEngine = require("UnityEngine")

local function isPlayerFullyImmersed(player)
    return player.ImmersionDepth >= 1
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player

    if localPlayer and isPlayerFullyImmersed(localPlayer) then
        local targetPosition = UnityEngine.NewVector3(0, 10, 0) -- Teleport to position (0, 10, 0)
        localPlayer.TeleportPlayerTo(targetPosition, false, true, false)
        print("Player fully immersed in water. Teleporting to (0, 10, 0).")
    end
end
```

## Werking [#how-it-works]

`ImmersionDepth` loopt van `0` (buiten het water) tot `1` (volledig onder water) en is alleen beschikbaar voor de lokale speler. Elke speler voert een eigen exemplaar van het wereldscript uit, dat uitsluitend de lokale speler verplaatst. De teleportatie gebeurt dus op de eigen client van elke speler.

`TeleportPlayerTo(position, interpolate, updateGround, preserveVelocity)` verplaatst de speler in dit voorbeeld direct (zonder interpolatie), werkt het grondcontact op de nieuwe positie bij en laat de bestaande snelheid vervallen, zodat de speler na de teleportatie niet verder zinkt.

## Gebruik buiten een wereld [#use-it-outside-a-world]

Gebruik dit voorbeeld als wereldscript. Wereldscripts mogen de speler altijd verplaatsen. Een avatar- of propscript kan dezelfde functie aanroepen, maar het spel past de verplaatsing alleen toe als de wereld vliegen toestaat en de persoonlijke instelling voor verplaatsingen zonder eigen invoer de avatar of prop toestaat (standaard eigen content en die van vrienden). Anders heeft de aanroep stilzwijgend geen effect. Zie [Toegangsrechten per methode](../api/player-api#who-can-call-what) voor de voorwaarden.

## Testen [#test-it]

Bouw de wereld, spring in het water en zwem omlaag tot volledige onderdompeling. De speler komt op de doelpositie terecht en de Lua-console in het hoofdmenu toont bij elke teleportatie eenmaal de melding "Teleporting".
