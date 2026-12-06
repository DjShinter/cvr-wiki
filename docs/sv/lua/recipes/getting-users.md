---
title: "Spelare i en instans"
description: "Spelarantal, alla spelare, andra spelare, den lokala spelaren och närmaste spelare via PlayerAPI."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Spelaruppgifter hämtas via den globala variabeln `PlayerAPI`. Kodexemplen täcker de vanligaste fallen och den fullständiga listan över medlemmar finns på sidan [PlayerAPI](../api/player-api).

## Antal spelare [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Alla spelare [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Andra spelare [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Den lokala spelaren [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Närmaste spelare [#closest-player]

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
