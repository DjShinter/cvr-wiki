---
title: "Spelers in een instantie"
description: "Het aantal spelers, alle spelers, andere spelers, de lokale speler en de dichtstbijzijnde speler opvragen met PlayerAPI."
tags: [lua, recipes, players]
sourceHash: "b7816a666406"
---

De globale variabele `PlayerAPI` biedt alles wat nodig is om spelers te vinden. De volgende codefragmenten behandelen de meest voorkomende situaties. Alle API-elementen staan op de pagina [PlayerAPI](../api/player-api).

## Aantal spelers [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Alle spelers [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Andere spelers [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Lokale speler [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Dichtstbijzijnde speler [#closest-player]

```lua
-- Can return the local player if they are closest. If nobody is within about 3 km
-- you get an empty player rather than nil, so test it with IsValid(closest)
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```

## Spelers bewaren voor later gebruik [#keeping-players-for-later]

De lijsten veranderen wanneer spelers aansluiten en vertrekken. Sla om een specifieke speler te blijven volgen diens `UserID` op, omdat gebruikersnamen kunnen veranderen, en zoek de speler op met `PlayerAPI.FindPlayerByUserId`. Net als de andere zoekmethoden geeft deze methode een leeg spelerobject terug in plaats van `nil` als er geen overeenkomst is. Een bewaarde spelerreferentie van een vertrokken speler is bij vergelijking gelijk aan `nil`. Controleer het resultaat daarom met `IsValid` in plaats van `~= nil`.

```lua
-- The UserID you saved earlier, for example from player.UserID
local targetId = "the-user-id-you-saved"
local target = nil

function Start()
    target = PlayerAPI.FindPlayerByUserId(targetId)
end

function Update()
    if not IsValid(target) then return end -- not found, or they left
    -- use target here
end
```

Als een speler vertrekt en weer aansluit, krijgt die een nieuw spelerobject. Zoek de speler dus opnieuw op bij het aansluiten. [Afhandeling van spelgebeurtenissen](./listen-game-events) toont de gebeurtenissen bij het aansluiten en vertrekken van spelers.
