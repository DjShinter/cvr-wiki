---
title: "Teleportering fra vand"
description: "Et verdensscript, der teleporterer den lokale spiller til en fast position, så snart spilleren er helt under vand."
tags: [lua, example]
sourceHash: "4aacf3572580"
---

Dette verdensscript teleporterer den lokale spiller til et fast sted, så snart spilleren er helt under vand, f.eks. hvis verdenen skal sende spilleren tilbage til bredden efter et dyk på dybt vand. Eksemplet viser, hvordan scriptet læser den lokale spillers tilstand for hvert billede og flytter spilleren med `TeleportPlayerTo`.

## Opsætning [#setup]

1. Opret vand, som spilleren kan svømme i, med CCK-komponenten [Fluid Volume](/cck/components/fluid-volume). Uden den registrerer spillet aldrig, at spilleren er under vand.
2. Tilføj en `CVR Lua ClientBehaviour` til et valgfrit GameObject i verdenen, f.eks. et tomt objekt med navnet `Scripts`.
3. Opret et CVR Lua Script med koden nedenfor, og træk det ind i Script Asset. Skift `(0, 10, 0)` til en sikker position i verdenen.

## Kode [#code]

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

Værdien af `ImmersionDepth` går fra `0` (uden for vandet) til `1` (helt under vand) og er kun tilgængelig for den lokale spiller. Hver spiller kører sin egen kopi af et verdensscript, og hver kopi flytter kun den lokale spiller, så alle spillere teleporteres af deres egen klient.

`TeleportPlayerTo(position, interpolate, updateGround, preserveVelocity)` flytter her spilleren med det samme (uden interpolation), opdaterer spillerens kontakt med underlaget på den nye position og nulstiller hastigheden, så spilleren ikke fortsætter med at synke efter teleporteringen.

## Brug uden for en verden [#use-it-outside-a-world]

Behold scriptet som verdensscript. Verdensscripts må altid flytte spilleren. Et avatarscript eller propscript kan kalde samme funktion, men spillet flytter kun spilleren, hvis verdenen tillader flyvning, og spillerens indstilling for bevægelse uden input tillader det pågældende indhold (som standard spillerens eget indhold og venners indhold). Ellers har kaldet ingen virkning og giver ingen fejlmeddelelse. Se [Adgang til metoder](../api/player-api#who-can-call-what) for reglerne.

## Test [#test-it]

Byg verdenen, hop i vandet, og svøm ned, indtil du er helt under vand. Du lander på målpositionen, og Lua-konsollen i hovedmenuen viser meddelelsen med "Teleporting" én gang pr. teleportering.
