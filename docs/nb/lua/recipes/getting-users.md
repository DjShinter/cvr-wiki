---
title: "Spillere i en instans"
description: "Bruk PlayerAPI til å telle spillerne, hente alle eller bare dem på andre klienter, og slå opp den lokale eller nærmeste spilleren."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Bruk den globale verdien `PlayerAPI` til å finne spillere. Eksemplene nedenfor dekker de vanligste oppslagene, og den fullstendige oversikten over medlemmer står i [PlayerAPI](../api/player-api).

## Spillerantall [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Alle spillere [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Spillere på andre klienter [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Lokal spiller [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Nærmeste spiller [#closest-player]

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
