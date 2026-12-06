---
title: "Opslag af spillere i en instans"
description: "Med PlayerAPI kan et script hente antallet af spillere, få en liste over alle spillere eller kun andre spillere end den lokale og finde den lokale eller den nærmeste spiller."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Den globale værdi `PlayerAPI` samler alle funktioner og egenskaber til spilleropslag. Eksemplerne dækker de mest almindelige opslag, og den fulde liste over medlemmer står under [PlayerAPI](../api/player-api).

## Antal spillere [#player-count]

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

## Andre spillere end den lokale [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Den lokale spiller [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Den nærmeste spiller [#closest-player]

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
