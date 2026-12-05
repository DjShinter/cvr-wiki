---
title: "Pagkuha ng mga Manlalaro sa Isang Instance"
description: "Kunin sa PlayerAPI ang bilang ng mga manlalaro, lahat ng manlalaro, ang mga remote na manlalaro, ang lokal na manlalaro o ang pinakamalapit na manlalaro."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Nasa global na `PlayerAPI` ang mga kailangan mo para maghanap ng manlalaro. Ipinapakita ng mga snippet na ito ang mga karaniwang gamit nito. Nasa page ng [PlayerAPI](../api/player-api) ang buong listahan ng mga miyembro.

## Bilang ng mga manlalaro

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Lahat ng manlalaro

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Mga remote na manlalaro

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Lokal na manlalaro

```lua
local me = PlayerAPI.LocalPlayer
```

## Pinakamalapit na manlalaro

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
