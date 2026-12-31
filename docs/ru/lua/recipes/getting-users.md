---
title: "Поиск игроков в экземпляре мира"
description: "Подсчёт игроков, получение списка всех или только удалённых игроков, поиск локального и ближайшего игрока через PlayerAPI."
tags: [lua, recipes, players]
sourceHash: "b7816a666406"
---

Для поиска игроков используется глобальный объект `PlayerAPI`. Ниже приведены примеры типовых задач, а полный перечень членов объекта доступен в [справочнике PlayerAPI](../api/player-api).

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
-- Can return the local player if they are closest. If nobody is within about 3 km
-- you get an empty player rather than nil, so test it with IsValid(closest)
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```

## Сохранение ссылок на игроков [#keeping-players-for-later]

Списки обновляются, когда игроки входят в экземпляр мира и покидают его. Чтобы отслеживать конкретного игрока, сохраняйте его `UserID` и ищите его с помощью `PlayerAPI.FindPlayerByUserId`, поскольку имя пользователя может измениться. Как и другие методы поиска, этот метод возвращает пустой объект игрока вместо `nil`, если никто не найден. Сохранённая ссылка на игрока, который вышел, при сравнении равна `nil`. Поэтому для проверки результата используйте `IsValid` вместо `~= nil`.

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

Если игрок выходит и возвращается, создаётся новый объект игрока. Поэтому при повторном входе найдите его заново. События входа и выхода показаны в разделе [«Подписка на игровые события»](./listen-game-events).
