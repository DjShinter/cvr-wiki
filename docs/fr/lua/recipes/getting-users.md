---
title: "Recherche de joueurs dans une instance"
description: "PlayerAPI donne accès au nombre de joueurs, à la liste complète des joueurs, aux joueurs distants, au joueur local et au joueur le plus proche."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

La variable globale `PlayerAPI` fournit tout le nécessaire pour trouver les joueurs d’une instance. Les extraits ci-dessous illustrent les usages les plus courants, et la page [PlayerAPI](../api/player-api) donne la liste complète des membres.

## Nombre total de joueurs [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Ensemble des joueurs [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Joueurs distants [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Joueur local [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Joueur le plus proche [#closest-player]

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
