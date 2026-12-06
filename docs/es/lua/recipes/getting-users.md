---
title: "Consulta de jugadores de una instancia"
description: "Consultas de PlayerAPI para obtener el número de jugadores, la lista completa, los jugadores remotos, el jugador local o el más cercano."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

La variable global `PlayerAPI` reúne las funciones de búsqueda de jugadores. Estos fragmentos muestran cómo resolver las consultas más habituales y se complementan con la lista completa de miembros de la página de [PlayerAPI](../api/player-api).

## Número de jugadores [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Todos los jugadores [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Jugadores remotos [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Jugador local [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Jugador más cercano [#closest-player]

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
