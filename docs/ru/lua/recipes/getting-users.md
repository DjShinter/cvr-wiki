---
title: "Как получить игроков в экземпляре мира"
description: "Узнайте число игроков и получите список всех или только удалённых игроков, локального или ближайшего игрока через PlayerAPI."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Глобальный объект `PlayerAPI` даёт доступ к игрокам в экземпляре мира. Ниже приведены фрагменты кода для типовых задач. Полный список членов типа есть на странице [PlayerAPI](../api/player-api).

## Число игроков

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Все игроки

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Удалённые игроки

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Локальный игрок

```lua
local me = PlayerAPI.LocalPlayer
```

## Ближайший игрок

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
