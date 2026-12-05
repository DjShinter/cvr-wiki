---
title: "Obtener los jugadores de una instancia"
description: "Usa PlayerAPI para contar jugadores y obtener la lista completa, los jugadores remotos, el jugador local o el más cercano."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Usa la variable global `PlayerAPI` para buscar jugadores. Estos fragmentos cubren los casos más comunes. Puedes consultar todos los miembros en la página de [PlayerAPI](../api/player-api).

## Número de jugadores

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Todos los jugadores

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Jugadores remotos

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Jugador local

```lua
local me = PlayerAPI.LocalPlayer
```

## Jugador más cercano

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
