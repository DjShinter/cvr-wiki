---
title: "Wyszukiwanie graczy w instancji"
description: "PlayerAPI udostępnia liczbę graczy, listę wszystkich graczy i listę innych graczy w instancji. Pozwala też pobrać lokalnego lub najbliższego gracza."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Globalny obiekt `PlayerAPI` udostępnia wszystkie operacje potrzebne do wyszukiwania graczy. Poniższe fragmenty pokazują typowe zastosowania, a pełny wykaz składowych zawiera strona [PlayerAPI](../api/player-api).

## Liczba graczy [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Wszyscy gracze [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Inni gracze [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Lokalny gracz [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Najbliższy gracz [#closest-player]

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
