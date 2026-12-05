---
title: "Spelers in een instantie opvragen"
description: "Vraag met PlayerAPI het aantal spelers, alle spelers, andere spelers, de lokale speler of de dichtstbijzijnde speler op."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Met de globale variabele `PlayerAPI` vind je de spelers die je nodig hebt. Deze codefragmenten laten de meest voorkomende toepassingen zien. Op de pagina [PlayerAPI](../api/player-api) vind je alle leden.

## Aantal spelers

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Alle spelers

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Andere spelers

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Lokale speler

```lua
local me = PlayerAPI.LocalPlayer
```

## Dichtstbijzijnde speler

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
