---
title: "Spielerabfragen in einer Instanz"
description: "Mit PlayerAPI lassen sich die Spielerzahl, alle Spieler, andere Spieler sowie der lokale oder der nächstgelegene Spieler abfragen."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Alle Spielerabfragen greifen auf die globale Variable `PlayerAPI` zu. Die folgenden Codeausschnitte zeigen die häufigsten Anwendungsfälle. Eine vollständige Liste der API-Elemente steht unter [PlayerAPI](../api/player-api).

## Spielerzahl [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Alle Spieler [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Andere Spieler [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Lokaler Spieler [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Nächstgelegener Spieler [#closest-player]

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
