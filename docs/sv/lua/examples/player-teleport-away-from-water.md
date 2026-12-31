---
title: "Teleportering ur vatten"
description: "Ett världsskript som teleporterar den lokala spelaren till en bestämd position när spelaren hamnar helt under vatten."
tags: [lua, example]
sourceHash: "4aacf3572580"
---

Världsskriptet teleporterar den lokala spelaren till en bestämd plats så snart spelaren hamnar helt under vatten, till exempel för att skicka tillbaka spelaren till stranden vid dykning på djupt vatten. Exemplet visar hur den lokala spelarens tillstånd läses av varje bildruta och hur spelaren flyttas med `TeleportPlayerTo`.

## Konfiguration [#setup]

1. Skapa vatten som spelaren kan simma i med en CCK-komponent av typen [Fluid Volume](/cck/components/fluid-volume). Utan en sådan kan spelaren aldrig hamna under vatten.
2. Lägg till en `CVR Lua ClientBehaviour` på valfritt GameObject i världen, till exempel ett tomt objekt med namnet `Scripts`.
3. Skapa en CVR Lua Script-resurs med koden nedan och dra den till Script Asset. Ändra `(0, 10, 0)` till en säker plats i världen.

## Kod [#code]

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

## Funktion [#how-it-works]

`ImmersionDepth` går från `0` (utanför vattnet) till `1` (helt under vatten) och är bara tillgänglig för den lokala spelaren. Varje spelare kör en egen kopia av världsskriptet och varje kopia kan bara flytta den lokala spelaren, så teleporteringen sker på varje spelares egen klient.

`TeleportPlayerTo(position, interpolate, updateGround, preserveVelocity)` flyttar i det här fallet spelaren omedelbart (utan interpolering), uppdaterar markkontakten på den nya platsen och nollställer hastigheten så att spelaren inte fortsätter att sjunka efter teleporteringen.

## Användning utanför världar [#use-it-outside-a-world]

Exemplet bör användas som världsskript. Världsskript får alltid flytta spelaren. Ett avatar- eller propskript kan anropa samma funktion, men spelet utför bara förflyttningen om världen tillåter flygning och spelarens egen inställning för förflyttning utan insignal tillåter avataren eller propen (som standard spelarens eget och vänners innehåll). I övriga fall har anropet ingen effekt och inget felmeddelande visas. Villkoren beskrivs under [Vilka anrop som är tillåtna](../api/player-api#who-can-call-what).

## Testning [#test-it]

Bygg världen, hoppa i vattnet och simma ned tills spelaren är helt under vatten. Spelaren hamnar på målpositionen och Lua-konsolen i huvudmenyn visar meddelandet "Teleporting" en gång per teleportering.
