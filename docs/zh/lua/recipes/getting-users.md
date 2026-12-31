---
title: "实例中的玩家查询"
description: "使用 PlayerAPI 获取玩家人数、所有玩家、远端玩家、本地玩家或离指定位置最近的玩家。"
tags: [lua, recipes, players]
sourceHash: "b7816a666406"
---

查找玩家所需的接口均由全局对象 `PlayerAPI` 提供。以下代码片段涵盖常见用法，完整成员列表见 [PlayerAPI](../api/player-api) 页面。

## 玩家人数 [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## 所有玩家 [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## 远端玩家 [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## 本地玩家 [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## 离指定位置最近的玩家 [#closest-player]

```lua
-- Can return the local player if they are closest. If nobody is within about 3 km
-- you get an empty player rather than nil, so test it with IsValid(closest)
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```

## 玩家引用的保存与复用 [#keeping-players-for-later]

玩家加入或离开实例时，玩家列表会随之变化。若需持续追踪某位玩家，应保存其 `UserID`，因为用户名可能变化，再通过 `PlayerAPI.FindPlayerByUserId` 查找该玩家。与其他玩家查询方法一样，未找到匹配的玩家时，该方法会返回空玩家对象而非 `nil`。已保存的玩家引用在玩家离开后与 `nil` 比较时也会被判定为相等，因此应使用 `IsValid` 检查结果，避免使用 `~= nil`。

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

同一玩家离开后再次加入时，游戏会创建新的玩家对象，因此需要在玩家加入时重新查找。加入和离开事件的用法见[游戏事件监听](./listen-game-events)。
