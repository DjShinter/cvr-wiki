---
title: "Pobieranie graczy w instancji"
description: "Użyj PlayerAPI, aby pobrać liczbę graczy, wszystkich graczy, innych graczy, lokalnego gracza albo najbliższego gracza."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Wszystko, czego potrzebujesz do wyszukiwania graczy, znajdziesz w globalnym obiekcie `PlayerAPI`. Poniższe fragmenty kodu pokazują najczęstsze zastosowania. Pełną listę składowych znajdziesz na stronie [PlayerAPI](../api/player-api).

## Liczba graczy

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Wszyscy gracze

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Inni gracze

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Lokalny gracz

```lua
local me = PlayerAPI.LocalPlayer
```

## Najbliższy gracz

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
