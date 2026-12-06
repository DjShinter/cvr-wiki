---
title: "Consulta de jogadores em uma instância"
description: "PlayerAPI permite consultar quantos jogadores estão na instância, listar todos ou apenas os remotos e localizar o jogador local ou o mais próximo."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

A variável global `PlayerAPI` reúne os recursos para localizar jogadores em uma instância. Os trechos abaixo ilustram as consultas mais comuns, e a referência de [PlayerAPI](../api/player-api) traz a lista completa de membros.

## Número de jogadores [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Todos os jogadores [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Jogadores remotos [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Jogador local [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Jogador mais próximo [#closest-player]

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
