---
title: "Récupérer les joueurs d’une instance"
description: "Utilisez PlayerAPI pour obtenir le nombre de joueurs, tous les joueurs, les joueurs distants, le joueur local ou le joueur le plus proche."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

La variable globale `PlayerAPI` donne accès aux joueurs de l’instance. Les extraits ci-dessous couvrent les cas courants. La page [PlayerAPI](../api/player-api) répertorie tous les membres disponibles.

## Nombre de joueurs

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Tous les joueurs

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Joueurs distants

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Joueur local

```lua
local me = PlayerAPI.LocalPlayer
```

## Joueur le plus proche

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
