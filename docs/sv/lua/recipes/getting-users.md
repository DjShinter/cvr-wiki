---
title: "Hitta spelare i en instans"
description: "Hämta antalet spelare, alla spelare, fjärrspelarna, den lokala spelaren eller närmaste spelare med PlayerAPI."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Du hittar spelare via den globala variabeln `PlayerAPI`. Kodexemplen här visar de vanligaste fallen. På sidan [PlayerAPI](../api/player-api) hittar du alla medlemmar.

## Antal spelare

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Alla spelare

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Fjärrspelare

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Den lokala spelaren

```lua
local me = PlayerAPI.LocalPlayer
```

## Närmaste spelare

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
