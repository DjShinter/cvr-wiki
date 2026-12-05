---
title: "Finn spillere i en instans"
description: "Hent spillerantallet, alle spillere, andre spillere, den lokale spilleren eller den nærmeste spilleren med PlayerAPI."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Den globale verdien `PlayerAPI` gir deg det du trenger for å finne spillere. Kodebitene dekker de vanligste tilfellene. Den fullstendige lista over medlemmer finner du på [PlayerAPI](../api/player-api).

## Antall spillere

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Alle spillere

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Andre spillere

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Den lokale spilleren

```lua
local me = PlayerAPI.LocalPlayer
```

## Nærmeste spiller

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
