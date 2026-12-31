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
-- Can return the local player if they are closest. If nobody is within about 3 km
-- you get an empty player rather than nil, so test it with IsValid(closest)
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```

## Keeping players for later

The lists change as players join and leave. To keep track of one player, store their `UserID` rather than their username, since usernames can change, and find them with `PlayerAPI.FindPlayerByUserId`. Like the other lookups, it returns an empty player rather than `nil` when nobody matches, and a stored player who left compares equal to `nil`, so test the result with `IsValid` rather than `~= nil`:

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

A player who leaves and comes back is a new player object, so look them up again when they join. [Listening to Events](./listen-game-events) shows the join and leave events.
