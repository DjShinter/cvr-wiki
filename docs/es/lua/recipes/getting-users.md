---
title: "Consulta de jugadores de una instancia"
description: "Consultas de PlayerAPI para obtener el número de jugadores, la lista completa, los jugadores remotos, el jugador local o el más cercano."
tags: [lua, recipes, players]
sourceHash: "b7816a666406"
---

La variable global `PlayerAPI` proporciona todo lo necesario para buscar jugadores. Estos fragmentos muestran las consultas más habituales y la página de [PlayerAPI](../api/player-api) recoge la lista completa de miembros.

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
-- Can return the local player if they are closest. If nobody is within about 3 km
-- you get an empty player rather than nil, so test it with IsValid(closest)
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```

## Conservación de referencias a jugadores [#keeping-players-for-later]

Las listas cambian a medida que los jugadores entran y salen. Para mantener localizado a un jugador, se guarda su `UserID` en lugar del nombre de usuario, ya que este puede cambiar, y se busca mediante `PlayerAPI.FindPlayerByUserId`. Al igual que las demás búsquedas, devuelve un objeto de jugador vacío en lugar de `nil` cuando no hay coincidencias, y una referencia guardada de un jugador que salió se compara como igual a `nil`. Por tanto, el resultado se comprueba con `IsValid` en lugar de `~= nil`.

```lua
-- The UserID you saved earlier, for example from player.UserID
local targetId = "the-user-id-you-saved"
local target = nil

function Start()
    target = PlayerAPI.FindPlayerByUserId(targetId)
end

function Update()
    if not IsValid(target) then return end -- not found, or they left
    -- use target here
end
```

Si un jugador sale y vuelve a entrar, se crea un nuevo objeto de jugador, por lo que es necesario buscarlo de nuevo cuando entra. En [Escucha de eventos del juego](./listen-game-events) se muestran los eventos de entrada y salida.
