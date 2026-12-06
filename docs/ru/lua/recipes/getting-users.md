---
title: "Поиск игроков в экземпляре мира"
description: "Подсчёт игроков, получение списка всех или только удалённых игроков, поиск локального и ближайшего игрока через PlayerAPI."
tags: [lua, recipes, players]
sourceHash: "9f73bd4fd0e2"
---

Сведения об игроках в экземпляре мира доступны через глобальный объект `PlayerAPI`. Ниже собраны примеры для типовых задач, а все члены этого объекта перечислены в [справочнике PlayerAPI](../api/player-api).

## Количество игроков [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Все игроки [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Удалённые игроки [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Локальный игрок [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Ближайший игрок [#closest-player]

```lua
-- Can return the local player if they are closest
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```
