---
title: "How to get Players in an Instance"
description: "Get the player count, all players, remote players, the local player or the closest player with PlayerAPI."
tags: [lua, recipes, players]
---

Everything you need for finding players comes from the `PlayerAPI` global. These snippets cover the common cases, and the full list of members is on the [PlayerAPI](../api/player-api) page.

## Player count

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## All players

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Remote players

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Local player

```lua
local me = PlayerAPI.LocalPlayer
```

## Closest player

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
