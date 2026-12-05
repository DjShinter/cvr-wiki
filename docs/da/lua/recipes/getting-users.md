---
title: "Find spillere i en instans"
description: "Brug PlayerAPI til at finde antallet af spillere, alle spillere, de andre spillere, den lokale spiller eller den nærmeste spiller."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Den globale værdi `PlayerAPI` giver dig det, du skal bruge for at finde spillere. Kodeeksemplerne her dækker de mest almindelige opslag. Du finder alle medlemmerne under [PlayerAPI](../api/player-api).

## Antal spillere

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

## Den lokale spiller

```lua
local me = PlayerAPI.LocalPlayer
```

## Den nærmeste spiller

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
