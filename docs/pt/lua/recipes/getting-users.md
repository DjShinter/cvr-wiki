---
title: "Como obter os jogadores de uma instância"
description: "Use PlayerAPI para obter a contagem de jogadores, todos os jogadores, os jogadores remotos, o jogador local ou o jogador mais próximo."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

A variável global `PlayerAPI` reúne o que você precisa para buscar jogadores. Os trechos abaixo mostram os casos mais comuns. Veja a lista completa de membros em [PlayerAPI](../api/player-api).

## Contagem de jogadores

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Todos os jogadores

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Jogadores remotos

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Jogador local

```lua
local me = PlayerAPI.LocalPlayer
```

## Jogador mais próximo

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
