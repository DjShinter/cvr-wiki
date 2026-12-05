---
title: "Spieler in einer Instanz abfragen"
description: "Ermittle mit PlayerAPI die Spielerzahl, alle Spieler, andere Spieler, den lokalen Spieler oder den nächstgelegenen Spieler."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Die globale Variable `PlayerAPI` liefert dir alles, was du zum Abfragen von Spielern brauchst. Die folgenden Codeausschnitte decken die häufigsten Fälle ab. Alle Member findest du unter [PlayerAPI](../api/player-api).

## Spielerzahl

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Alle Spieler

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Andere Spieler

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Lokaler Spieler

```lua
local me = PlayerAPI.LocalPlayer
```

## Nächstgelegener Spieler

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
