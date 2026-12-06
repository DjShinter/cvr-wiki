---
title: "Spelers in een instantie"
description: "Het aantal spelers, alle spelers, andere spelers, de lokale speler en de dichtstbijzijnde speler opvragen met PlayerAPI."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Alles wat nodig is om spelers te vinden is beschikbaar via de globale variabele `PlayerAPI`. De codefragmenten tonen de meest gebruikte manieren om spelers op te vragen. Het volledige overzicht van API-elementen staat op de pagina [PlayerAPI](../api/player-api).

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
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
