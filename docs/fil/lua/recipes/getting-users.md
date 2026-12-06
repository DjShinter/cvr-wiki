---
title: "Pagkuha ng mga Manlalaro sa Instance"
description: "Paggamit ng PlayerAPI para makuha ang bilang o buong listahan ng mga manlalaro, ang mga remote na manlalaro, ang lokal na manlalaro o ang pinakamalapit na manlalaro."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Nasa global na `PlayerAPI` ang lahat ng kailangan sa paghahanap ng mga manlalaro sa instance. Ipinapakita ng mga snippet sa ibaba ang mga karaniwang gamit nito, at nasa pahina ng [PlayerAPI](../api/player-api) ang kumpletong listahan ng mga member.

## Bilang ng mga manlalaro [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Lahat ng manlalaro [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Mga remote na manlalaro [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Lokal na manlalaro [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Pinakamalapit na manlalaro [#closest-player]

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
