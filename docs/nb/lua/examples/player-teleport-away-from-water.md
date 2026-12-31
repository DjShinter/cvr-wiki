---
title: "Teleportering ut av vannet"
description: "Et verdensskript som teleporterer den lokale spilleren til en fast posisjon når spilleren er helt under vann."
tags: [lua, example]
sourceHash: "4aacf3572580"
---

Så snart den lokale spilleren er helt under vann, teleporterer dette verdensskriptet spilleren til et bestemt sted. En verden kan for eksempel sende spilleren tilbake til land ved dykking på dypt vann. Eksemplet viser hvordan du leser spillerens tilstand for hvert bilde og flytter spilleren med `TeleportPlayerTo`.

## Oppsett [#setup]

1. Lag vann som spilleren kan svømme i, med en CCK-komponent av typen [Fluid Volume](/cck/components/fluid-volume). Uten denne komponenten blir spilleren aldri registrert som nedsenket.
2. Legg til en `CVR Lua ClientBehaviour` på et valgfritt GameObject i verdenen, for eksempel et tomt objekt med navnet `Scripts`.
3. Opprett et CVR Lua Script med koden nedenfor, og dra det til Script Asset. Endre `(0, 10, 0)` til et trygt sted i verdenen din.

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

## Virkemåte [#how-it-works]

`ImmersionDepth` har verdier fra `0` (utenfor vannet) til `1` (helt under vann) og er bare tilgjengelig for den lokale spilleren. Hver spiller kjører sin egen kopi av et verdensskript, og hver kopi flytter bare den lokale spilleren. Alle spillerne teleporteres derfor av sin egen klient.

Med argumentene i eksemplet flytter `TeleportPlayerTo(position, interpolate, updateGround, preserveVelocity)` spilleren umiddelbart (uten interpolering) og oppdaterer bakkekontakten på det nye stedet. Hastigheten beholdes ikke, slik at spilleren ikke fortsetter å synke etter teleporteringen.

## Bruk utenfor en verden [#use-it-outside-a-world]

Behold dette som et verdensskript. Verdensskript kan alltid flytte spilleren. Et avatar- eller propskript kan kalle samme funksjon, men spillet flytter bare spilleren hvis verdenen tillater flyging og spillerens egen innstilling for bevegelse uten inndata tillater den aktuelle avataren eller proppen (som standard eget innhold og venners innhold). Ellers har kallet ingen virkning og gir ingen feilmelding. Se reglene under [Tilgang til funksjoner](../api/player-api#who-can-call-what).

## Testing [#test-it]

Bygg verdenen, hopp i vannet og svøm ned til du er helt under vann. Du havner på målposisjonen, og Lua-konsollen i hovedmenyen viser meldingen "Teleporting" én gang per teleportering.
